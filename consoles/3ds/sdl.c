// The SDL3 functions the village calls, on the GPU of a 3DS through citro3d. SDL3
// itself draws there with the processor alone, and takes no picture as a target.
//
// The GPU draws on its own 6 MB only (VRAM), but reads pictures from anywhere. A
// target that finds no room there sends the one not drawn on for the longest out
// to the common memory: it is read from there, and comes back to be drawn on.

#include <3ds.h>
#include <citro3d.h>
#include <malloc.h>
#include <stdlib.h>
#include <string.h>

#include "village_shbin.h"

#define MOST_CORNERS 32768
#define MOST_INDICES 98304
#define MOST_DEAD 256
/// The queue of citro3d has 32 places: two for each copy of a frame.
#define MOST_COPIES 12
/// The widest and the highest the GPU draws on. It reads 1024, but counts the places it draws at from 0 to 1023: what ends at 1024
/// ends at 0 for it, and is not drawn. An emulator may draw it all the same.
#define MOST_TARGET 512
/// Kept for the few drawings that load corners of their own between those of another.
#define APART 2048
#define STEPS_PER_SECOND 268111856.0

#define ACCESS_TARGET 2
#define SCALE_LINEAR 1
#define BLEND_NONE 0
#define BLEND_OVER 0x10
#define BLEND_ADD 0x20
#define BLEND_MULTIPLY 8
#define EVENT_QUIT 0x100
#define EVENT_GAMEPAD_ADDED 0x653

typedef struct { float x, y, red, green, blue, alpha, u, v; } Corner;
typedef struct { int x, y, w, h; } Rect;
typedef struct { u32 flags, format; int width, height, pitch; u8 *pixels; } Image;
typedef struct { u32 type, reserved; u64 time; u32 which; u8 rest[108]; } Event;

typedef struct Texture
{
    C3D_Tex texture;
    C3D_FrameBuf frame;
    C3D_Mtx projection;
    u32 blend;
    /// The frame it was last drawn on, and the last one it was read in.
    u32 drawn, read;
    bool isTarget;
    struct Texture *next, *previous;
} Texture;

static const char *s_error = "";
static C3D_RenderTarget *s_top;
static C3D_Mtx s_topProjection;
static Texture s_targets = { .next = &s_targets, .previous = &s_targets };
/// What drawings go on, and what the GPU was told so.
static Texture *s_target, *s_aimed;
static bool s_isAimed, s_isBegun, s_leaving;
static DVLB_s *s_code;
static shaderProgram_s s_program;
static int s_projection;
static Corner *s_corners;
static u16 *s_indices;
static int s_cornerAt, s_indexAt, s_base = -1, s_buffer = -1;
static u32 s_frame = 1, s_doneAt, s_colour, s_blend = ~0u;
static Rect s_clip;
static bool s_isClipped, s_isScissorKnown, s_isPlain;
/// Memory the GPU may still read: given back once it has drawn all it was told.
static void *s_dead[MOST_DEAD];
static int s_deadCount;
static int s_sentOut, s_waits, s_copies;
static bool s_hasSound;

static bool is_vram(const void *memory)
{
    u32 address = (u32)memory;
    return address >= OS_VRAM_VADDR && address < OS_VRAM_VADDR + OS_VRAM_SIZE;
}

static bool fail(const char *why)
{
    s_error = why;
    return false;
}

const char *SDL_GetError(void) { return s_error; }
void SDL_SetMainReady(void) { }
bool SDL_SetHint(const char *name, const char *value) { return true; }
void *SDL_CreateWindow(const char *title, int width, int height, u64 flags) { return &s_targets; }
const char *SDL_GetRendererName(void *renderer) { return "citro3d"; }
bool SDL_SetRenderVSync(void *renderer, int interval) { return true; }
bool SDL_SetRenderTextureAddressMode(void *renderer, int across, int down) { return true; }
bool SDL_FlushRenderer(void *renderer) { return true; }

bool SDL_Init(u32 flags)
{
    gfxInitDefault();
    gfxSetDoubleBuffering(GFX_BOTTOM, false);
    return C3D_Init(C3D_DEFAULT_CMDBUF_SIZE * 2) || fail("citro3d did not start");
}

void SDL_Quit(void)
{
    if (s_isBegun)
        C3D_FrameEnd(0);
    if (s_hasSound)
        ndspExit();
    C3D_Fini();
    gfxExit();
}

