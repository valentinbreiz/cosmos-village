using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>A picture or a file of the browser's: a Blob, or a File, which has a name.</summary>
[External, Name("Blob")]
public sealed class PastedFile
{
    private extern PastedFile();
    /// <summary>"image/png" and the like.</summary>
    [Name("type")] public extern string Type { get; }
    [Name("size")] public extern double Size { get; }
    [Name("name")] public extern string Name { get; }
}

/// <summary>What a paste brings: a picture to send, or why there is none.</summary>
public sealed class PastedPicture
{
    /// <summary>"kind": files, and none of a kind that is drawn here. Null with a picture.</summary>
    public readonly string? Why;
    /// <summary>The first picture.</summary>
    public readonly PastedFile? File;
    /// <summary>The name it is sent under.</summary>
    public readonly string? Name;
    /// <summary>Whether other files came with it.</summary>
    public readonly bool Others;

    public PastedPicture(string? why, PastedFile? file = null, string? name = null, bool others = false)
    {
        Why = why;
        File = file;
        Name = name;
        Others = others;
    }
}

/// <summary>
/// A picture pasted on the page (clipboard.js), to send in the room of the map.
///
/// What is pasted rarely comes alone. A browser that copies a picture puts its
/// address beside it, a file manager the file's path or name, a spreadsheet a
/// picture of the cells beside their words. Here it is told which of the two
/// was meant: the picture, unless the words are more than where it is from.
/// Nothing here touches the page.
/// </summary>
public static class Clipboard
{
    /// <summary>The longest name a picture is sent under, in characters.</summary>
    public const int FileNameLength = 120;

    private static readonly es5.RegExp s_address = new es5.RegExp(@"^(?:https?|file|data|blob):\S+$", "i");
    private static readonly es5.RegExp s_path = new es5.RegExp(@"^\/\S.*\.\w+$", "u");

    [Template("[...({data}?.files ?? [])]")] private static extern Rows<PastedFile> FilesOf(Dom.DataTransfer? data);
    [Template("{data}.getData(\"text/plain\")")] private static extern string WordsOf(Dom.DataTransfer? data);

    /// <summary>Whether the words beside `files` only say where they are from: addresses, paths, their own names.</summary>
    private static bool WhereFrom(string words, Rows<PastedFile> files)
    {
        Rows<string> names = new Rows<string>();
        for (int i = 0; i < files.Count; i++)
        {
            names.Add(NetPage.Normal(files[i].Name));
        }

        Rows<string> lines = Js.Split(words, "\n");
        for (int i = 0; i < lines.Count; i++)
        {
            string line = NetPage.Trim(lines[i]);
            if (line != "" && !NetPage.Fits(s_address, line) && !NetPage.Fits(s_path, line) && !names.Has(NetPage.Normal(line)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>What a paste (`clipboardData`) brings to send as a picture. Null for nothing: words, which the line's box takes itself.</summary>
    public static PastedPicture? Pasted(Dom.DataTransfer? data)
    {
        Rows<PastedFile> files = FilesOf(data);
        if (files.Count == 0 || !WhereFrom(WordsOf(data), files))
        {
            return null;
        }

        PastedFile? file = files.Find((one) => Account.PictureTypes.Has(one.Type) && one.Size > 0);
        if (file == null)
        {
            return new PastedPicture("kind");
        }

        // A lone half of a letter would be refused by the homeserver, name and all
        string name = Account.OneLine(NetPage.WellFormed(file.Name), FileNameLength);
        if (name == "")
        {
            name = "image." + NetPage.From(file.Type, "image/".Length);
        }

        return new PastedPicture(null, file, name, files.Count > 1);
    }
}
