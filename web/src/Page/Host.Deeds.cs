using System;

namespace Village;

// What members do, as the live server tells it: where they are, what is seen of it
public sealed partial class Host
{
    /// <summary>Counted, to tell their bubbles apart.</summary>
    private double _uses;
    /// <summary>How near they looked before they took the binoculars: the engine's own to begin with.</summary>
    private double _nearer = 0.65;

    private string NextUse()
    {
        _uses++;
        return Js.Text(_uses);
    }

    /// <summary>Where a member of the map is, and the way they look: the player too. Null for one who is not there.</summary>
    private LivePlace? PlaceOf(string? userId)
    {
        if (userId == Me())
        {
            return LivePlace.Of(_view.MapId, _view.X, _view.Y, _view.Facing);
        }

        LivePerson? there = _live?.People.Find(person => person.UserId == userId);
        return there == null ? null : LivePlace.Of(_view.MapId, there.X, there.Y, there.Facing);
    }

    private Furnishing? KindOf(Piece? piece) => piece == null ? null : _scene.BuildCatalog?.Find(item => item.Key == piece.DefinitionKey);

    /// <summary>Above their head, as the emotes of the room are written. Nothing for a piece whose own words are enough.</summary>
    private void ShowUse(string? userId, PieceAct? act)
    {
        if (act != null && Js.Truthy(act.Said))
        {
            _engine?.PushBubble(Js.As<string>(userId), "* " + Js.TextOf(act.Said), "use-" + NextUse());
        }
    }

    /// <summary>Somebody does something with a thing: it is seen (Acts).</summary>
    private void ShowDeed(HostDeed deed)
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
            Piece = Js.Truthy(deed.Piece) ? _furniture.PieceOf(map, Js.As<string>(deed.Piece)) : null,
        });
    }

    /// <summary>Somebody got better at something: it is said over their head.</summary>
    private void ShowLevel(HostLevel gain)
    {
        string? name = Body.SkillName(gain.Skill);
        if (Js.Truthy(name) && PlaceOf(gain.Id) != null)
        {
            Acts.Rise(gain.Id, name + " level " + Js.Text(gain.Level));
        }
    }

    /// <summary>Somebody did something with an animal: it is seen, and read when it answers.</summary>
    private void ShowTended(Tended deed)
    {
        Animal? one = Animals.AnimalOf(deed.Animal);
        AnimalSeen? seen = one == null ? null : Animals.Look(one);
        LivePlace? who = PlaceOf(deed.Id);
        Animals.TendedAnimal(deed);
        if (one == null || seen == null || one.Map != _view.MapId)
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
        _engine?.PushBubble(speaker, Js.As<string>(deed.Says), "tended-" + NextUse());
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
        HostDone done = Js.As<HostDone>(change);
        LivePlace? who = Js.Truthy(done.By) && done.Map == _view.MapId ? PlaceOf(done.By) : null;
        Items.Lie(Js.As<LandChange>(change), who == null ? null : Rows.Of(who.X, who.Y));
    }

    private void ShowThrown(object flight)
    {
        FlightSaid said = Js.As<FlightSaid>(flight);
        Items.Fly(said);
        string? by = Js.As<HostDone>(flight).By;
        if (by != null && by != "")
        {
            ShowDeed(HostDeed.Throw(by, said.Key, said.To));
        }
    }

    /// <summary>Somebody reads that aloud.</summary>
    private void ShowRead(string userId, string text)
    {
        ShowDeed(HostDeed.Read(userId));
        Voices.Recite(userId, text);
        _engine?.PushBubble(userId, text, "reads-" + NextUse());
    }

    private void ShowUsed(string userId, string id)
    {
        PieceAct? act = KindOf(_furniture.PieceOf(_view.MapId, id))?.Act;
        if (act != null && _live != null && _live.Has(userId))
        {
            ShowUse(userId, act);
        }
    }

    /// <summary>What a piece answers.</summary>
    private void ShowSaid(string map, string id, string text, string? who)
    {
        Furnishing? kind = KindOf(_furniture.PieceOf(map, id));
        if (kind == null || map != _view.MapId)
        {
            return;
        }

        string speaker = Voices.SpeakerOf(id);
        Voices.Speak(speaker, map, () =>
        {
            Piece? piece = _furniture.PieceOf(map, id);
            return piece == null ? null : Voices.MouthOf(piece, kind.Height);
        });
        _engine?.PushBubble(speaker, text, "says-" + NextUse());
        // The old tree is heard as whoever writes in the room is
        if (Js.Truthy(who) && _view.Speech.Offered && !_film.Hush)
        {
            _speech?.Say(Js.As<string>(who), text);
        }
    }

    /// <summary>What the live server says the player carries, and has on.</summary>
    private void TellBag(object? mine)
    {
        Items.Dress(Me(), mine == null ? null : Js.As<HostThings>(mine).On);
        _bag?.Tell(mine);
        LookAround();
    }

    /// <summary>With binoculars in the hand one sees farther outdoors, and as before once they are put away.</summary>
    private void LookAround()
    {
        Engine? engine = _engine;
        if (engine == null)
        {
            return;
        }

        Outfit worn = Items.WornBy(Me());
        ThingBook? things = _scene.Items;
        bool far = HostPage.HoldsFar(worn, things) && IsOutdoors();
        double was = Items.LeastZoom(), zoom = engine.TargetZoom();
        Items.LookFar(far);
        double least = Items.LeastZoom();
        if (least < was)
        {
            if (zoom >= was)
            {
                _nearer = zoom;
            }

            engine.ZoomTo(least);
        }
        else if (zoom < least)
        {
            engine.ZoomTo(_nearer);
        }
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

    /// <summary>The others who sit are drawn on their seat.</summary>
    private void SeatOthers(Rows<LivePerson> list)
    {
        Seats.Only(Present(list));
        for (int i = 0; i < list.Count; i++)
        {
            Rows<object>? seat = list[i].Seat;
            Seats.Seat(list[i].UserId, seat == null || _objects == null ? null : _objects.PlaceOf(_view.MapId, Js.As<string>(seat[0]), Js.As<double>(seat[1])));
        }
    }

    /// <summary>And they are drawn with what they have on.</summary>
    private void DressOthers(Rows<LivePerson> list)
    {
        Rows<string> here = Present(list);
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
