using System;
using System.IO;
using System.Runtime.InteropServices;

namespace Village;

/// <summary>The prints: what is kept of each surface and photograph, made when it is first drawn on, given back when nobody has it.</summary>
public sealed unsafe partial class SdlArtist
{
    public Canvas PenFor(Surface surface) => new SdlCanvas(this, surface);

    internal Print PrintOf(Picture picture, int width, int height)
    {
        Print print = new Print(width, height) { Owner = GCHandle.Alloc(picture, GCHandleType.Weak) };
        picture.Backing = print;
        _prints.Add(print);
        return print;
    }

    /// <summary>A print of a surface about to be drawn on for the first time, or since it was given a size: empty, with a plate.</summary>
    internal void Prepare(Print print, int width, int height, bool isScreen)
    {
        if (print.Width != width || print.Height != height)
        {
            Empty(print);
            (print.Width, print.Height) = (width, height);
        }

        print.IsBlank = false;
        print.IsOpaque = false;
        if (Textures.KeepsLittle && !isScreen && Math.Max(width, height) > Textures.Most)
        {
            if (print.Store is Recipe old)
            {
                old.Clear();
                return;
            }

            if (print.Parts.Length == 0)
            {
                print.Store = new Recipe(this, width, height);
                return;
            }
        }

        if (print.Parts.Length == 0)
        {
            if (!isScreen && SharedPage.Suits(width, height))
            {
                Settle(print);
            }
            else
            {
                print.Cut(this, true);
            }
        }

        Wipe(print);
    }

    // --- where little is kept ---

    /// <summary>The page a part of that picture is on, and where: made now if it was not there.</summary>
    internal Print Need(Store store, int part, out int x, out int y)
    {
        Patches patches = store is Stock ? _artwork ??= new Patches(this, 1024, 1024, Textures.ArtworkPages, false) : _grounds ??= new Patches(this, 1024, 512, Textures.GroundPages, true);
        return patches.Need(store, part, out x, out y);
    }

    /// <summary>No part of that picture is as it was.</summary>
    internal void Forget(Store store) => (store is Stock ? _artwork : _grounds)?.Forget(store);

    /// <summary>A surface told as a recipe, and asked for something no recipe tells: from now on it has pixels.</summary>
    internal void Paint(Print print)
    {
        if (print.Store is not Recipe recipe)
        {
            return;
        }

        DrawOutReaders(print);
        Forget(recipe);
        print.Store = null;
        print.Cut(this, true);
        Wipe(print);
        recipe.Paint(print);
    }

    private void Settle(Print print)
    {
        for (int i = 0; i < _pages.Count; i++)
        {
            if (_pages[i].Take(print.Width, print.Height, out int x, out int y))
            {
                print.Settle(_pages[i], x, y);
                return;
            }
        }

        int side = Math.Min(PageSide, Textures.Most);
        SharedPage page = new SharedPage(new Plate(this, side, side, true));
        _pages.Add(page);
        // Its white corner, on nothing: a texture is made with whatever was in the memory
        Ink.Send();
        Aim(page.Plate);
        Sdl.SDL_SetRenderDrawColor(Renderer, 0, 0, 0, 0);
        Sdl.SDL_RenderClear(Renderer);
        Ink.Plate.Set(Blend.Copy, false);
        Square(Ink.Plate, 0, 0, 8, 8, Ink.Plate.WhiteU, Ink.Plate.WhiteV, Ink.Plate.WhiteU, Ink.Plate.WhiteV);
        (page.Plate.HasWhite, page.Plate.WhiteU, page.Plate.WhiteV) = (true, 4f / side, 4f / side);
        page.Take(print.Width, print.Height, out int left, out int top);
        print.Settle(page, left, top);
    }

    internal void Wipe(Print print)
    {
        DrawOutReaders(print);
        print.Version++;
        if (print.Page != null)
        {
            Brush.On(print, Blend.KeepOut, null);
            Brush.Dip(0xff000000, 1);
            Brush.Rect(0, 0, print.Width, print.Height);
            return;
        }

        for (int i = 0; i < print.Parts.Length; i++)
        {
            print.Parts[i].Plate.Wipe(0);
            print.Parts[i].Written = print.Parts[i].Plate.Stamp;
        }
    }

    /// <summary>
    /// A surface drawn from another of the same page: no texture can be read while
    /// it is drawn on, so it leaves for a plate of its own.
    /// </summary>
    internal void MoveOut(Print print)
    {
        DrawOutReaders(print);
        DrawOut(print.Parts[0].Plate);
        Print.Part old = print.Parts[0];
        SharedPage page = print.Page!;
        print.Page = null;
        print.Cut(this, true);
        Plate plate = print.Parts[0].Plate;
        Aim(plate);
        Sdl.SDL_SetRenderDrawColor(Renderer, 0, 0, 0, 0);
        Sdl.SDL_RenderClear(Renderer);
        old.Plate.Set(Blend.Copy, false);
        float wide = old.Plate.Width, high = old.Plate.Height;
        Square(old.Plate, 0, 0, print.Width, print.Height, old.OnX / wide, old.OnY / high, (old.OnX + print.Width) / wide, (old.OnY + print.Height) / high);
        page.Give(old.OnX, old.OnY, print.Width, print.Height);
    }