u64 SDL_GetTicksNS(void)
{
    return (u64)(svcGetSystemTick() * (1e9 / STEPS_PER_SECOND));
}

bool SDL_GetCurrentRenderOutputSize(void *renderer, int *width, int *height)
{
    *width = 400;
    *height = 240;
    return true;
}

// --- a frame: a list of orders, that the GPU takes at the end ---

/// Everything before is drawn once this returns.
static void begin(void)
{
    if (s_isBegun)
        return;
    C3D_FrameBegin(0);
    s_isBegun = true;
    s_isAimed = false;
    s_doneAt = C3D_FrameCounter(0);
    s_cornerAt = s_indexAt = 0;
    s_base = s_buffer = -1;
    s_copies = 0;
    for (int n = 0; n < s_deadCount; n++)
        linearFree(s_dead[n]);
    s_deadCount = 0;
}

static void end(void)
{
    if (s_cornerAt)
        GSPGPU_FlushDataCache(s_corners, s_cornerAt * sizeof(Corner));
    if (s_indexAt)
        GSPGPU_FlushDataCache(s_indices, s_indexAt * sizeof(u16));
    C3D_FrameEnd(GX_CMDLIST_FLUSH);
    s_isBegun = false;
}

/// Waits until all that was asked is drawn. What is on the way to be drawn stays where it is.
static void finish(void)
{
    begin();
    int corners = s_cornerAt, base = s_base;
    end();
    begin();
    s_cornerAt = corners;
    s_base = base;
    s_waits++;
}

static void bury(void *memory)
{
    if (s_deadCount == MOST_DEAD)
        finish();
    s_dead[s_deadCount++] = memory;
}

/// Copies whole textures, in its turn among the drawings.
static void copy(void *from, void *to, u32 size)
{
    begin();
    if (++s_copies > MOST_COPIES)
        finish();
    C3D_FrameSplit(GX_CMDLIST_FLUSH);
    C3D_SyncTextureCopy(from, 0, to, 0, size, 8);
    s_isAimed = false;
}

// --- textures ---

static void link_target(Texture *texture)
{
    texture->next = s_targets.next;
    texture->previous = &s_targets;
    texture->next->previous = texture->previous->next = texture;
}

static void unlink_target(Texture *texture)
{
    texture->next->previous = texture->previous;
    texture->previous->next = texture->next;
}

static void *take(u32 size)
{
    void *memory = linearMemAlign(size, 0x80);
    if (!memory && s_deadCount)
    {
        finish();
        memory = linearMemAlign(size, 0x80);
    }

    return memory;
}

/// The one not drawn on for the longest goes to the common memory.
static bool send_out(const Texture *except)
{
    Texture *oldest = NULL;
    for (Texture *one = s_targets.previous; one != &s_targets; one = one->previous)
    {
        if (one != except && is_vram(one->texture.data) && (!oldest || one->drawn < oldest->drawn))
            oldest = one;
    }

    void *to = oldest ? take(oldest->texture.size) : NULL;
    if (!to)
        return false;
    // Nothing the processor still holds may come over it
    GSPGPU_FlushDataCache(to, oldest->texture.size);
    copy(oldest->texture.data, to, oldest->texture.size);
    vramFree(oldest->texture.data);
    oldest->texture.data = to;
    s_sentOut++;
    return true;
}

static void *take_vram(u32 size, const Texture *except)
{
    void *memory;
    while (!(memory = vramMemAlign(size, 0x80)))
    {
        if (!send_out(except))
            return NULL;
    }

    return memory;
}

static bool bring_in(Texture *texture)
{
    if (is_vram(texture->texture.data))
        return true;
    void *to = take_vram(texture->texture.size, texture);
    if (!to)
        return fail("no memory of the GPU for a target");
    copy(texture->texture.data, to, texture->texture.size);
    bury(texture->texture.data);
    texture->texture.data = to;
    C3D_FrameBufTex(&texture->frame, &texture->texture, GPU_TEXFACE_2D, 0);
    return true;
}

