using System;
using System.IO;
using System.Text.Json;

namespace Village;

/// <summary>How wide texts are, against the browser's measureText.</summary>
internal static class TextCheck
{
    public static int Run(SdlArtist artist)
    {
        Canvas pen = new Surface(10, 10).Pen();
        int all = 0, bad = 0;
        double worst = 0;
        string worstOf = "";
        foreach (JsonElement one in JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Window.Root, "ArtistCheck/tapes/widths.json"))).RootElement.EnumerateArray())
        {
            string font = one[0].GetString()!, text = one[1].GetString()!;
            pen.Font = "10px sans-serif";
            pen.Font = font;
            double right = one[2].GetDouble(), ours = pen.MeasureText(text).Width, far = Math.Abs(ours - right);
            all++;
            if (far > 0.02)
            {
                bad++;
                Console.WriteLine("WRONG " + font + " | " + text.ReplaceLineEndings(" ") + ": " + ours + " for " + right);
            }

            if (far > worst)
            {
                (worst, worstOf) = (far, font + " | " + text + ": " + ours + " for " + right);
            }
        }

        Console.WriteLine($"{all} texts measured, {bad} further than 0.02 px from the browser, the worst {worst:F4} ({worstOf})");
        return bad == 0 ? 0 : 1;
    }
}
