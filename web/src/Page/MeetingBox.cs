using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What Meeting says of an animal, on the page: a small box where one clicked, as for a piece of furniture.</summary>
public sealed class MeetingBox : IMeetingView
{
    /// <summary>Between the box and the animal, and how high that one is, in tiles.</summary>
    private const double Gap = 10, High = 0.6;

    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Dom.HTMLElement _box = Elements.ById<Dom.HTMLElement>("village-animal"), _name = Elements.ById<Dom.HTMLElement>("village-animal-name"),
        _note = Elements.ById<Dom.HTMLElement>("village-animal-note"), _does = Elements.ById<Dom.HTMLElement>("village-animal-do");
    private Meeting _meeting = null;

    /// <summary>`canvas`: that of the village, which gets the keys back.</summary>
    public MeetingBox(Dom.HTMLCanvasElement canvas) { _canvas = canvas; }

    public void Serve(Meeting meeting)
    {
        _meeting = meeting;
        Events.ListenAll("keydown", e =>
        {
            if (Js.As<Dom.KeyboardEvent>(e).key == "Escape")
            {
                meeting.Close();
            }
        });
        Events.ListenAll("resize", _ => meeting.Close());
    }

    public void Open(AnimalOffer offer, double left, double top, double size)
    {
        _name.textContent = offer.Kind.Name;
        _note.textContent = offer.Note;
        _note.hidden = offer.Note == "";
        Elements.Fill(_does, offer.Deeds.MapN((deed, n) => ButtonOf(deed, offer.LabelOf(deed), n == 0)));
        _does.hidden = offer.Deeds.Count == 0;
        _box.hidden = false;
        FloatingBox.Place(_box, _canvas, left, top - (size * High) - Gap, top + (size * High) + Gap);
    }

    private Dom.HTMLElement ButtonOf(string deed, string label, bool isFirst)
    {
        Dom.HTMLButtonElement button = Elements.Make<Dom.HTMLButtonElement>("button");
        button.type = "button";
        button.textContent = label;
        Elements.SetData(button, "deed", deed);
        if (isFirst)
        {
            button.className = "village-main";
        }

        Events.Listen(button, "click", _ =>
        {
            _meeting.Do(deed);
            Elements.Focus(_canvas);
        });
        return button;
    }

    public void Close() => _box.hidden = true;
}
