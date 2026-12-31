namespace Village;

/// <summary>What is said of each thing that may happen, by the name the server or the game has for it.</summary>
public sealed class Phrases
{
    private readonly Table<string, string> _words = new Table<string, string>();
    private readonly string? _otherwise;

    /// <summary>`pairs`: a name, its words, another name... `otherwise`: the name whose words are said of what has none.</summary>
    public Phrases(Rows<string> pairs, string? otherwise = null)
    {
        for (int i = 0; i < pairs.Count; i += 2)
        {
            _words.Set(pairs[i], pairs[i + 1]);
        }

        _otherwise = otherwise;
    }

    public Rows<string> Names => _words.Keys();

    /// <summary>The words for that alone, or null.</summary>
    public string? Find(string? name) => name == null ? null : _words.Get(name);

    /// <summary>The words for that, or those for anything else, or "".</summary>
    public string Of(string? name) => Find(name) ?? Find(_otherwise) ?? "";
}
