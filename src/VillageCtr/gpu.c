// The SDL3 functions the village calls, on the GPU of a 3DS through citro3d.
// SDL3 itself draws there with the processor alone, too slow for a full screen.
//
// A picture is kept as a list until SDL_RenderPresent: the game prepares the next
// one while the GPU draws the last.

#include <3ds.h>
#include <citro3d.h>
#include <malloc.h>
#include <math.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>

#include "village_shbin.h"

#define MOST_QUADS 4096
#define MOST_COMMANDS 256
#define STEPS_PER_SECOND 268111856.0

#define PIXELS_RGBX 0x16561804
#define ACCESS_TARGET 2
#define SCALE_LINEAR 1
#define BLEND_NONE 0
#define BLEND_OVER 1
#define BLEND_ADD 2
#define BLEND_MULTIPLY 4
#define EVENT_QUIT 0x100
#define EVENT_GAMEPAD_ADDED 0x653

typedef struct { float x, y, red, green, blue, alpha, u, v; } Vertex;
typedef struct { int x, y, w, h; } Rect;
typedef struct { u32 type, reserved; u64 time; u32 which; u8 rest[108]; } Event;

typedef struct
{
    C3D_Tex texture;
    C3D_RenderTarget *target;
    C3D_Mtx projection;
    int width, height;
    u32 blend;
} Texture;

typedef struct
{
    Texture *target, *texture;
    u32 blend, clear;
    int first, count;
} Command;

static const char *s_error = "";
static Texture s_top, s_bottom;
static Texture *s_target = &s_top;
static DVLB_s *s_code;
static shaderProgram_s s_program;
static int s_projection, s_scale;
static Vertex *s_vertices[2];
static u16 *s_indices;
static Command s_commands[MOST_COMMANDS];
static int s_commandCount, s_quads, s_turn;
static u32 s_colour;
static bool s_leaving;

static bool fail(const char *why)
{
    s_error = why;
    return false;
}

const char *SDL_GetError(void) { return s_error; }
void SDL_SetMainReady(void) { }
void *SDL_CreateWindow(const char *title, int width, int height, u64 flags) { return &s_top; }
bool SDL_SetRenderVSync(void *renderer, int interval) { return true; }

bool SDL_Init(u32 flags)
{
    gfxInitDefault();
    return C3D_Init(C3D_DEFAULT_CMDBUF_SIZE) || fail("citro3d did not start");
}

void SDL_Quit(void)
{
    C3D_Fini();
    gfxExit();
}

u64 SDL_GetTicksNS(void)
{
    return (u64)(svcGetSystemTick() * (1e9 / STEPS_PER_SECOND));
}

// --- the screens ---

static bool open_screen(Texture *screen, gfxScreen_t which, int width, int height)
{
    // The screens are mounted on their side
    screen->target = C3D_RenderTargetCreate(height, width, GPU_RB_RGBA8, -1);
    if (!screen->target)
        return fail("no memory for a screen");
    C3D_RenderTargetSetOutput(screen->target, which, GFX_LEFT,
        GX_TRANSFER_IN_FORMAT(GX_TRANSFER_FMT_RGBA8) | GX_TRANSFER_OUT_FORMAT(GX_TRANSFER_FMT_RGB8));
    Mtx_OrthoTilt(&screen->projection, 0, width, height, 0, 1, -1, true);
    screen->width = width;
    screen->height = height;
    return true;
}

void *SDL_CreateRenderer(void *window, const char *name)
{
    if (!open_screen(&s_top, GFX_TOP, 400, 240))
        return NULL;

    s_code = DVLB_ParseFile((u32 *)village_shbin, village_shbin_size);
    shaderProgramInit(&s_program);
    shaderProgramSetVsh(&s_program, &s_code->DVLE[0]);
    C3D_BindProgram(&s_program);
    s_projection = shaderInstanceGetUniformLocation(s_program.vertexShader, "projection");
    s_scale = shaderInstanceGetUniformLocation(s_program.vertexShader, "scale");

    C3D_AttrInfo *form = C3D_GetAttrInfo();
    AttrInfo_Init(form);
    AttrInfo_AddLoader(form, 0, GPU_FLOAT, 2);
    AttrInfo_AddLoader(form, 1, GPU_FLOAT, 4);
    AttrInfo_AddLoader(form, 2, GPU_FLOAT, 2);

    C3D_TexEnv *mix = C3D_GetTexEnv(0);
    C3D_TexEnvInit(mix);
    C3D_TexEnvSrc(mix, C3D_Both, GPU_TEXTURE0, GPU_PRIMARY_COLOR, 0);
    C3D_TexEnvFunc(mix, C3D_Both, GPU_MODULATE);
    C3D_DepthTest(false, GPU_ALWAYS, GPU_WRITE_COLOR);
    C3D_CullFace(GPU_CULL_NONE);

    for (int n = 0; n < 2; n++)
        s_vertices[n] = linearAlloc(MOST_QUADS * 4 * sizeof(Vertex));
    s_indices = linearAlloc(MOST_QUADS * 6 * sizeof(u16));
    if (!s_vertices[0] || !s_vertices[1] || !s_indices)
    {
        fail("no memory for the rectangles");
        return NULL;
    }

    static const u8 corners[6] = { 0, 1, 2, 1, 3, 2 };
    for (int n = 0; n < MOST_QUADS * 6; n++)
        s_indices[n] = n / 6 * 4 + corners[n % 6];
    GSPGPU_FlushDataCache(s_indices, MOST_QUADS * 6 * sizeof(u16));
    return &s_top;
}

