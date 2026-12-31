using System;

namespace Village;

/// <summary>A line one has the player write.</summary>
public sealed class Writing
{
    /// <summary>What it is for, what is written of it already, and what the key says that ends it.</summary>
    public string Title = "", Words = "", Done = "OK";
    /// <summary>The most letters it may have.</summary>
    public int Most = 100;
    /// <summary>What is written when the player leaves it, and whether they are done with it.</summary>
    public Action<string, bool> Then = (_, _) => { };
}

/// <summary>What the player writes with in a version that is met with a stick: there is no keyboard to put in a FieldPart.</summary>
public interface IWriting
{
    void Ask(Writing line);
}
