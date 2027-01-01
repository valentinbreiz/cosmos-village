using System;
using System.Collections.Generic;

namespace Village;

/// <summary>
/// A texture of SDL, and, when it is drawn on, all that waits to be drawn on
/// it. What shares a source, a blend and a clip goes in one call. A drawing may
/// join an earlier call when nothing drawn since touches the same place: 32 by
/// 32 cells say what each call has touched. So the order one sees never changes.
/// </summary>
internal sealed unsafe class Plate
{
    /// <summary>`Either`: for a source drawn pixel for pixel, where the two scale modes give the same.</summary>
    public const byte Nearest = 0, Smooth = 1, Either = 2;
    private const int Cells = 32, LookBack = 12;

    private struct Batch
    {
        public Plate Source;
        public Sdl.Rect Clip;
        /// <summary>All it touches: one past the last pixel on the right and at the bottom.</summary>
        public int Left, Top, Right, Bottom;
        public int First, Last;
        public Blend Blend;
        public byte Scale;
        public bool IsClipped;
    }

    /// <summary>Indices that follow one another; a call is a chain of them.</summary>
    private struct Run
    {
        public int From, Count, Next;
    }

    private readonly SdlArtist _artist;
    private readonly float _across, _down;
    private Batch[] _batches = Array.Empty<Batch>();
    private uint[] _touched = Array.Empty<uint>();
    private Run[] _runs = Array.Empty<Run>();
    private int _batchCount, _runCount, _vertexCount, _indexCount;
    private uint _mode = uint.MaxValue;
    private int _scale = -1;

    public Sdl.Vertex[] Vertices = Array.Empty<Sdl.Vertex>();
    public int[] Indices = Array.Empty<int>();

    public nint Texture { get; private set; }
    public readonly int Width, Height;
    /// <summary>Where it is white, for what has a colour and no picture. Only where HasWhite.</summary>
    public float WhiteU, WhiteV;
    public bool HasWhite;

    /// <summary>Its place among those with something waiting, or -1.</summary>
    public int Slot = -1;
    /// <summary>How many times it was drawn out: what was written on it at this very count still waits.</summary>
    public int Stamp;
    /// <summary>It reads a print that still waits to be drawn, or is read so: only one of the two at a time, or they could wait for one another.</summary>
    public bool ReadsWaiting, IsAwaited;
    public readonly List<Print> Reads = new List<Print>();

    /// <summary>The colour all of it takes first, when it is wiped.</summary>
    private uint _wipe;
    private bool _isWiped;

    public Plate(SdlArtist artist, int width, int height, bool isTarget)
    {
        _artist = artist;
        Width = width;
        Height = height;
        _across = (float)Cells / width;
        _down = (float)Cells / height;
        Texture = Made(isTarget);
        if (Texture == 0)
        {
            artist.MakeRoom();
            Texture = Made(isTarget);
        }

        Sdl.Check(Texture != 0, "a texture");
        artist.TexturesMade++;
        artist.TextureBytes += (long)width * height * 4;
    }

    private nint Made(bool isTarget) => Sdl.SDL_CreateTexture(_artist.Renderer, Sdl.Rgba, isTarget ? Sdl.AccessTarget : Sdl.AccessStatic, Width, Height);

    public void Destroy()
    {
        Sdl.SDL_DestroyTexture(Texture);
        Texture = 0;
        _artist.TextureBytes -= (long)Width * Height * 4;
        // The next one draws as much, most likely
        if (Vertices.Length > _artist.SpareVertices.Length)
        {
            _artist.SpareVertices = Vertices;
        }

        if (Indices.Length > _artist.SpareIndices.Length)
        {
            _artist.SpareIndices = Indices;
        }

        Vertices = Array.Empty<Sdl.Vertex>();
        Indices = Array.Empty<int>();
    }

