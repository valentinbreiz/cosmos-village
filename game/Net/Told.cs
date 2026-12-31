using Transpose;

namespace Village;

// What the live server says of what members do, each a plain object of which nothing is sure

/// <summary>What a guest is told of the village as members changed it (live?furniture): a plain object, of which nothing is sure.</summary>
[ObjectLiteral]
internal sealed class ToldChanges
{
    [Name("maps")] public object? Maps;
    /// <summary>The parcels somebody has.</summary>
    [Name("taken")] public Rows<string>? Taken;
    [Name("houses")] public object? Houses;
    [Name("paint")] public object? Paint;
    [Name("lying")] public object? Lying;
    [Name("soil")] public object? Soil;
    [Name("animals")] public object? Animals;
}

/// <summary>Somebody does something with a thing, as the live server says it.</summary>
[ObjectLiteral]
internal sealed partial class ToldDeed
{
    [Name("id")] public string Id = "";
    [Name("do")] public string Do = "";
    [Name("key")] public string? Key;
    [Name("piece")] public string? Piece;
    [Name("to")] public Rows<Rows<double>>? To;
    [Name("got")] public object? Got;
}

/// <summary>Who did what was said of a thing: { map, by } of a change of what lies about, or of a flight.</summary>
[ObjectLiteral]
internal sealed class ToldBy
{
    [Name("map")] public string? Map;
    [Name("by")] public string? By;
}

/// <summary>Somebody got better at something.</summary>
[ObjectLiteral]
internal sealed class ToldLevel
{
    [Name("id")] public string Id = "";
    [Name("skill")] public string Skill = "";
    [Name("level")] public double Level;
}

/// <summary>`items` of the welcome.</summary>
[ObjectLiteral]
internal sealed class ToldThings
{
    [Name("lying")] public object? Lying;
    [Name("soil")] public object? Soil;
    [Name("buried")] public Rows<Rows<object>>? Buried;
    [Name("on")] public object? On;
}
