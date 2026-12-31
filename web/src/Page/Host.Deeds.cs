using System;

namespace Village;

// What members do, as the live server tells it, where the page has more to do for it than Neighbours
public sealed partial class Host
{
    /// <summary>How near they looked before they took the binoculars: the engine's own to begin with.</summary>
    private double _nearer = 0.65;

    /// <summary>Somebody got better at something: it is said over their head.</summary>
    private void ShowLevel(ToldLevel gain)
    {
        string? name = Body.SkillName(gain.Skill);
        if (Js.Truthy(name) && _near.PlaceOf(gain.Id) != null)
        {
            Acts.Rise(gain.Id, name + " level " + Js.Text(gain.Level));
        }
    }

    /// <summary>What a piece answers.</summary>
    private void ShowSaid(string map, string id, string text, string? who)
    {
        // The old tree is heard as whoever writes in the room is
        if (_near.ShowSaid(map, id, text) && Js.Truthy(who) && _view.Speech.Offered && !_film.Hush)
        {
            _speech?.Say(Js.As<string>(who), text);
        }
    }

    /// <summary>What the live server says the player carries, and has on.</summary>
    private void TellBag(object? mine)
    {
        _near.Dress(mine);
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
}