Texture *SDL_CreateTexture(void *renderer, u32 format, int access, int width, int height)
{
    Texture *made = calloc(1, sizeof(Texture));
    u32 size = width * height * 4;
    if (!made || width < 8 || height < 8 || width > 1024 || height > 1024 || (width & (width - 1)) || (height & (height - 1)))
    {
        free(made);
        fail("a texture of a size no 3DS has");
        return NULL;
    }

    made->isTarget = access == ACCESS_TARGET;
    if (made->isTarget && (width > MOST_TARGET || height > MOST_TARGET))
    {
        free(made);
        fail("a target too large to be drawn on up to its edge");
        return NULL;
    }

    void *data = made->isTarget ? take_vram(size, NULL) : take(size);
    if (!data)
    {
        free(made);
        fail("no memory for a texture");
        return NULL;
    }

    C3D_Tex *texture = &made->texture;
    texture->data = data;
    texture->fmt = GPU_RGBA8;
    texture->size = size;
    texture->width = width;
    texture->height = height;
    C3D_TexSetWrap(texture, GPU_CLAMP_TO_EDGE, GPU_CLAMP_TO_EDGE);
    if (made->isTarget)
    {
        C3D_FrameBufTex(&made->frame, texture, GPU_TEXFACE_2D, 0);
        Mtx_Ortho(&made->projection, 0, width, height, 0, 1, -1, true);
        link_target(made);
    }

    return made;
}

void SDL_DestroyTexture(Texture *texture)
{
    if (!texture)
        return;
    if (texture->isTarget)
        unlink_target(texture);
    if (s_aimed == texture)
        s_isAimed = false;
    if (s_target == texture)
        s_target = NULL;
    // The memory of the GPU is written by its orders alone, that come after those that read this
    if (is_vram(texture->texture.data))
        vramFree(texture->texture.data);
    else
        bury(texture->texture.data);
    free(texture);
}

bool SDL_SetTextureScaleMode(Texture *texture, int mode)
{
    GPU_TEXTURE_FILTER_PARAM filter = mode == SCALE_LINEAR ? GPU_LINEAR : GPU_NEAREST;
    C3D_TexSetFilter(&texture->texture, filter, filter);
    return true;
}

bool SDL_SetTextureBlendMode(Texture *texture, u32 mode)
{
    texture->blend = mode;
    return true;
}

u32 SDL_ComposeCustomBlendMode(u32 source, u32 target, u32 operation, u32 sourceAlpha, u32 targetAlpha, u32 alphaOperation)
{
    return operation | source << 4 | target << 8 | alphaOperation << 16 | sourceAlpha << 20 | targetAlpha << 24;
}

// The GPU keeps a texture by squares of 8 pixels, in which the bits of x and y take turns.
static const u8 s_places[64] =
{
    0, 1, 4, 5, 16, 17, 20, 21, 2, 3, 6, 7, 18, 19, 22, 23, 8, 9, 12, 13, 24, 25, 28, 29, 10, 11, 14, 15, 26, 27, 30, 31,
    32, 33, 36, 37, 48, 49, 52, 53, 34, 35, 38, 39, 50, 51, 54, 55, 40, 41, 44, 45, 56, 57, 60, 61, 42, 43, 46, 47, 58, 59, 62, 63,
};

static u32 *row_of(u32 *data, int width, int y)
{
    return data + (y & ~7) * width;
}

/// Red, green, blue and alpha in, the other way round for the GPU.
static void fold(C3D_Tex *texture, const Rect *to, const void *pixels, int pitch)
{
    u32 *data = texture->data;
    if (!((to->x | to->y | to->w | to->h) & 7))
    {
        for (int y = 0; y < to->h; y += 8)
        {
            u32 *square = row_of(data, texture->width, to->y + y) + to->x * 8;
            const u8 *from = (const u8 *)pixels + y * pitch;
            for (int x = 0; x < to->w; x += 8, square += 64)
            {
                const u8 *place = s_places;
                for (int row = 0; row < 8; row++, place += 8)
                {
                    const u32 *line = (const u32 *)(from + row * pitch) + x;
                    square[place[0]] = __builtin_bswap32(line[0]);
                    square[place[1]] = __builtin_bswap32(line[1]);
                    square[place[2]] = __builtin_bswap32(line[2]);
                    square[place[3]] = __builtin_bswap32(line[3]);
                    square[place[4]] = __builtin_bswap32(line[4]);
                    square[place[5]] = __builtin_bswap32(line[5]);
                    square[place[6]] = __builtin_bswap32(line[6]);
                    square[place[7]] = __builtin_bswap32(line[7]);
                }
            }
        }
    }
    else
    {
        for (int y = 0; y < to->h; y++)
        {
            u32 *row = row_of(data, texture->width, to->y + y);
            const u8 *places = s_places + ((to->y + y) & 7) * 8;
            const u32 *from = (const u32 *)((const u8 *)pixels + y * pitch);
            for (int x = to->x; x < to->x + to->w; x++)
                row[(x & ~7) * 8 + places[x & 7]] = __builtin_bswap32(*from++);
        }
    }

    int top = to->y & ~7, bottom = (to->y + to->h + 7) & ~7;
    GSPGPU_FlushDataCache(row_of(data, texture->width, top), (bottom - top) * texture->width * 4);
}

