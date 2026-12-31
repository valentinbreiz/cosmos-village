using Transpose;

namespace Village;

/// <summary>What a browser keeps for a site: localStorage.</summary>
[External, Name("Storage")]
public sealed class SiteStorage
{
    private extern SiteStorage();
    [Name("getItem")] public extern string? Get(string key);
    [Name("setItem")] public extern void Set(string key, string value);
    [Name("removeItem")] public extern void Drop(string key);
}
