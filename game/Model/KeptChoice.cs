using System;

namespace Village;

/// <summary>
/// What a member chose on this machine, kept from one evening to the next. One
/// that keeps nothing is no error: the choice then lasts as long as the game.
/// </summary>
internal static class KeptChoice
{
    private const string Off = "off";

    /// <summary>What was kept under that name, or null.</summary>
    public static string? Read(string key)
    {
        try
        {
            return NetPage.Storage().Get(key);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static void Write(string key, string value)
    {
        try
        {
            NetPage.Storage().Set(key, value);
        }
        catch (Exception)
        {
            // It lasts as long as the game
        }
    }

    /// <summary>Something that is on until one turns it off.</summary>
    public static bool IsOn(string key) => Read(key) != Off;

    public static void Turn(string key, bool on)
    {
        if (!on)
        {
            Write(key, Off);
            return;
        }

        try
        {
            NetPage.Storage().Drop(key);
        }
        catch (Exception)
        {
            // It lasts as long as the game
        }
    }
}