    /// <summary>Gives back all a print has.</summary>
    internal void Empty(Print print)
    {
        DrawOutReaders(print);
        if (print.Store != null)
        {
            Forget(print.Store);
            print.Store = null;
        }

        if (print.Page != null)
        {
            ref Print.Part part = ref print.Parts[0];
            print.Page.Give(part.OnX, part.OnY, print.Width, print.Height);
            print.Page = null;
        }
        else
        {
            for (int i = 0; i < print.Parts.Length; i++)
            {
                DrawOut(print.Parts[i].Plate);
                if (_aimed == print.Parts[i].Plate)
                {
                    Aim(null);
                }

                print.Parts[i].Plate.Destroy();
            }
        }

        print.Parts = Array.Empty<Print.Part>();
        print.IsBlank = true;
        for (int i = 0; print.Smaller != null && i < print.Smaller.Length; i++)
        {
            if (print.Smaller[i] != null)
            {
                Empty(print.Smaller[i]!);
            }
        }

        print.Smaller = null;
    }

    /// <summary>The same picture at half its size, `level` times over, each pixel the average of four.</summary>
    internal Print Smaller(Print print, int level)
    {
        if (level <= 0)
        {
            return print;
        }

        print.Smaller ??= new Print?[16];
        if (print.SmallerVersion != print.Version)
        {
            print.SmallerVersion = print.Version;
            for (int i = 0; i < print.Smaller.Length && print.Smaller[i] != null; i++)
            {
                print.Smaller[i]!.IsBlank = true;
            }
        }

        Print from = print;
        for (int i = 0; i < Math.Min(level, print.Smaller.Length) && (from.Width > 1 || from.Height > 1); i++)
        {
            int width = Math.Max(1, from.Width / 2), height = Math.Max(1, from.Height / 2);
            Print to = print.Smaller[i] ??= new Print(width, height);
            if (to.IsBlank)
            {
                if (to.Parts.Length == 0)
                {
                    to.Cut(this, true);
                }

                to.IsBlank = false;
                Wipe(to);
                Brush.On(to, Blend.Over, null);
                Brush.Picture(from, 0, 0, from.Width, from.Height, (double)width / from.Width, 0, 0, (double)height / from.Height, 0, 0, true, false, 1);
            }

            from = to;
        }

        return from;
    }

    // --- photographs ---

    /// <summary>Reads a PNG, or the JPEG of a member, into that photo. One that cannot be read is lost, as in a browser.</summary>
    public void Develop(Photo photo, byte[] png)
    {
        Png.Picture picture = default;
        Stock? stock = null;
        bool isOpaque = false;
        try
        {
            if (Stock.Is(png))
            {
                stock = Stock.Read(this, png, out isOpaque);
            }
            else if (Textures.KeepsLittle && Png.SizeOf(png, out int width, out int height) && Math.Max(width, height) > Textures.Most)
            {
                Stock.Folder folder = new Stock.Folder(this);
                Png.Read(png, folder);
                (stock, isOpaque) = (folder.Stock, folder.IsOpaque);
            }
            else
            {
                picture = Jpeg.Is(png) ? Jpeg.Read(png) : Png.Read(png);
            }
        }
        catch (InvalidDataException)
        {
            photo.Lost();
            return;
        }

        if (photo.Backing is Print old)
        {
            Empty(old);
            old.Owner.Target = null;
        }

        if (stock != null)
        {
            Print kept = PrintOf(photo, stock.Width, stock.Height);
            (kept.IsBlank, kept.IsOpaque, kept.Store) = (false, isOpaque, stock);
            photo.Came(kept.Width, kept.Height);
            return;
        }

        Print print = PrintOf(photo, picture.Width, picture.Height);
        print.IsBlank = false;
        print.IsOpaque = Alphas.Multiply(picture.Rgba.AsSpan(0, picture.Width * picture.Height * 4));
        print.Cut(this, false);
        for (int i = 0; i < print.Parts.Length; i++)
        {
            Send(ref print.Parts[i], picture);
        }

        photo.Came(picture.Width, picture.Height);
    }

    /// <summary>A part of a photograph, some rows at a time: the picture is large, what is copied of it is not.</summary>
    private static void Send(ref Print.Part part, Png.Picture picture)
    {
        int wide = part.ToX - part.FromX;
        byte[] rows = new byte[wide * 4 * StripRows];
        for (int y = part.FromY; y < part.ToY; y += StripRows)
        {
            int high = Math.Min(StripRows, part.ToY - y);
            for (int i = 0; i < high; i++)
            {
                picture.Rgba.AsSpan((((y + i) * picture.Width) + part.FromX) * 4, wide * 4).CopyTo(rows.AsSpan(i * wide * 4));
            }

            part.Plate.Upload(0, y - part.FromY, wide, high, rows, true);
        }
    }
}
