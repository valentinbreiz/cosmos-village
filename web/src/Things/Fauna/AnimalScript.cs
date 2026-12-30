using System;
using Transpose;

namespace Village;

/// <summary>
/// What a kind of animal has besides its pictures: fauna-&lt;kind&gt;.js, of which
/// each is a class here. They are listed in Animals.OwnScript.
/// </summary>
public abstract class AnimalScript
{
    /// <summary>Whether it draws itself what is seen when somebody did something with it: for `Lasts` ms. Otherwise, hearts.</summary>
    public readonly bool Tends;
    public readonly double Lasts;

    protected AnimalScript(bool tends = false, double lasts = 0)
    {
        Tends = tends;
        Lasts = lasts;
    }

    /// <summary>Changes where and how it is drawn. With an empty pose it is not seen.</summary>
    public virtual void Place(AnimalSeen state, Animal one, double now)
    {
    }

    /// <summary>Draws before its picture.</summary>
    public virtual void Under(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
    }

    /// <summary>Draws after it.</summary>
    public virtual void Over(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
    }

    /// <summary>The same as Over, `since` ms after somebody did something with it.</summary>
    public virtual void Tend(AnimalPen pen, AnimalSeen state, Animal one, Tended deed, double since)
    {
    }

    /// <summary>Whether it is on its way somewhere.</summary>
    protected static bool Goes(string doing) => Animals.IsGoing(doing);
}

/// <summary>Fills pixels of the artwork, (0, 0) being the middle of the foot of an animal, y downward.</summary>
public sealed class AnimalPen
{
    private readonly Canvas _ctx;
    private readonly double _left, _foot, _pixel, _shown;

    /// <summary>`pixel`: how large one of the artwork is on the canvas. `shown`: how much of the animal is.</summary>
    public AnimalPen(Canvas ctx, double left, double foot, double pixel, double shown)
    {
        _ctx = ctx;
        _left = left;
        _foot = foot;
        _pixel = pixel;
        _shown = shown;
    }

    public void Dot(double x, double y, double w, double h, string colour, double alpha = 1)
    {
        if (alpha <= 0)
        {
            return;
        }

        Canvas ctx = _ctx;
        double left = _left, foot = _foot, pixel = _pixel;
        double x0 = Js.Round(left + (x * pixel)), y0 = Js.Round(foot + (y * pixel));
        ctx.GlobalAlpha = Math.Min(1, alpha) * _shown;
        ctx.FillStyle = colour;
        ctx.FillRect(x0, y0, Math.Max(1, Js.Round(left + ((x + w) * pixel)) - x0), Math.Max(1, Js.Round(foot + ((y + h) * pixel)) - y0));
        ctx.GlobalAlpha = _shown;
    }
}

/// <summary>What the animals need of JavaScript that Js has not.</summary>
internal static class Raw
{
    [Template("Math.hypot({x}, {y}, {z})")] internal static extern double Hypot(double x, double y, double z);
    [Template("Math.sign({x})")] internal static extern double Sign(double x);
    [Template("(({x}) ** 2)")] internal static extern double Squared(double x);
    /// <summary>The letter at that place, as a text.</summary>
    [Template("{text}[{index}]")] internal static extern string LetterAt(string text, int index);
    [Template("{text}.includes({part})")] internal static extern bool Holds(string text, string part);
    /// <summary>The first `what` alone becomes `by`.</summary>
    [Template("{text}.replace({what}, {by})")] internal static extern string Put(string text, string what, string by);
    /// <summary>The order of JavaScript, letter by letter.</summary>
    [Template("({a} < {b})")] internal static extern bool Before(string a, string b);
    /// <summary>Whether a field is there at all: null is not undefined here.</summary>
    [Template("({x} !== undefined)")] internal static extern bool IsSaid(object? x);
    /// <summary>A plain object with the fields of both, those of `b` over those of `a`.</summary>
    [Template("({ ...{a}, ...{b} })")] internal static extern object Both(object? a, object? b);
    [Template("({})")] internal static extern object Nothing();
    /// <summary>What is known to be there. Not `item!`: Transpose writes that ! in the JavaScript, which is an error there.</summary>
    [Template("{item}")] internal static extern T Sure<T>(T? item) where T : class;
    [Template("{item}")] internal static extern T Sure<T>(T? item) where T : struct;
}