/// The screen of the bottom, as something to draw on.
void *village_open_panel(void)
{
    return open_screen(&s_bottom, GFX_BOTTOM, 320, 240) ? &s_bottom : NULL;
}

int village_gpu_time(void)
{
    return (int)(C3D_GetDrawingTime() * 10);
}

bool SDL_GetCurrentRenderOutputSize(void *renderer, int *width, int *height)
{
    *width = s_top.width;
    *height = s_top.height;
    return true;
}

// --- textures ---

static int power_of_two(int size)
{
    int whole = 8;
    while (whole < size)
        whole *= 2;
    return whole;
}

void *SDL_CreateTexture(void *renderer, u32 format, int access, int width, int height)
{
    Texture *made = calloc(1, sizeof(Texture));
    int across = power_of_two(width), down = power_of_two(height);
    bool drawn = access == ACCESS_TARGET;
    if (!made || !(drawn ? C3D_TexInitVRAM(&made->texture, across, down, GPU_RGBA8)
                         : C3D_TexInit(&made->texture, across, down, format == PIXELS_RGBX ? GPU_RGB8 : GPU_RGBA8)))
    {
        free(made);
        fail("no memory for a texture");
        return NULL;
    }

    made->width = width;
    made->height = height;
    if (drawn)
    {
        made->target = C3D_RenderTargetCreateFromTex(&made->texture, GPU_TEXFACE_2D, 0, -1);
        Mtx_Ortho(&made->projection, 0, across, down, 0, 1, -1, true);
    }

    return made;
}