static bool is_within(const Texture *texture, const Rect *rect)
{
    return rect->x >= 0 && rect->y >= 0 && rect->w > 0 && rect->h > 0 && rect->x + rect->w <= texture->texture.width && rect->y + rect->h <= texture->texture.height;
}

/// Pixels for a place that no drawing still to come from the GPU reads.
bool village_update_unseen(Texture *texture, const Rect *rect, const void *pixels, int pitch)
{
    if (texture->isTarget || !is_within(texture, rect))
        return fail("no place for these pixels");
    fold(&texture->texture, rect, pixels, pitch);
    return true;
}

static void lay(Texture *from, const Rect *rect);

bool SDL_UpdateTexture(Texture *texture, const Rect *rect, const void *pixels, int pitch)
{
    Rect all = { 0, 0, texture->texture.width, texture->texture.height };
    if (!rect)
        rect = &all;
    if (!is_within(texture, rect))
        return fail("no place for these pixels");
    if (!texture->isTarget)
    {
        if (texture->read == s_frame)
            finish();
        else
            begin();
        fold(&texture->texture, rect, pixels, pitch);
        return true;
    }

    // On a target, they are drawn: from a picture of the same size, for this once
    Texture *beside = SDL_CreateTexture(NULL, 0, 0, texture->texture.width, texture->texture.height);
    if (!beside)
        return false;
    fold(&beside->texture, rect, pixels, pitch);
    Texture *target = s_target;
    s_target = texture;
    lay(beside, rect);
    s_target = target;
    SDL_DestroyTexture(beside);
    return true;
}

// --- drawings ---

bool SDL_SetRenderTarget(void *renderer, Texture *texture)
{
    s_target = texture;
    return true;
}

bool SDL_SetRenderClipRect(void *renderer, const Rect *rect)
{
    s_isClipped = rect != NULL;
    if (rect)
        s_clip = *rect;
    s_isScissorKnown = false;
    return true;
}

static GPU_BLENDFACTOR factor(u32 of)
{
    static const u8 factors[16] =
    {
        0, GPU_ZERO, GPU_ONE, GPU_SRC_COLOR, GPU_ONE_MINUS_SRC_COLOR, GPU_SRC_ALPHA, GPU_ONE_MINUS_SRC_ALPHA, GPU_DST_COLOR, GPU_ONE_MINUS_DST_COLOR, GPU_DST_ALPHA, GPU_ONE_MINUS_DST_ALPHA,
    };
    return factors[of & 15];
}

static void set_blend(u32 blend)
{
    if (s_blend == blend)
        return;
    s_blend = blend;
    if (blend == BLEND_NONE)
        C3D_AlphaBlend(GPU_BLEND_ADD, GPU_BLEND_ADD, GPU_ONE, GPU_ZERO, GPU_ONE, GPU_ZERO);
    else if (blend == BLEND_OVER)
        C3D_AlphaBlend(GPU_BLEND_ADD, GPU_BLEND_ADD, GPU_ONE, GPU_ONE_MINUS_SRC_ALPHA, GPU_ONE, GPU_ONE_MINUS_SRC_ALPHA);
    else if (blend == BLEND_ADD)
        C3D_AlphaBlend(GPU_BLEND_ADD, GPU_BLEND_ADD, GPU_ONE, GPU_ONE, GPU_ZERO, GPU_ONE);
    else if (blend == BLEND_MULTIPLY)
        C3D_AlphaBlend(GPU_BLEND_ADD, GPU_BLEND_ADD, GPU_DST_COLOR, GPU_ONE_MINUS_SRC_ALPHA, GPU_ZERO, GPU_ONE);
    else
    {
        // Add, subtract, the other way round, the least, the most: in that order for both
        C3D_AlphaBlend((blend & 15) - 1, (blend >> 16 & 15) - 1, factor(blend >> 4), factor(blend >> 8), factor(blend >> 20), factor(blend >> 24));
    }
}

