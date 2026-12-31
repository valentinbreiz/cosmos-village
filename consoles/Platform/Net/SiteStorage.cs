using System;
using System.IO;

namespace Village;

/// <summary>What is kept from one evening to the next: a file of this console, where a browser has its localStorage.</summary>
public sealed class SiteStorage
{
    /// <summary>That file, or "": then nothing is kept.</summary>
    public static string Path = "";

    private static PlainObject Read()
    {
        try
        {
            return File.Exists(Path) && Json.Read(File.ReadAllBytes(Path)) is PlainObject kept ? kept : new PlainObject();
        }
        catch (FormatException)
        {
            return new PlainObject();   // cut off as it was written
        }
    }

    private static void Write(PlainObject kept)
    {
        if (Path == "")
        {
            throw new IOException("Nowhere to keep it.");
        }

        File.WriteAllText(Path, Json.Text(kept));
    }

    public string? Get(string key) => Read()[key] as string;

    public void Set(string key, string value)
    {
        PlainObject kept = Read();
        kept[key] = value;
        Write(kept);
    }

    public void Drop(string key)
    {
        PlainObject kept = Read();
        if (!kept.Fields.Has(key))
        {
            return;
        }

        kept.Drop(key);
        Write(kept);
    }
}
