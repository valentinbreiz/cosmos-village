using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>How one is, on the page: the hearts and drumsticks beside the ways into build mode and the bag, and the panel a click on them opens.</summary>
public sealed class BodyPanel : IBodyView
{
    /// <summary>The pictures of the panel, in pixels: two for one of the artwork.</summary>
    private const double Size = 32;

    private readonly Dom.HTMLElement _open = Elements.ById<Dom.HTMLElement>("village-you-open"), _panel = Elements.ById<Dom.HTMLElement>("village-you"),
        _close = Elements.ById<Dom.HTMLElement>("village-you-close"), _name = Elements.ById<Dom.HTMLElement>("village-you-name"),
        _rows = Elements.ById<Dom.HTMLElement>("village-you-rows"), _note = Elements.ById<Dom.HTMLElement>("village-you-note"),
        _skills = Elements.ById<Dom.HTMLElement>("village-you-skills");
    private BodyKeeper _body = null;

    public void Serve(BodyKeeper body)
    {
        _body = body;
        Events.Listen(_open, "click", _ => body.Turn());
        Events.Listen(_close, "click", _ => body.Close());
        Events.ListenAll("keydown", e =>
        {
            Dom.KeyboardEvent key = Js.As<Dom.KeyboardEvent>(e);
            if (body.IsOpen && !Events.IsTyping(key) && key.key == "Escape")
            {
                body.Close();
            }
        });
    }

    private static Rows<Dom.HTMLElement> RowsOf(BodyKeeper.Being now) => BodyArt.RowsOf(now.Food, now.Hearts).Map(row =>
    {
        Dom.HTMLElement made = Js.As<Dom.HTMLElement>(row);
        made.className = "village-row";
        return made;
    });

    public void Draw()
    {
        BodyKeeper.Being? now = _body.Shown;
        _open.hidden = now == null;
        Elements.Mark(_open, "aria-expanded", _body.IsOpen);
        _panel.hidden = !_body.IsOpen;
        if (now == null)
        {
            return;
        }

        BodyBook rules = Body.Rules;
        string words = "Hearts: " + Js.Text(now.Hearts / 2) + " of " + Js.Text(rules.Hearts / 2) + ". Food: " + Js.Text(now.Food) + " of " + Js.Text(rules.Full);
        Elements.Fill(_open, RowsOf(now));
        _open.title = words;
        _open.setAttribute("aria-label", words);
        if (_body.IsOpen)
        {
            DrawPanel(now);
        }
    }

    private void DrawPanel(BodyKeeper.Being now)
    {
        BodySkills all = now.Skills;
        _name.textContent = "You, level " + Js.Text(all.Level);
        Elements.Fill(_rows, RowsOf(now));
        _note.textContent = Body.WordsOf(now.Food, now.Hearts);
        Elements.Toggle(_note, "data-wrong", now.Food == 0);
        Elements.Fill(_skills, all.Skills.Map(LineOf));
    }

    /// <summary>A line of the panel: its picture, its name, its level, how far to the next, and what it is good for.</summary>
    private static Dom.HTMLElement LineOf(BodySkill skill)
    {
        Dom.HTMLElement line = Elements.Make<Dom.HTMLElement>("li"), called = Elements.Make<Dom.HTMLElement>("strong"), at = Elements.Make<Dom.HTMLElement>("span");
        Dom.HTMLElement bar = Elements.Make<Dom.HTMLElement>("i"), done = Elements.Make<Dom.HTMLElement>("b"), good = Elements.Make<Dom.HTMLElement>("p");
        called.textContent = skill.Name;
        at.textContent = Js.Text(skill.Level);
        at.setAttribute("aria-label", "level " + Js.Text(skill.Level));
        done.style.width = Js.Text(Js.Round(100 * skill.Part)) + "%";
        Elements.Append(bar, done);
        good.textContent = skill.Says;
        Elements.AppendAll(line, Rows.Of<object>(Items.PictureOf(skill.Thing, Size), called, at, bar, good));
        return line;
    }
}
