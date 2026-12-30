using System.Runtime.InteropServices;
using System.Text;

namespace Village;

internal struct Picture
{
    public ushort Page, X, Y, Width, Height;
    public short OffsetX, OffsetY;
}

/// <summary>What pieces of one kind look like: their frames, and which of their rows lean with the wind.</summary>
internal struct Kind
{
    public ushort First, Frames, FrameMs, Tall, SwayTop, SwayRows;
    public float Reach, Least, Slide;
}

/// <summary>A piece that stands, at its place in pixels of the artwork.</summary>
internal struct Piece
{
    public float Depth, TileX, TileY;
    public ushort Kind;
    public short X, Y;
}

internal struct Lamp
{
    public float X, Y, TileX, TileY;
    public ushort Reach;
    public byte Colour;
    public bool Flickers;
}

internal struct Pane
{
    public ushort Piece, Width, Height, Picture;
    public short X, Y;
    public byte Colour, Flags;
    public uint Seed;
}

internal struct Hollow
{
    public short X, Y;
    public ushort Shape;
    public float At;
}

internal struct Glyph
{
    public ushort Picture, Advance;
}

/// <summary>The commons, read from the file tools/pack-village.py writes.</summary>
internal sealed unsafe class World
{
    public const int Tile = 16;
    public const int Chunk = 512;
    private const int GlyphLimit = 0x2100;

    public int PageSize, Width, Height;
    public float SpawnX, SpawnY;
    public Picture[] Pictures = [];
    public ushort[] Special = [];
    public Kind[] Kinds = [];
    public Piece[] Pieces = [];
    public Lamp[] Lamps = [];
    public (float Red, float Green, float Blue)[] Colours = [];
    public Pane[] Panes = [];
    public Hollow[] Hollows = [];
    public nint[] Pages = [];
    public nint[] Ground = [];
    public int GroundColumns, GroundRows;
    private readonly Glyph[] _glyphs = new Glyph[GlyphLimit];
    private byte[] _blocked = [];
    private int _blockedRow;

    public ref readonly Glyph GlyphOf(char letter) => ref _glyphs[letter < GlyphLimit ? letter : '?'];

    /// <summary>Whether a quarter of a tile is taken.</summary>
    public bool IsBlocked(int x, int y)
        => x < 0 || y < 0 || x >= Width * 4 || y >= Height * 4 || (_blocked[(y * _blockedRow) + (x >> 3)] & (1 << (x & 7))) != 0;

    public static World Load(Machine machine, nint renderer)
    {
        using FileStream file = new(machine.WorldPath, FileMode.Open, FileAccess.Read, FileShare.Read, 65536);
        using BinaryReader read = new(file, Encoding.UTF8);
        if (read.ReadUInt32() != 0x31474C56)
        {
            throw new InvalidDataException($"{machine.WorldPath} is not a village");
        }

        World world = new() { PageSize = read.ReadUInt16() };
        world.Pages = new nint[read.ReadUInt16()];
        world.Width = read.ReadUInt16();
        world.Height = read.ReadUInt16();
        int tiles = read.ReadUInt16();
        world.SpawnX = read.ReadSingle();
        world.SpawnY = read.ReadSingle();
        ushort[] index = new ushort[world.Width * world.Height];
        read.BaseStream.ReadExactlyInto(index);
        world.Pictures = new Picture[read.ReadUInt16()];
        read.BaseStream.ReadExactlyInto(world.Pictures);
        world.Special = new ushort[read.ReadUInt16()];
        read.BaseStream.ReadExactlyInto(world.Special);

        world.Kinds = new Kind[read.ReadUInt16()];
        for (int n = 0; n < world.Kinds.Length; n++)
        {
            world.Kinds[n] = new Kind
            {
                First = read.ReadUInt16(), Frames = read.ReadUInt16(), FrameMs = read.ReadUInt16(), Tall = read.ReadUInt16(),
                SwayTop = read.ReadUInt16(), SwayRows = read.ReadUInt16(),
                Reach = read.ReadSingle(), Least = read.ReadSingle(), Slide = read.ReadSingle(),
            };
        }

        world.Pieces = new Piece[read.ReadUInt16()];
        for (int n = 0; n < world.Pieces.Length; n++)
        {
            world.Pieces[n] = new Piece
            {
                Depth = read.ReadSingle(), Kind = read.ReadUInt16(), X = read.ReadInt16(), Y = read.ReadInt16(),
                TileX = read.ReadSingle(), TileY = read.ReadSingle(),
            };
        }

        world.Lamps = new Lamp[read.ReadUInt16()];
        for (int n = 0; n < world.Lamps.Length; n++)
        {
            world.Lamps[n] = new Lamp
            {
                X = read.ReadSingle(), Y = read.ReadSingle(), Reach = read.ReadUInt16(), Colour = read.ReadByte(), Flickers = read.ReadByte() != 0,
                TileX = read.ReadSingle(), TileY = read.ReadSingle(),
            };
        }

        world.Colours = new (float, float, float)[read.ReadUInt16()];
        for (int n = 0; n < world.Colours.Length; n++)
        {
            world.Colours[n] = (read.ReadByte() / 255f, read.ReadByte() / 255f, read.ReadByte() / 255f);
        }

        world.Panes = new Pane[read.ReadUInt16()];
        for (int n = 0; n < world.Panes.Length; n++)
        {
            world.Panes[n] = new Pane
            {
                Piece = read.ReadUInt16(), X = read.ReadInt16(), Y = read.ReadInt16(), Width = read.ReadUInt16(), Height = read.ReadUInt16(),
                Picture = read.ReadUInt16(), Colour = read.ReadByte(), Flags = read.ReadByte(), Seed = read.ReadUInt32(),
            };
        }

        world.Hollows = new Hollow[read.ReadUInt16()];
        for (int n = 0; n < world.Hollows.Length; n++)
        {
            world.Hollows[n] = new Hollow { X = read.ReadInt16(), Y = read.ReadInt16(), Shape = read.ReadUInt16(), At = read.ReadSingle() };
        }

        int glyphs = read.ReadUInt16();
        for (int n = 0; n < glyphs; n++)
        {
            ushort code = read.ReadUInt16();
            world._glyphs[code] = new Glyph { Picture = read.ReadUInt16(), Advance = read.ReadUInt16() };
        }

        world._blockedRow = ((world.Width * 4) + 7) / 8;
        world._blocked = read.ReadBytes(world._blockedRow * world.Height * 4);
        world.LayGround(renderer, machine.GroundPixels, index, read.ReadBytes(tiles * Tile * Tile * 4));
        world.ReadPages(renderer, read);
        return world;
    }