    /// <summary>`isUnseen`: no drawing that waits or that the GPU has reads that place, there is nothing to wait for.</summary>
    public void Upload(int x, int y, int width, int height, ReadOnlySpan<byte> pixels, bool isUnseen = false)
    {
        if (width <= 0 || height <= 0)
        {
            return;
        }

        // What is handed to SDL is measured first: it reads without looking
        if (x < 0 || y < 0 || x + width > Width || y + height > Height || pixels.Length < width * height * 4)
        {
            throw new ArgumentOutOfRangeException(nameof(pixels));
        }

        Sdl.Rect to = new Sdl.Rect { X = x, Y = y, Width = width, Height = height };
        fixed (byte* from = pixels)
        {
            Sdl.Check((isUnseen ? Sdl.UpdateUnseen(Texture, &to, from, width * 4) : Sdl.SDL_UpdateTexture(Texture, &to, from, width * 4)) != 0, "the pixels of a texture");
        }

        _artist.BytesUploaded += width * height * 4;
    }

    // --- what waits ---

    /// <summary>All of it takes that colour, and what waited is forgotten: nobody would see it.</summary>
    public void Wipe(uint colour)
    {
        _artist.Wake(this);
        Forget();
        _isWiped = true;
        _wipe = colour;
    }

    private void Forget()
    {
        _batchCount = 0;
        _runCount = 0;
        _vertexCount = 0;
        _indexCount = 0;
        _isWiped = false;
        ulong mine = 1UL << Slot;
        for (int i = 0; i < Reads.Count; i++)
        {
            Reads[i].Readers &= ~mine;
        }

        Reads.Clear();
        ReadsWaiting = false;
    }

    /// <summary>
    /// The call a drawing within these pixels goes into, a new one if it must.
    /// Without a source it has a colour only, and takes any that has white in it.
    /// </summary>
    public int Join(Plate? source, byte scale, Blend way, bool isClipped, in Sdl.Rect clip, int left, int top, int right, int bottom)
    {
        _artist.Wake(this);
        int column = Math.Clamp((int)(left * _across), 0, Cells - 1), lastColumn = Math.Clamp((int)((right - 0.01f) * _across), column, Cells - 1);
        int row = Math.Clamp((int)(top * _down), 0, Cells - 1), lastRow = Math.Clamp((int)((bottom - 0.01f) * _down), row, Cells - 1);
        uint columns = (uint.MaxValue << column) & (uint.MaxValue >> (Cells - 1 - lastColumn));
        int found = -1;
        for (int i = _batchCount - 1, least = Math.Max(0, _batchCount - LookBack); i >= least && found < 0; i--)
        {
            // Lighten in part looks at the target once for the whole call: nothing in it may lie over another
            if (Suits(ref _batches[i], source, scale, way, isClipped, clip, left, top, right, bottom) && !(way == Blend.LightenPart && Touches(i, columns, row, lastRow)))
            {
                found = i;
            }
            else if (Touches(i, columns, row, lastRow))
            {
                break;
            }
        }

        if (found < 0)
        {
            found = Add(source ?? _artist.Ink.Plate, source == null ? Smooth : scale, way, isClipped, clip);
        }

        ref Batch batch = ref _batches[found];
        batch.Left = Math.Min(batch.Left, left);
        batch.Top = Math.Min(batch.Top, top);
        batch.Right = Math.Max(batch.Right, right);
        batch.Bottom = Math.Max(batch.Bottom, bottom);
        if (batch.Scale == Either && source != null)
        {
            batch.Scale = scale;
        }

        Span<uint> touched = _touched.AsSpan(found * Cells, Cells);
        for (int y = row; y <= lastRow; y++)
        {
            touched[y] |= columns;
        }

        return found;
    }

    public Plate SourceOf(int batch) => _batches[batch].Source;

    private bool Touches(int batch, uint columns, int row, int lastRow)
    {
        Span<uint> touched = _touched.AsSpan(batch * Cells, Cells);
        for (int y = row; y <= lastRow; y++)
        {
            if ((touched[y] & columns) != 0)
            {
                return true;
            }
        }

        return false;
    }

