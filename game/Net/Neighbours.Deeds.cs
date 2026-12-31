using System;

namespace Village;

// What members do: where they are, what is seen of it
public sealed partial class Neighbours
{
    /// <summary>Counted, to tell their bubbles apart.</summary>
    private double _uses;

    private string NextUse()
    {
        _uses++;
        return Js.Text(_uses);
    }

    /// <summary>Where a member of the map is, and the way they look: the player too. Null for one who is not there.</summary>
    public LivePlace? PlaceOf(string? userId)
    {
        LivePlace here = Where();
        if (userId == Me())
        {
            return here;
        }

        LivePerson? there = Live?.People.Find(person => person.UserId == userId);
        return there == null ? null : LivePlace.Of(here.Map, there.X, there.Y, there.Facing);
    }

    /// <summary>Above their head, as the emotes of the room are written. Nothing for a piece whose own words are enough.</summary>
    public void ShowUse(string? userId, PieceAct? act)
    {
        if (act != null && Js.Truthy(act.Said))
        {
            Engine?.PushBubble(Js.As<string>(userId), "* " + Js.TextOf(act.Said), "use-" + NextUse());
        }
    }

    /// <summary>Somebody does something with a thing: it is seen (Acts).</summary>
    private void ShowDeed(ToldDeed deed)
    {
        LivePlace? at = PlaceOf(deed.Id);
        if (at == null || at.Map == null)
        {
            return;
        }

        string map = at.Map;
        Acts.Act(new ActSaid
        {
            Id = deed.Id,
            Do = deed.Do,
            Key = deed.Key,
            Map = map,
            X = at.X,
            Y = at.Y,
            F = at.F,
            To = deed.To ?? new Rows<Rows<double>>(),
            Got = deed.Got,
            Piece = Js.Truthy(deed.Piece) ? Furniture.PieceOf(map, Js.As<string>(deed.Piece)) : null,
        });
    }

    /// <summary>Somebody did something with an animal: it is seen, and read when it answers.</summary>
    private void ShowTended(Tended deed)
    {
        Animal? one = Animals.AnimalOf(deed.Animal);
        AnimalSeen? seen = one == null ? null : Animals.Look(one);
        LivePlace? who = PlaceOf(deed.Id);
        Animals.TendedAnimal(deed);
        if (one == null || seen == null || one.Map != Where().Map)
        {
            return;
        }

        if (Js.Truthy(deed.Key) && who != null)
        {
            Items.Fly(new FlightSaid
            {
                Map = one.Map,
                Id = null,
                Key = deed.Key,
                From = Rows.Of(who.X, who.Y),
                To = Rows.Of(Js.Round(seen.X * 4) / 4, Js.Round(seen.Y * 4) / 4),
                Ms = 260,
            });
        }

        if (!Js.Truthy(deed.Says))
        {
            return;
        }

        string speaker = Voices.SpeakerOf(one.Id);
        Voices.Speak(speaker, one.Map, () => MouthOf(one));
        Engine?.PushBubble(speaker, Js.As<string>(deed.Says), "tended-" + NextUse());
    }

    /// <summary>Over all of its picture: some are taller than others.</summary>
    private static Spot? MouthOf(Animal one)
    {
        AnimalSeen? there = Animals.Look(one);
        return there == null ? null : Spot.Of(there.X, Math.Min(there.Y - there.High, Animals.TopOf(there) - 0.1));
    }

    /// <summary>Something was picked up or laid down, by somebody or by itself.</summary>
    private void TellLying(object change)
    {
        ToldBy done = Js.As<ToldBy>(change);
        LivePlace? who = Js.Truthy(done.By) && done.Map == Where().Map ? PlaceOf(done.By) : null;
        Items.Lie(Js.As<LandChange>(change), who == null ? null : Rows.Of(who.X, who.Y));
    }

    private void ShowThrown(object flight)
    {
        FlightSaid said = Js.As<FlightSaid>(flight);
        Items.Fly(said);
        string? by = Js.As<ToldBy>(flight).By;
        if (by != null && by != "" && said.To != null)
        {
            ShowDeed(new ToldDeed { Id = by, Do = "throw", Key = said.Key, To = Rows.Of(said.To) });
        }
    }

    /// <summary>Somebody reads that aloud.</summary>
    private void ShowRead(string userId, string text)
    {
        ShowDeed(new ToldDeed { Id = userId, Do = "read", Key = "book" });
        Voices.Recite(userId, text);
        Engine?.PushBubble(userId, text, "reads-" + NextUse());
    }

    private void ShowUsed(string userId, string id)
    {
        PieceAct? act = KindOf(Furniture.PieceOf(Js.As<string>(Where().Map), id))?.Act;
        if (act != null && Live != null && Live.Has(userId))
        {
            ShowUse(userId, act);
        }
    }

    /// <summary>What a piece answers. Whether that is seen: not from another map.</summary>
    public bool ShowSaid(string map, string id, string text)
    {
        Furnishing? kind = KindOf(Furniture.PieceOf(map, id));
        if (kind == null || map != Where().Map)
        {
            return false;
        }

        string speaker = Voices.SpeakerOf(id);
        Voices.Speak(speaker, map, () =>
        {
            Piece? piece = Furniture.PieceOf(map, id);
            return piece == null ? null : Voices.MouthOf(piece, kind.Height);
        });
        Engine?.PushBubble(speaker, text, "says-" + NextUse());
        return true;
    }

    /// <summary>What the player has on: `mine`, as the live server says what they carry.</summary>
    public void Dress(object? mine)
    {
        Items.Dress(Me(), mine == null ? null : Js.As<ToldThings>(mine).On);
    }

    // --- the others ---

    /// <summary>Who else is on the map, each where they are, on their seat and with what they have on.</summary>
    public void Meet(Rows<LivePerson> list)
    {
        // Whoever walked onto the map is no longer a ghost on it
        for (int i = 0; i < list.Count; i++)
        {
            Ghosts.Leave(list[i].UserId);
        }

        Engine?.SetPresences(Js.As<Rows<Presence>>(list));
        Rows<string> here = Present(list);
        SeatOthers(list, here);
        DressOthers(list, here);
    }

    /// <summary>The player, then those of the map.</summary>
    private Rows<string> Present(Rows<LivePerson> list)
    {
        Rows<string> here = Rows.Of(Js.As<string>(Me()));
        for (int i = 0; i < list.Count; i++)
        {
            here.Add(list[i].UserId);
        }

        return here;
    }

    private void SeatOthers(Rows<LivePerson> list, Rows<string> here)
    {
        Seats.Only(here);
        string map = Js.As<string>(Where().Map);
        for (int i = 0; i < list.Count; i++)
        {
            Rows<object>? seat = list[i].Seat;
            Piece? piece = seat == null ? null : Furniture.PieceOf(map, Js.As<string>(seat[0]));
            Seats.Seat(list[i].UserId, seat == null ? null : Seats.PlaceOn(map, piece, KindOf(piece), Js.As<double>(seat[1])));
        }
    }

    private static void DressOthers(Rows<LivePerson> list, Rows<string> here)
    {
        Items.OnlyDressed(here);
        Acts.OnlyActing(here);
        Ghosts.OnlyHaunted(here);
        for (int i = 0; i < list.Count; i++)
        {
            LivePerson person = list[i];
            string id = person.UserId;
            Ghosts.Become(id, person.Ghost, person.Ghost ? 0 : Acts.UntilEaten(id));
            Items.Dress(id, person.Worn);
            Items.Shrink(id, Math.Max(0, person.Small - Js.Now()) / 1000);
        }
    }
}