static bool aim(void)
{
    begin();
    if (!s_isAimed || s_aimed != s_target)
    {
        if (s_target)
        {
            if (!bring_in(s_target))
                return false;
            C3D_SetFrameBuf(&s_target->frame);
            C3D_SetViewport(0, 0, s_target->texture.width, s_target->texture.height);
            C3D_FVUnifMtx4x4(GPU_VERTEX_SHADER, s_projection, &s_target->projection);
        }
        else
        {
            C3D_FrameDrawOn(s_top);
            C3D_FVUnifMtx4x4(GPU_VERTEX_SHADER, s_projection, &s_topProjection);
        }

        s_aimed = s_target;
        s_isAimed = true;
        s_isScissorKnown = false;
    }

    if (s_target)
        s_target->drawn = s_frame;
    if (!s_isScissorKnown)
    {
        s_isScissorKnown = true;
        if (s_isClipped && s_target)
        {
            int width = s_target->texture.width, height = s_target->texture.height;
            int left = s_clip.x < 0 ? 0 : s_clip.x, top = s_clip.y < 0 ? 0 : s_clip.y, right = s_clip.x + s_clip.w, bottom = s_clip.y + s_clip.h;
            right = right > width ? width : right;
            bottom = bottom > height ? height : bottom;
            // Its rows are counted from the bottom. Nothing at all is a pixel that is not there
            if (left < right && top < bottom)
                C3D_SetScissor(GPU_SCISSOR_NORMAL, left, height - bottom, right, height - top);
            else
                C3D_SetScissor(GPU_SCISSOR_NORMAL, 1022, 1022, 1023, 1023);
        }
        else
            C3D_SetScissor(GPU_SCISSOR_DISABLE, 0, 0, 0, 0);
    }

    return true;
}

static void set_plain(bool isPlain)
{
    if (s_isPlain == isPlain)
        return;
    s_isPlain = isPlain;
    C3D_TexEnv *mix = C3D_GetTexEnv(0);
    C3D_TexEnvInit(mix);
    C3D_TexEnvSrc(mix, C3D_Both, isPlain ? GPU_PRIMARY_COLOR : GPU_TEXTURE0, GPU_PRIMARY_COLOR, 0);
    C3D_TexEnvFunc(mix, C3D_Both, isPlain ? GPU_REPLACE : GPU_MODULATE);
}

static bool load(const Corner *corners, int count, int most)
{
    begin();
    if (count > most)
        return fail("too many corners in a drawing");
    if (s_cornerAt + count > most)
    {
        finish();
        s_cornerAt = 0;
    }

    memcpy(s_corners + s_cornerAt, corners, count * sizeof(Corner));
    s_base = s_cornerAt;
    s_cornerAt += count;
    return true;
}

/// The corners of the drawings to come.
bool village_load(const Corner *corners, int count)
{
    return load(corners, count, MOST_CORNERS - APART);
}

static bool draw(Texture *texture, const int *indices, int count)
{
    if (count <= 0)
        return true;
    if (count > MOST_INDICES)
        return fail("too many triangles in a drawing");
    if (s_indexAt + count > MOST_INDICES)
    {
        finish();
        s_indexAt = 0;
    }

    if (!aim())
        return false;
    if (s_buffer != s_base)
    {
        s_buffer = s_base;
        C3D_BufInfo *buffer = C3D_GetBufInfo();
        BufInfo_Init(buffer);
        BufInfo_Add(buffer, s_corners + s_base, sizeof(Corner), 3, 0x210);
    }

    u16 *to = s_indices + s_indexAt;
    for (int n = 0; n < count; n++)
        to[n] = indices[n];
    s_indexAt += count;
    set_plain(texture == NULL);
    set_blend(texture ? texture->blend : BLEND_NONE);
    if (texture)
    {
        texture->read = s_frame;
        C3D_TexBind(0, &texture->texture);
    }

    C3D_DrawElements(GPU_TRIANGLES, count, C3D_UNSIGNED_SHORT, to);
    return true;
}

bool village_draw(Texture *texture, const int *indices, int count)
{
    return draw(texture, indices, count);
}

