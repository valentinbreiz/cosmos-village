using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Beside the map, on the page: the button that opens the bag, the one of what is in the hand, what one feels. And their keys.</summary>
public sealed class HandBar : IHandView
{
    private const string PickKey = "e", OpenKey = "i", HandKey = "f";

    private readonly Dom.HTMLElement _open = Elements.ById<Dom.HTMLElement>("village-bag-open"), _deed = Elements.ById<Dom.HTMLElement>("village-deed"),
        _feeling = Elements.ById<Dom.HTMLElement>("village-feels");
    private BagKeeper _bag = null;

    /// <summary>`finger`: whether the page is steered with one, and no key is named.</summary>
    public HandBar(bool finger)
    {
        TakeKey = finger ? "" : "E";
        UseKey = finger ? "" : "F";
    }

    public string TakeKey { get; }
    public string UseKey { get; }

    public void Serve(BagKeeper bag)
    {
        _bag = bag;
        Events.Listen(_deed, "click", _ => bag.UseHand());
        Events.Listen(_open, "click", _ => bag.Turn());
        Events.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)));
    }

    private void Pressed(Dom.KeyboardEvent e)
    {
        if (Events.IsTyping(e) || e.repeat || e.ctrlKey || e.metaKey || e.altKey || !_bag.IsListening)
        {
            return;
        }

        switch (Js.Lower(e.key))
        {
            case OpenKey:
                _bag.Turn();
                break;
            case "escape":
                _bag.Close();
                break;
            case HandKey:
                _bag.UseHand();
                break;
            case PickKey:
                _bag.TakeNear();
                break;
        }
    }

    public void Draw()
    {
        _open.hidden = !_bag.IsOffered;
        Elements.Mark(_open, "aria-expanded", _bag.IsOpen);
        _deed.hidden = _bag.DeedLabel == null;
        if (_bag.DeedLabel != null)
        {
            _deed.textContent = _bag.DeedLabel;
        }

        _feeling.hidden = _bag.Feelings == "";
        _feeling.textContent = _bag.Feelings;
    }
}