/// The GPU keeps a texture by squares of 8 pixels, and the bits of x and y take turns inside one.
/// The rectangle has to be made of whole squares.
bool SDL_UpdateTexture(Texture *texture, const Rect *rect, const void *pixels, int pitch)
{
    Rect all = { 0, 0, texture->width, texture->height };
    if (!rect)
        rect = &all;
    if ((rect->x | rect->y | rect->w | rect->h) & 7)
        return fail("a texture is written by squares of 8 pixels");

    u8 places[64];
    for (int n = 0; n < 64; n++)
        places[n] = (n & 1) | (n & 2) << 1 | (n & 4) << 2 | (n & 8) >> 2 | (n & 16) >> 1 | (n & 32);

    bool opaque = texture->texture.fmt == GPU_RGB8;
    int size = opaque ? 3 : 4;
    for (int y = 0; y < rect->h; y += 8)
    {
        for (int x = 0; x < rect->w; x += 8)
        {
            u8 *to = (u8 *)texture->texture.data + ((rect->y + y) * texture->texture.width + (rect->x + x) * 8) * size;
            for (int n = 0; n < 64; n++)
            {
                const u8 *from = (const u8 *)pixels + (y + n / 8) * pitch + (x + n % 8) * 4;
                u8 *at = to + places[n] * size;
                if (!opaque)
                    *at++ = from[3];
                at[0] = from[2];
                at[1] = from[1];
                at[2] = from[0];
            }
        }
    }

    C3D_TexFlush(&texture->texture);
    return true;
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

// --- the picture ---

static Command *next_command(void)
{
    if (s_commandCount == MOST_COMMANDS)
    {
        fail("too many calls in a picture");
        return NULL;
    }

    Command *command = &s_commands[s_commandCount++];
    memset(command, 0, sizeof(Command));
    command->target = s_target;
    return command;
}

bool SDL_SetRenderTarget(void *renderer, Texture *texture)
{
    s_target = texture ? texture : &s_top;
    return true;
}

bool SDL_SetRenderDrawColor(void *renderer, u8 red, u8 green, u8 blue, u8 alpha)
{
    s_colour = (u32)red << 24 | green << 16 | blue << 8 | alpha;
    return true;
}

bool SDL_RenderClear(void *renderer)
{
    Command *command = next_command();
    if (!command)
        return false;
    command->clear = s_colour;
    return true;
}

/// The village draws rectangles alone, always with the same six corners of four: its indices are not read.
bool SDL_RenderGeometry(void *renderer, Texture *texture, const Vertex *vertices, int vertexCount, const int *indices, int indexCount)
{
    int quads = vertexCount / 4;
    if (s_quads + quads > MOST_QUADS)
        return fail("too many rectangles in a picture");
    Command *command = next_command();
    if (!command)
        return false;
    memcpy(s_vertices[s_turn] + s_quads * 4, vertices, vertexCount * sizeof(Vertex));
    command->texture = texture;
    command->blend = texture->blend;
    command->first = s_quads;
    command->count = quads;
    s_quads += quads;
    return true;
}

static void set_blend(u32 blend)
{
    GPU_BLENDFACTOR from = GPU_ONE, under = GPU_ZERO;
    if (blend == BLEND_OVER)
        from = GPU_SRC_ALPHA, under = GPU_ONE_MINUS_SRC_ALPHA;
    else if (blend == BLEND_ADD)
        from = GPU_SRC_ALPHA, under = GPU_ONE;
    else if (blend == BLEND_MULTIPLY)
        from = GPU_DST_COLOR, under = GPU_ZERO;
    C3D_AlphaBlend(GPU_BLEND_ADD, GPU_BLEND_ADD, from, under, GPU_ZERO, GPU_ONE);
}

#ifdef MEASURE
/// Writes what a picture asks of the GPU, and what is left of the memory, every ten seconds.
static void measure(const Vertex *vertices)
{
    static int pictures;
    static float most, longest;
    float pixels = 0;
    for (int n = 0; n < s_commandCount; n++)
    {
        const Command *command = &s_commands[n];
        for (int quad = 0; quad < command->count; quad++)
        {
            const Vertex *corner = vertices + (command->first + quad) * 4;
            float wide = fminf(corner[3].x, command->target->width) - fmaxf(corner[0].x, 0);
            float high = fminf(corner[3].y, command->target->height) - fmaxf(corner[0].y, 0);
            pixels += wide > 0 && high > 0 ? wide * high : 0;
        }
    }

    most = fmaxf(most, pixels);
    longest = fmaxf(longest, C3D_GetProcessingTime());
    if (++pictures % 600)
        return;
    FILE *file = fopen("sdmc:/village-measure.txt", "a");
    if (!file)
        return;
    fprintf(file, "MEASURE pixels %.0f (%.1f screens) citro3d %.1f ms linear free %lu KiB heap used %u KiB system free %lu KiB\n", most, most / (400 * 240), longest,
        linearSpaceFree() / 1024, mallinfo().uordblks / 1024, osGetMemRegionFree(MEMREGION_APPLICATION) / 1024);
    fclose(file);
    most = longest = 0;
}
#endif

bool SDL_RenderPresent(void *renderer)
{
    Vertex *vertices = s_vertices[s_turn];
#ifdef MEASURE
    measure(vertices);
#endif
    if (!s_leaving)
    {
        GSPGPU_FlushDataCache(vertices, s_quads * 4 * sizeof(Vertex));
        C3D_FrameBegin(C3D_FRAME_SYNCDRAW);
        Texture *on = NULL;
        for (int n = 0; n < s_commandCount; n++)
        {
            const Command *command = &s_commands[n];
            if (!command->texture)
                C3D_RenderTargetClear(command->target->target, C3D_CLEAR_COLOR, command->clear, 0);
            if (command->target != on)
            {
                on = command->target;
                C3D_FrameDrawOn(on->target);
                C3D_FVUnifMtx4x4(GPU_VERTEX_SHADER, s_projection, &on->projection);
            }

            if (!command->texture)
                continue;
            C3D_Tex *texture = &command->texture->texture;
            C3D_TexBind(0, texture);
            C3D_FVUnifSet(GPU_VERTEX_SHADER, s_scale, (float)command->texture->width / texture->width,
                -(float)command->texture->height / texture->height, 0, 0);
            set_blend(command->blend);
            C3D_BufInfo *buffer = C3D_GetBufInfo();
            BufInfo_Init(buffer);
            BufInfo_Add(buffer, vertices + command->first * 4, sizeof(Vertex), 3, 0x210);
            C3D_DrawElements(GPU_TRIANGLES, command->count * 6, C3D_UNSIGNED_SHORT, s_indices);
        }

        C3D_FrameEnd(0);
    }

    s_turn ^= 1;
    s_commandCount = s_quads = 0;
    s_target = &s_top;
    return true;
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

void *SDL_OpenGamepad(u32 which) { return &s_top; }

bool SDL_GetGamepadButton(void *gamepad, int button)
{
    // SDL counts them by their place: B is at the bottom here
    static const u32 keys[15] =
    {
        KEY_B, KEY_A, KEY_Y, KEY_X, KEY_SELECT, 0, KEY_START, 0, 0, KEY_L, KEY_R, KEY_DUP, KEY_DDOWN, KEY_DLEFT, KEY_DRIGHT,
    };
    return button >= 0 && button < 15 && (hidKeysHeld() & keys[button]) != 0;
}

s16 SDL_GetGamepadAxis(void *gamepad, int axis)
{
    circlePosition stick;
    hidCircleRead(&stick);
    int value = (axis == 0 ? stick.dx : axis == 1 ? -stick.dy : 0) * 210;
    return value > 32767 ? 32767 : value < -32768 ? -32768 : value;
}