/// Corners of its own, without a word to those loaded before.
static bool draw_apart(Texture *texture, const Corner *corners, int cornerCount, const int *indices, int count)
{
    int base = s_base;
    int before = s_cornerAt;
    bool worked = load(corners, cornerCount, MOST_CORNERS) && draw(texture, indices, count);
    // When there was no room left for them the others are gone: who loaded those has to know
    if (s_cornerAt < before && base >= 0)
        return fail("too many corners in a frame");
    s_base = base;
    return worked;
}

bool SDL_RenderGeometry(void *renderer, Texture *texture, const Corner *corners, int cornerCount, const int *indices, int count)
{
    return draw_apart(texture, corners, cornerCount, indices, count);
}

static const int s_square[6] = { 0, 1, 2, 0, 2, 3 };

/// These pixels of a texture at the same place of the target, which has its size.
static void lay(Texture *from, const Rect *rect)
{
    float wide = from->texture.width, high = from->texture.height, left = rect->x, top = rect->y, right = rect->x + rect->w, bottom = rect->y + rect->h;
    Corner corners[4] =
    {
        { left, top, 1, 1, 1, 1, left / wide, top / high }, { right, top, 1, 1, 1, 1, right / wide, top / high },
        { right, bottom, 1, 1, 1, 1, right / wide, bottom / high }, { left, bottom, 1, 1, 1, 1, left / wide, bottom / high },
    };
    bool isClipped = s_isClipped;
    s_isClipped = s_isScissorKnown = false;
    draw_apart(from, corners, 4, s_square, 6);
    s_isClipped = isClipped;
    s_isScissorKnown = false;
}

bool SDL_SetRenderDrawColor(void *renderer, u8 red, u8 green, u8 blue, u8 alpha)
{
    s_colour = (u32)red << 24 | green << 16 | blue << 8 | alpha;
    return true;
}

bool SDL_RenderClear(void *renderer)
{
    float wide = s_target ? s_target->texture.width : 400, high = s_target ? s_target->texture.height : 240;
    float red = (s_colour >> 24) / 255.0f, green = (s_colour >> 16 & 255) / 255.0f, blue = (s_colour >> 8 & 255) / 255.0f, alpha = (s_colour & 255) / 255.0f;
    Corner corners[4] =
    {
        { 0, 0, red, green, blue, alpha, 0, 0 }, { wide, 0, red, green, blue, alpha, 0, 0 }, { wide, high, red, green, blue, alpha, 0, 0 }, { 0, high, red, green, blue, alpha, 0, 0 },
    };
    bool isClipped = s_isClipped;
    s_isClipped = s_isScissorKnown = false;
    bool worked = draw_apart(NULL, corners, 4, s_square, 6);
    s_isClipped = isClipped;
    s_isScissorKnown = false;
    return worked;
}

Image *SDL_RenderReadPixels(void *renderer, const Rect *rect)
{
    Texture *texture = s_target;
    if (!texture || !is_within(texture, rect))
    {
        fail("no such pixels");
        return NULL;
    }

    int width = texture->texture.width, top = rect->y & ~7, rows = ((rect->y + rect->h + 7) & ~7) - top;
    u32 size = rows * width * 4;
    u32 *read = take(size);
    Image *image = malloc(sizeof(Image));
    u32 *pixels = malloc(rect->w * rect->h * 4);
    if (!read || !image || !pixels)
    {
        if (read)
            linearFree(read);
        free(image);
        free(pixels);
        fail("no memory to read pixels");
        return NULL;
    }

    GSPGPU_FlushDataCache(read, size);
    copy((u32 *)texture->texture.data + top * width, read, size);
    finish();
    GSPGPU_InvalidateDataCache(read, size);
    *image = (Image){ 0, 0x16762004, rect->w, rect->h, rect->w * 4, (u8 *)pixels };
    for (int y = rect->y; y < rect->y + rect->h; y++)
    {
        const u32 *row = row_of(read, width, y - top);
        const u8 *places = s_places + (y & 7) * 8;
        for (int x = rect->x; x < rect->x + rect->w; x++)
            *pixels++ = __builtin_bswap32(row[(x & ~7) * 8 + places[x & 7]]);
    }

    linearFree(read);
    return image;
}

Image *SDL_ConvertSurface(Image *surface, u32 format)
{
    fail("no other format");
    return NULL;
}

void SDL_DestroySurface(Image *image)
{
    if (image)
        free(image->pixels);
    free(image);
}

// --- the screens ---

