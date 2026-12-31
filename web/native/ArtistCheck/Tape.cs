using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text.Json;

namespace Village;

/// <summary>What a page asked of its canvases, as recorder.js wrote it down, ready to be played without another word being read.</summary>
internal sealed class Tape
{
    public struct Deed
    {
        public int Canvas;
        public string What;
        public double[] Numbers;
        public string Text;
        public object? With;
    }

    /// <summary>A canvas as it was when it was first seen.</summary>
    public sealed class Start
    {
        public int Width, Height;
        public bool IsMain;
        public byte[]? Pixels;
    }

    public string Name = "";
    public Deed[] Deeds = Array.Empty<Deed>();
    public Photo[] Photos = Array.Empty<Photo>();
    public Surface[] Surfaces = Array.Empty<Surface>();
    public int Compared, Width, Height, Frames;
    public byte[] Seen = Array.Empty<byte>();
    /// <summary>For the drawings: how far apart they may be, and why.</summary>
    public int MostAllowed = 1;
    public double Over8Allowed;
    public string Why = "";

    private static byte[] Unpack(string text)
    {
        using ZLibStream from = new ZLibStream(new MemoryStream(Convert.FromBase64String(text)), CompressionMode.Decompress);
        using MemoryStream to = new MemoryStream();
        from.CopyTo(to);
        return to.ToArray();
    }

    public static Tape Load(JsonElement all, string name, IArtist artist)
    {
        Tape tape = new Tape
        {
            Name = name, Compared = all.GetProperty("compared").GetInt32(), Width = all.GetProperty("width").GetInt32(), Height = all.GetProperty("height").GetInt32(), Seen = Unpack(all.GetProperty("seen").GetString()!),
        };
        if (all.TryGetProperty("allow", out JsonElement allow))
        {
            (tape.MostAllowed, tape.Over8Allowed, tape.Why) = (allow.GetProperty("most").GetInt32(), allow.GetProperty("over8").GetDouble(), allow.GetProperty("why").GetString()!);
        }

        List<byte[]> blobs = new List<byte[]>();
        foreach (JsonElement blob in all.GetProperty("blobs").EnumerateArray())
        {
            blobs.Add(Unpack(blob.GetString()!));
        }

        List<Photo> photos = new List<Photo>();
        foreach (JsonElement image in all.GetProperty("images").EnumerateArray())
        {
            Photo photo = new Photo();
            if (image.GetProperty("png").ValueKind == JsonValueKind.String)
            {
                artist.Develop(photo, Convert.FromBase64String(image.GetProperty("png").GetString()!));
            }
            else
            {
                string file = Path.GetTempFileName();
                Look.SavePng(file, Unpack(image.GetProperty("pixels").GetString()!), image.GetProperty("width").GetInt32(), image.GetProperty("height").GetInt32());
                artist.Develop(photo, File.ReadAllBytes(file));
                File.Delete(file);
            }

            if (photo.Width != image.GetProperty("width").GetInt32())
            {
                throw new InvalidDataException(name + ": a picture of the tape cannot be read");
            }

            photos.Add(photo);
        }

        tape.Photos = photos.ToArray();
        List<Deed> deeds = new List<Deed>();
        List<Surface> surfaces = new List<Surface>();
        foreach (JsonElement op in all.GetProperty("ops").EnumerateArray())
        {
            Deed deed = Read(op, blobs, photos, surfaces);
            if (deed.What == "canvas")
            {
                Start start = (Start)deed.With!;
                while (surfaces.Count <= deed.Canvas)
                {
                    surfaces.Add(null!);
                }

                surfaces[deed.Canvas] = start.IsMain ? Stage.Screen : new Surface(start.Width, start.Height);
            }

            tape.Frames += deed.What == "frame" ? 1 : 0;
            deeds.Add(deed);
        }

        tape.Deeds = deeds.ToArray();
        tape.Surfaces = surfaces.ToArray();
        return tape;
    }

    private static Deed Read(JsonElement op, List<byte[]> blobs, List<Photo> photos, List<Surface> surfaces)
    {
        Deed deed = new Deed { Canvas = op[0].GetInt32(), What = string.Intern(op[1].GetString()!), Text = "" };
        List<double> numbers = new List<double>();
        for (int i = 2; i < op.GetArrayLength(); i++)
        {
            JsonElement one = op[i];
            switch (one.ValueKind)
            {
                case JsonValueKind.Number:
                    numbers.Add(one.GetDouble());
                    break;
                case JsonValueKind.True:
                    numbers.Add(1);
                    break;
                case JsonValueKind.False:
                    numbers.Add(0);
                    break;
                case JsonValueKind.String:
                    deed.Text = string.Intern(one.GetString()!);
                    break;
                case JsonValueKind.Array:
                    Rows<double> rows = new Rows<double>();
                    foreach (JsonElement number in one.EnumerateArray())
                    {
                        rows.Add(number.GetDouble());
                    }

                    deed.With = rows;
                    break;
                case JsonValueKind.Object when one.TryGetProperty("image", out JsonElement image):
                    deed.With = photos[image.GetInt32()];
                    break;
                case JsonValueKind.Object when one.TryGetProperty("canvas", out JsonElement canvas):
                    deed.With = surfaces[canvas.GetInt32()];
                    break;
                case JsonValueKind.Object:
                    Pixels pixels = new Pixels(one.GetProperty("width").GetInt32(), one.GetProperty("height").GetInt32());
                    blobs[one.GetProperty("pixels").GetInt32()].CopyTo(pixels.Data.Data, 0);
                    deed.With = pixels;
                    break;
            }
        }

        deed.Numbers = numbers.ToArray();
        if (deed.What == "canvas")
        {
            int blob = (int)deed.Numbers[3];
            deed.With = new Start { Width = (int)deed.Numbers[0], Height = (int)deed.Numbers[1], IsMain = deed.Numbers[2] != 0, Pixels = blob < 0 ? null : blobs[blob] };
        }

        return deed;
    }
}