    private static bool Suits(ref Batch batch, Plate? source, byte scale, Blend way, bool isClipped, in Sdl.Rect clip, int left, int top, int right, int bottom)
    {
        if (batch.Blend != way)
        {
            return false;
        }

        if (source == null ? !batch.Source.HasWhite : batch.Source != source || (scale != batch.Scale && scale != Either && batch.Scale != Either))
        {
            return false;
        }

        ref Sdl.Rect its = ref batch.Clip;
        if (!isClipped)
        {
            return !batch.IsClipped || (left >= its.X && top >= its.Y && right <= its.X + its.Width && bottom <= its.Y + its.Height);
        }

        return batch.IsClipped && its.X == clip.X && its.Y == clip.Y && its.Width == clip.Width && its.Height == clip.Height;
    }

    private int Add(Plate source, byte scale, Blend way, bool isClipped, in Sdl.Rect clip)
    {
        if (_batchCount == _batches.Length)
        {
            Array.Resize(ref _batches, Math.Max(16, _batchCount * 2));
            Array.Resize(ref _touched, _batches.Length * Cells);
        }

        Array.Clear(_touched, _batchCount * Cells, Cells);
        _batches[_batchCount] = new Batch
        {
            Source = source, Scale = scale, Blend = way, IsClipped = isClipped, Clip = clip, First = -1, Last = -1, Left = int.MaxValue, Top = int.MaxValue, Right = int.MinValue, Bottom = int.MinValue,
        };
        return _batchCount++;
    }

    /// <summary>Room in a call for that many: gives the first vertex, and where its indices begin.</summary>
    public int Room(int batch, int vertices, int indices, out int firstIndex)
    {
        int first = _vertexCount;
        firstIndex = _indexCount;
        _vertexCount += vertices;
        _indexCount += indices;
        if (Vertices.Length == 0)
        {
            (Vertices, _artist.SpareVertices) = (_artist.SpareVertices, Vertices);
        }

        if (Indices.Length == 0)
        {
            (Indices, _artist.SpareIndices) = (_artist.SpareIndices, Indices);
        }

        if (_vertexCount > Vertices.Length)
        {
            Array.Resize(ref Vertices, Math.Max(_vertexCount, Math.Max(64, Vertices.Length * 2)));
        }

        if (_indexCount > Indices.Length)
        {
            Array.Resize(ref Indices, Math.Max(_indexCount, Math.Max(96, Indices.Length * 2)));
        }

        ref Batch into = ref _batches[batch];
        if (into.Last >= 0 && _runs[into.Last].From + _runs[into.Last].Count == firstIndex)
        {
            _runs[into.Last].Count += indices;
            return first;
        }

        if (_runCount == _runs.Length)
        {
            Array.Resize(ref _runs, Math.Max(32, _runCount * 2));
        }

        _runs[_runCount] = new Run { From = firstIndex, Count = indices, Next = -1 };
        if (into.Last >= 0)
        {
            _runs[into.Last].Next = _runCount;
        }
        else
        {
            into.First = _runCount;
        }

        into.Last = _runCount++;
        return first;
    }

    // --- drawn out ---

    /// <summary>Draws all that waits. Whoever it reads is drawn out already (SdlArtist.DrawOut).</summary>
    public void Flush()
    {
        _artist.Aim(this);
        nint renderer = _artist.Renderer;
        if (_isWiped)
        {
            Sdl.SDL_SetRenderDrawColor(renderer, (byte)_wipe, (byte)(_wipe >> 8), (byte)(_wipe >> 16), (byte)(_wipe >> 24));
            Sdl.SDL_RenderClear(renderer);
        }

        fixed (Sdl.Vertex* vertices = Vertices)
        {
            Sdl.Load(vertices, _vertexCount);
        }

        bool wasClipped = false;
        for (int i = 0; i < _batchCount; i++)
        {
            ref Batch batch = ref _batches[i];
            if (batch.First < 0)
            {
                continue;
            }

            bool isBeside = batch.Blend == Blend.LightenPart && Blends.CanLighten;
            if (isBeside)
            {
                if (wasClipped)
                {
                    Sdl.SDL_SetRenderClipRect(renderer, null);
                    wasClipped = false;
                }

                LightenPart(ref batch);
                continue;
            }

            if (batch.IsClipped)
            {
                Sdl.Rect clip = batch.Clip;
                Sdl.SDL_SetRenderClipRect(renderer, &clip);
            }
            else if (wasClipped)
            {
                Sdl.SDL_SetRenderClipRect(renderer, null);
            }

            wasClipped = batch.IsClipped;
            batch.Source.Set(batch.Blend, batch.Scale == Smooth);
            Draw(ref batch);
        }

        if (wasClipped)
        {
            Sdl.SDL_SetRenderClipRect(renderer, null);
        }

        Forget();
        IsAwaited = false;
        Stamp++;
    }