void *SDL_CreateRenderer(void *window, const char *name)
{
    // The screens are mounted on their side
    s_top = C3D_RenderTargetCreate(240, 400, GPU_RB_RGBA8, -1);
    s_corners = linearAlloc(MOST_CORNERS * sizeof(Corner));
    s_indices = linearAlloc(MOST_INDICES * sizeof(u16));
    if (!s_top || !s_corners || !s_indices)
    {
        fail("no memory for a frame");
        return NULL;
    }

    C3D_RenderTargetSetOutput(s_top, GFX_TOP, GFX_LEFT, GX_TRANSFER_IN_FORMAT(GX_TRANSFER_FMT_RGBA8) | GX_TRANSFER_OUT_FORMAT(GX_TRANSFER_FMT_RGB8));
    Mtx_OrthoTilt(&s_topProjection, 0, 400, 240, 0, 1, -1, true);
    s_code = DVLB_ParseFile((u32 *)village_shbin, village_shbin_size);
    shaderProgramInit(&s_program);
    shaderProgramSetVsh(&s_program, &s_code->DVLE[0]);
    C3D_BindProgram(&s_program);
    s_projection = shaderInstanceGetUniformLocation(s_program.vertexShader, "projection");
    C3D_AttrInfo *form = C3D_GetAttrInfo();
    AttrInfo_Init(form);
    AttrInfo_AddLoader(form, 0, GPU_FLOAT, 2);
    AttrInfo_AddLoader(form, 1, GPU_FLOAT, 4);
    AttrInfo_AddLoader(form, 2, GPU_FLOAT, 2);
    s_isPlain = true;
    set_plain(false);
    C3D_DepthTest(false, GPU_ALWAYS, GPU_WRITE_COLOR);
    C3D_CullFace(GPU_CULL_NONE);
    return &s_targets;
}

bool SDL_RenderPresent(void *renderer)
{
    if (!s_isBegun)
        return true;
    if (!s_leaving)
    {
        // The picture before this one was shown at the first blank after the GPU was done with it: not to be written over until then
        while (C3D_FrameCounter(0) == s_doneAt)
            gspWaitForVBlank0();
    }

    end();
    s_frame++;
    return true;
}

/// Red, green, blue and alpha for all of the screen at the bottom, which keeps them.
void village_show_panel(const u8 *pixels)
{
    u8 *screen = gfxGetFramebuffer(GFX_BOTTOM, GFX_LEFT, NULL, NULL);
    for (int y = 0; y < 240; y++)
    {
        for (int x = 0; x < 320; x++, pixels += 4)
        {
            u8 *to = screen + (x * 240 + 239 - y) * 3;
            to[0] = pixels[2];
            to[1] = pixels[1];
            to[2] = pixels[0];
        }
    }

    gfxFlushBuffers();
    gfxScreenSwapBuffers(GFX_BOTTOM, false);
}

/// For trials: the time of the GPU in hundredths of a millisecond, the memory left in KB (common, of the GPU, of the system), how many targets were sent out and how many times one waited.
void village_numbers(int *numbers)
{
    numbers[0] = (int)(C3D_GetDrawingTime() * 100);
    numbers[1] = linearSpaceFree() / 1024;
    numbers[2] = vramSpaceFree() / 1024;
    numbers[3] = osGetMemRegionFree(MEMREGION_APPLICATION) / 1024;
    numbers[4] = s_sentOut;
    numbers[5] = s_waits;
    numbers[6] = mallinfo().uordblks / 1024;
    s_sentOut = s_waits = 0;
}

// --- the sounds: the DSP puts each of its channels at its own rate and mixes them; a stream is one of them ---

#define SOUND_CHANNELS 24

typedef struct { int format, channels, rate; } Spec;
typedef struct { ndspWaveBuf wave; int channels, rate, channel; float gain; } Sound;

static u32 s_channelsTaken;

/// The program of the DSP is Nintendo's: each console has its own copy of it, that its owner puts on the card.
bool SDL_InitSubSystem(u32 flags)
{
    s_hasSound = R_SUCCEEDED(ndspInit());
    return s_hasSound || fail("no /3ds/dspfirm.cdc on the card (DSP1, or the menu of Luma3DS, writes it)");
}

u32 SDL_OpenAudioDevice(u32 device, const Spec *spec)
{
    ndspSetOutputMode(NDSP_OUTPUT_STEREO);
    return 1;
}

