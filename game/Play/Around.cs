using System;

namespace Village;

/// <summary>What one button does with what is beside the player.</summary>
public sealed class AroundDeed
{
    public readonly string Label;
    public readonly Action Run;
    public AroundDeed(string label, Action run) { Label = label; Run = run; }
}

/// <summary>What Around is made with.</summary>
public sealed class AroundOptions
{
    /// <summary>The name of the button.</summary>
    public string Button = "";
    /// <summary>Where the player stands.</summary>
    public Func<LivePlace> Where = null;
    /// <summary>The way they go now, by its name, or null while they stand.</summary>
    public Func<string?> Way = null;
    /// <summary>Whether they walk: they do not build, and carry no piece.</summary>
    public Func<bool> Free = null;
    /// <summary>The furniture of the map they are on.</summary>
    public Func<Rows<Piece>> Pieces = null;
    /// <summary>What they do with that piece, or null.</summary>
    public Func<Piece, AroundDeed?> Piece = null;
    /// <summary>Whether there is something to do with that animal, more than to look at it. And what the button does with it.</summary>
    public Func<AnimalSight, bool> Tends = null;
    public Func<AnimalSight, AroundDeed?> Animal = null;
    /// <summary>And with the parcel of that id, whose sign they stand at.</summary>
    public Func<string, AroundDeed?> Parcel = null;
}

/// <summary>
/// What is beside the player, where there is no pointer to choose it with: one
/// button does something with the piece, the animal or the sign of a parcel that
/// is the nearest. What they face comes first: what they went to last, or up
/// against.
///
/// An animal is offered from further away when there is something to do with it: a
/// shy one is gone before one is beside it. One that is only to be looked at
/// comes after all the rest: a pigeon that goes by does not take the place of a bench.
/// </summary>
public sealed class Around
{
    /// <summary>How far it may be from the middle of the player, and an animal, in tiles; how much nearer what they face counts.</summary>
    private const double Near = 1.5, Sight = 4, Faced = 0.5;
    /// <summary>How long it is not looked for again (ms): animals come and go by themselves.</summary>
    private const double FreshMs = 200;

    private readonly AroundOptions _options;
    private AroundDeed? _deed;
    private double _looked = double.NegativeInfinity;
    /// <summary>The way they went last: what they face.</summary>
    private string? _way;

    private sealed class Target
    {
        public readonly double Far;
        public readonly Func<AroundDeed?> Deed;
        public Target(double far, Func<AroundDeed?> deed) { Far = far; Deed = deed; }
    }

    public Around(AroundOptions options) { _options = options; }

    /// <summary>What the button does now, with its name, or null.</summary>
    public string? Label
    {
        get
        {
            _way = _options.Way() ?? _way;
            if (!_options.Free())
            {
                return null;
            }

            double now = Js.Now();
            if (now - _looked >= FreshMs)
            {
                _looked = now;
                _deed = Look();
            }

            return _deed == null ? null : _deed.Label + " (" + _options.Button + ")";
        }
    }

    /// <summary>The button is pressed. Whether there was something to do.</summary>
    public bool Do()
    {
        AroundDeed? deed = Look();
        // It is not the same any more
        _looked = double.NegativeInfinity;
        if (deed == null)
        {
            return false;
        }

        deed.Run();
        return true;
    }

    private AroundDeed? Look()
    {
        if (!_options.Free())
        {
            return null;
        }

        LivePlace here = _options.Where();
        string map = Js.Sure(here.Map);
        Rows<Target> targets = new Rows<Target>();
        Rows<Piece> pieces = _options.Pieces();
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece piece = pieces[i];
            Spot way = WayTo(here, piece);
            if (Js.Hypot(way.X, way.Y) <= Near)
            {
                targets.Add(new Target(Counted(way), () => _options.Piece(piece)));
            }
        }

        Rows<AnimalSight> animals = Animals.AnimalsOf(map);
        for (int i = 0; i < animals.Count; i++)
        {
            AnimalSight sight = animals[i];
            Spot way = WayTo(here, Box.Of(sight.Seen.X + 0.5, sight.Seen.Y + 0.5, 0, 0));
            double far = Js.Hypot(way.X, way.Y);
            bool tends = far <= Sight && _options.Tends(sight);
            if (tends || far <= Near)
            {
                targets.Add(new Target(Counted(way) + (tends ? 0 : Sight), () => _options.Animal(sight)));
            }
        }

        Rows<string> signed = Parcels.Signed();
        for (int i = 0; i < signed.Count; i++)
        {
            string id = signed[i];
            Spot way = WayTo(here, Js.Sure(Parcels.SignOf(id)));
            if (Js.Hypot(way.X, way.Y) <= Near)
            {
                targets.Add(new Target(Counted(way), () => _options.Parcel(id)));
            }
        }

        targets.Sort((a, b) => a.Far - b.Far);
        for (int i = 0; i < targets.Count; i++)
        {
            AroundDeed? deed = targets[i].Deed();
            if (deed != null)
            {
                return deed;
            }
        }

        return null;
    }

    /// <summary>From the middle of the player to the nearest of that, in tiles.</summary>
    private static Spot WayTo(LivePlace here, Box box)
    {
        double x = here.X + 0.5, y = here.Y + 0.5;
        return Spot.Of(Math.Max(box.X, Math.Min(x, box.X + box.Width)) - x, Math.Max(box.Y, Math.Min(y, box.Y + box.Height)) - y);
    }

    /// <summary>How far that counts for: less ahead of the player, more behind them.</summary>
    private double Counted(Spot way)
    {
        double far = Js.Hypot(way.X, way.Y);
        double ahead = _way == "down" ? way.Y : _way == "left" ? -way.X : _way == "right" ? way.X : _way == "up" ? -way.Y : 0;
        return far == 0 ? -Faced : far - (Faced * ahead / far);
    }
}
