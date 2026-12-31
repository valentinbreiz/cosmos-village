using System;
using Transpose;

namespace Village;

/// <summary>For a test to read: a plain object. The last four are missing while nothing is known.</summary>
[ObjectLiteral]
public sealed class BodyState
{
    [Name("offered")] public bool Offered;
    [Name("open")] public bool Open;
    [Name("food")] public double? Food;
    [Name("hearts")] public double? Hearts;
    /// <summary>A plain { skill: how often }.</summary>
    [Name("done")] public object? Done;
    [Name("level")] public double? Level;
}

/// <summary>What is told of how the player is, each optional.</summary>
public sealed class BodyEvents
{
    /// <summary>The panel opens; what is shown changed.</summary>
    public Action? Open, Change;
    /// <summary>Their stomach is empty, or no longer; they have no heart left, or one again.</summary>
    public Action<bool>? Empty, Ghost;
}

/// <summary>How the player is, as the server says it. Nothing in it is sure.</summary>
[ObjectLiteral]
internal sealed class BodySaid
{
    [Name("food")] public object? Food;
    [Name("hearts")] public object? Hearts;
    [Name("done")] public object? Done;
}

/// <summary>What shows how one is: the hearts and the food, and the panel with the skills.</summary>
public interface IBodyView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(BodyKeeper body);
    void Draw();
}

/// <summary>
/// How the player is (makeBody of body.js): their hearts, their food, and the
/// panel with their skills, the level of each and what it is good for.
///
/// The live server counts all of it (live.py, Body) and says it to its member
/// alone. A guest, whom it does not know, is never hungry and sees none of it.
/// </summary>
public sealed class BodyKeeper
{
    private readonly BodyEvents _events;
    private readonly IBodyView _view;
    /// <summary>As the server says it, or null where nobody is hungry.</summary>
    private Being? _now;
    private bool _offered;

    /// <summary>How they are now.</summary>
    public sealed class Being
    {
        public readonly double Food, Hearts;
        /// <summary>A plain { skill: how often }.</summary>
        public readonly object Done;
        public Being(double food, double hearts, object done) { Food = food; Hearts = hearts; Done = done; }
        public BodySkills Skills => Body.SkillsOf(Done);
    }

    public BodyKeeper(BodyEvents on, IBodyView view)
    {
        _events = on;
        _view = view;
        view.Serve(this);
        Draw();
    }

    public bool IsOpen { get; private set; }

    /// <summary>How they are, or null where nothing is shown of it.</summary>
    public Being? Shown => _offered ? _now : null;

    public void Draw()
    {
        if (Shown == null)
        {
            IsOpen = false;
        }

        _view.Draw();
        _events.Change?.Invoke();
    }

    public void Open()
    {
        if (Shown == null || IsOpen)
        {
            return;
        }

        IsOpen = true;
        _events.Open?.Invoke();
        Draw();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        Draw();
    }

    public void Turn()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>Whether there is a server that counts for the player.</summary>
    public void Offer(bool may)
    {
        _offered = may;
        Draw();
    }

    /// <summary>`said`: how they are, a plain { food, hearts, done }, or null where nobody is hungry.</summary>
    public void Tell(object? said)
    {
        bool wasEmpty = _now != null && _now.Food == 0, wasGhost = _now != null && _now.Hearts == 0;
        BodySaid? now = Js.As<BodySaid?>(said);
        _now = now != null && Js.IsInteger(now.Food) && Js.IsInteger(now.Hearts)
            ? new Being(Js.As<double>(now.Food), Js.As<double>(now.Hearts), now.Done ?? Js.Nothing())
            : null;
        bool isEmpty = _now != null && _now.Food == 0, isGhost = _now != null && _now.Hearts == 0;
        if (isEmpty != wasEmpty)
        {
            _events.Empty?.Invoke(isEmpty);
        }

        if (isGhost != wasGhost)
        {
            _events.Ghost?.Invoke(isGhost);
        }

        Draw();
    }

    public BodyState State
    {
        get
        {
            BodyState state = new BodyState { Offered = _offered, Open = IsOpen };
            if (_now != null)
            {
                state.Food = _now.Food;
                state.Hearts = _now.Hearts;
                state.Done = Js.Copy(_now.Done);
                state.Level = _now.Skills.Level;
            }

            return state;
        }
    }
}