    /// <summary>
    /// Lighten in part: max(target, source over target), which no blend does.
    /// Beside a copy of the target: the source less what the target has of it, and
    /// never under nothing, is what is to be added to the target. Only where the
    /// call draws: around it and between its pieces, what is beside is the copy still.
    /// </summary>
    private void LightenPart(ref Batch batch)
    {
        batch.Left = Math.Max(0, batch.Left);
        batch.Top = Math.Max(0, batch.Top);
        batch.Right = Math.Min(Width, batch.Right);
        batch.Bottom = Math.Min(Height, batch.Bottom);
        Plate beside = _artist.Beside(Width, Height);
        _artist.Aim(beside);
        _artist.Lay(this, Blend.Copy, batch.Left, batch.Top, batch.Right, batch.Bottom);
        batch.Source.Set(Blend.LighterBy, batch.Scale == Smooth);
        Clip(ref batch);
        Draw(ref batch);
        Unclip(ref batch);
        _artist.Aim(this);
        beside.Set(Blend.LightenPart, false);
        Clip(ref batch);
        for (int at = batch.First; at >= 0; at = _runs[at].Next)
        {
            _artist.LayWhere(beside, Vertices, Indices.AsSpan(_runs[at].From, _runs[at].Count));
        }

        Unclip(ref batch);
    }

    /// <summary>For the plate aimed at: SDL keeps a clip for each.</summary>
    private void Clip(ref Batch batch)
    {
        if (batch.IsClipped)
        {
            Sdl.Rect clip = batch.Clip;
            Sdl.SDL_SetRenderClipRect(_artist.Renderer, &clip);
        }
    }

    private void Unclip(ref Batch batch)
    {
        if (batch.IsClipped)
        {
            Sdl.SDL_SetRenderClipRect(_artist.Renderer, null);
        }
    }

    private void Draw(ref Batch batch)
    {
        int[] indices = Indices;
        int from = _runs[batch.First].From, count = _runs[batch.First].Count;
        if (_runs[batch.First].Next >= 0)
        {
            indices = _artist.Gathered;
            from = 0;
            count = 0;
            for (int at = batch.First; at >= 0; at = _runs[at].Next)
            {
                ref Run run = ref _runs[at];
                if (count + run.Count > indices.Length)
                {
                    Array.Resize(ref _artist.Gathered, Math.Max(count + run.Count, indices.Length * 2));
                    indices = _artist.Gathered;
                }

                Array.Copy(Indices, run.From, indices, count, run.Count);
                count += run.Count;
            }
        }

        fixed (Sdl.Vertex* vertices = Vertices)
        fixed (int* first = indices)
        {
            Sdl.Check(Sdl.Draw(_artist.Renderer, batch.Source.Texture, vertices, _vertexCount, first + from, count) != 0, "a drawing");
        }

        _artist.DrawCalls++;
        _artist.Triangles += count / 3;
    }

    /// <summary>How it is laid on another, told to SDL only when it changes.</summary>
    public void Set(Blend way, bool isSmooth)
    {
        uint mode = Blends.Mode(way);
        if (mode != _mode)
        {
            _mode = mode;
            Sdl.SDL_SetTextureBlendMode(Texture, mode);
        }

        int scale = isSmooth ? Sdl.Linear : Sdl.Nearest;
        if (scale != _scale)
        {
            _scale = scale;
            Sdl.SDL_SetTextureScaleMode(Texture, scale);
        }
    }
}