    /// <summary>Puts the tiles of the ground together on a few large textures: a picture of the screen then takes six quads and not five hundred.</summary>
    private void LayGround(nint renderer, uint format, ushort[] index, byte[] tiles)
    {
        const int across = Chunk / Tile;
        GroundColumns = (Width + across - 1) / across;
        GroundRows = (Height + across - 1) / across;
        Ground = new nint[GroundColumns * GroundRows];
        uint[] pixels = new uint[Chunk * Chunk];
        ReadOnlySpan<uint> from = MemoryMarshal.Cast<byte, uint>(tiles);
        for (int n = 0; n < Ground.Length; n++)
        {
            Array.Clear(pixels);
            int left = n % GroundColumns * across, top = n / GroundColumns * across;
            for (int y = top; y < Math.Min(Height, top + across); y++)
            {
                for (int x = left; x < Math.Min(Width, left + across); x++)
                {
                    int tile = index[(y * Width) + x] * Tile * Tile;
                    for (int row = 0; row < Tile; row++)
                    {
                        from.Slice(tile + (row * Tile), Tile).CopyTo(pixels.AsSpan(((((y - top) * Tile) + row) * Chunk) + ((x - left) * Tile), Tile));
                    }
                }
            }

            Ground[n] = MakeTexture(renderer, Chunk, Sdl.ScaleNearest, format);
            fixed (uint* data = pixels)
            {
                Sdl.Check(Sdl.SDL_UpdateTexture(Ground[n], null, data, Chunk * 4) != 0, "the ground");
            }
        }
    }

    /// <summary>Hands the pages to SDL a band at a time, so that no page is whole in the memory of the game.</summary>
    private void ReadPages(nint renderer, BinaryReader read)
    {
        const int rows = 64;
        byte[] band = new byte[PageSize * rows * 4];
        for (int n = 0; n < Pages.Length; n++)
        {
            Pages[n] = MakeTexture(renderer, PageSize, Sdl.ScaleNearest);
            for (int y = 0; y < PageSize; y += rows)
            {
                read.BaseStream.ReadExactly(band);
                SdlRect rect = new() { X = 0, Y = y, Width = PageSize, Height = rows };
                fixed (byte* data = band)
                {
                    Sdl.Check(Sdl.SDL_UpdateTexture(Pages[n], &rect, data, PageSize * 4) != 0, "a page of pictures");
                }
            }
        }
    }

    public static nint MakeTexture(nint renderer, int size, int scale, uint format = Sdl.PixelsRgba)
    {
        nint texture = Sdl.SDL_CreateTexture(renderer, format, Sdl.AccessStatic, size, size);
        Sdl.Check(texture != 0, "a texture");
        Sdl.SDL_SetTextureScaleMode(texture, scale);
        return texture;
    }
}

internal static class StreamReading
{
    /// <summary>Fills an array of plain values with what comes next in the file.</summary>
    public static void ReadExactlyInto<T>(this Stream stream, T[] values) where T : unmanaged
        => stream.ReadExactly(MemoryMarshal.AsBytes(values.AsSpan()));
}