Sound *SDL_CreateAudioStream(const Spec *from, const Spec *to)
{
    Sound *sound = calloc(1, sizeof(Sound));
    if (!sound)
    {
        fail("no memory for a sound");
        return NULL;
    }

    sound->channels = from->channels;
    sound->rate = from->rate;
    sound->channel = -1;
    sound->gain = 1;
    return sound;
}

/// To be told before the sound begins.
bool SDL_SetAudioStreamGain(Sound *sound, float gain)
{
    sound->gain = gain;
    return true;
}

/// All of it at once: the one time it is called for a stream.
bool SDL_PutAudioStreamData(Sound *sound, const void *samples, int size)
{
    s16 *data = take(size);
    if (!data)
        return fail("no memory for the samples of a sound");
    memcpy(data, samples, size);
    DSP_FlushDataCache(data, size);
    sound->wave.data_pcm16 = data;
    sound->wave.nsamples = size / (2 * sound->channels);
    return true;
}

bool SDL_FlushAudioStream(Sound *sound) { return true; }

bool SDL_BindAudioStream(u32 device, Sound *sound)
{
    int channel = 0;
    while (channel < SOUND_CHANNELS && (s_channelsTaken & (1u << channel)))
        channel++;
    if (channel == SOUND_CHANNELS)
        return fail("too many sounds at once");
    s_channelsTaken |= 1u << channel;
    sound->channel = channel;
    float mix[12] = { sound->gain, sound->gain };
    ndspChnReset(channel);
    ndspChnSetInterp(channel, NDSP_INTERP_POLYPHASE);
    ndspChnSetRate(channel, sound->rate);
    ndspChnSetFormat(channel, sound->channels == 2 ? NDSP_FORMAT_STEREO_PCM16 : NDSP_FORMAT_MONO_PCM16);
    ndspChnSetMix(channel, mix);
    ndspChnWaveBufAdd(channel, &sound->wave);
    return true;
}

int SDL_GetAudioStreamQueued(Sound *sound)
{
    return sound->wave.status == NDSP_WBUF_DONE ? 0 : 1;
}

void SDL_DestroyAudioStream(Sound *sound)
{
    if (sound->channel >= 0)
    {
        ndspChnWaveBufClear(sound->channel);
        s_channelsTaken &= ~(1u << sound->channel);
    }

    // The DSP may read it for a moment still
    if (sound->wave.data_pcm16)
        bury((void *)sound->wave.data_pcm16);
    free(sound);
}

// --- the buttons ---

bool SDL_PollEvent(Event *next)
{
    static bool isRead, isAnnounced;
    if (!isRead)
    {
        isRead = true;
        if (!aptMainLoop())
        {
            s_leaving = true;
            next->type = EVENT_QUIT;
            return true;
        }

        hidScanInput();
        if (!isAnnounced)
        {
            isAnnounced = true;
            next->type = EVENT_GAMEPAD_ADDED;
            next->which = 1;
            return true;
        }
    }

    isRead = false;
    return false;
}

void *SDL_OpenGamepad(u32 which) { return &s_targets; }
void SDL_CloseGamepad(void *gamepad) { }

bool SDL_GetGamepadButton(void *gamepad, int button)
{
    // SDL counts them by their place: B is at the bottom here. The cross is the right stick, that an old 3DS has not
    static const u32 keys[11] = { KEY_B, KEY_A, KEY_Y, KEY_X, KEY_SELECT, 0, KEY_START, 0, 0, KEY_L, KEY_R };
    // Its sides, for a panel: Program/Controls.cs
    if (button == 40 || button == 41)
        return (hidKeysHeld() & (button == 40 ? KEY_DLEFT : KEY_DRIGHT)) != 0;
    return button >= 0 && button < 11 && (hidKeysHeld() & keys[button]) != 0;
}

s16 SDL_GetGamepadAxis(void *gamepad, int axis)
{
    u32 held = hidKeysHeld();
    if (axis == 3)
        return held & (KEY_DUP | KEY_CSTICK_UP) ? -32767 : held & (KEY_DDOWN | KEY_CSTICK_DOWN) ? 32767 : 0;
    circlePosition stick;
    hidCircleRead(&stick);
    int value = (axis == 0 ? stick.dx : axis == 1 ? -stick.dy : 0) * 210;
    return value > 32767 ? 32767 : value < -32768 ? -32768 : value;
}
