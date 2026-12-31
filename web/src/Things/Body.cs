using System;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>For a test to read, and for the page: a plain object. The last four are missing while nothing is known.</summary>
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

/// <summary>`on` of makeBody, each optional.</summary>
public sealed class BodyEvents
{
    /// <summary>The panel opens; what is shown changed.</summary>
    public Action? Open, Change;
    /// <summary>Their stomach is empty, or no longer; they have no heart left, or one again.</summary>
    public Action<bool>? Empty, Ghost;
}

/// <summary>What is shown of a skill. `Part`: how far to the next level, from 0 to 1.</summary>
public sealed class BodySkill
{
    public readonly string Key, Name, Thing, Says;
    public readonly double Level, Part;

    public BodySkill(string key, string name, string thing, double level, double part, string says)
    {
        Key = key; Name = name; Thing = thing; Level = level; Part = part; Says = says;
    }
}

/// <summary>All the skills of a member, and the level of them all together.</summary>
public sealed class BodySkills
{
    public readonly Rows<BodySkill> Skills;
    public readonly double Level;
    public BodySkills(Rows<BodySkill> skills, double level) { Skills = skills; Level = level; }
}

/// <summary>How the player is, as the server says it. Nothing in it is sure.</summary>
[ObjectLiteral]
internal sealed class BodySaid
{
    [Name("food")] public object? Food;
    [Name("hearts")] public object? Hearts;
    [Name("done")] public object? Done;
}

/// <summary>
/// How the player is (body.js): their hearts, what is left of their last meals,
/// and what they are good at. The rules are body.py's; the live server counts
/// all of it, and a level is worked out here from how often a thing was done.
/// </summary>
public static class Body
{
    private const int Many = 5;

    /// <summary>`Mends`: from how much food on the hearts come back.</summary>
    private static BodyBook s_rules = NoRules();

    private static BodyBook NoRules() => new BodyBook { Full = 100, Hearts = 10, Mends = 50, Steps = Rows.Of(0.0), Skills = new Rows<Skill>() };

    /// <summary>To be called with `body` of the scene, before the engine starts.</summary>
    public static void Know(BodyBook? said)
    {
        if (said != null)
        {
            s_rules = said;
        }
    }

    internal static BodyBook Rules => s_rules;

    /// <summary>The level of whoever did it that many times.</summary>
    public static double LevelOf(double many) => s_rules.Steps.Where(step => many >= step).Count;

    /// <summary>What a skill is called, or null for none there is.</summary>
    public static string? SkillName(string key)
    {
        Skill? skill = s_rules.Skills.Find(one => one.Key == key);
        return skill == null ? null : skill.Name;
    }

    /// <summary>The pictures of a row that are full, by halves: some food left is never shown as none.</summary>
    public static double RowOf(double value, double full) => Math.Ceiling(2.0 * Many * value / full) / 2;

    /// <summary>The words of a skill, with what it is worth in them.</summary>
    [Template("{says}.replace(\"{}\", {worth})")] private static extern string Said(string says, double worth);

    /// <summary>
    /// What is shown of the skills of whoever did each so often, a plain
    /// { skill: how often }, and the level of them all together: one more for
    /// each level of any.
    /// </summary>
    public static BodySkills SkillsOf(object? done)
    {
        Rows<double> steps = s_rules.Steps;
        Rows<Skill> all = s_rules.Skills;
        Rows<BodySkill> skills = new Rows<BodySkill>();
        double sum = 1;
        for (int i = 0; i < all.Count; i++)
        {
            Skill one = all[i];
            double many = done == null ? 0 : Js.Field<double?>(done, one.Key) ?? 0;
            int level = steps.Where(step => many >= step).Count;
            double part = level >= steps.Count ? 1 : (many - steps[level - 1]) / (steps[level] - steps[level - 1]);
            string says = Said(one.Says, Js.Round(one.Least + (one.More * (level - 1))));
            skills.Add(new BodySkill(one.Key, one.Name, one.Thing, level, part, says));
            sum += level - 1;
        }

        return new BodySkills(skills, sum);
    }

    /// <summary>What the panel says of it, in a line.</summary>
    public static string WordsOf(double food, double hearts)
    {
        if (hearts == 0)
        {
            return "You are a ghost: eat something to come back.";
        }

        if (food == 0)
        {
            return "Your stomach is empty: eat, or you lose hearts as you go.";
        }

        if (hearts >= s_rules.Hearts)
        {
            return "Walking, digging and fishing make you hungry.";
        }

        return food >= s_rules.Mends ? "Your hearts are coming back." : "Your hearts come back once you are half full.";
    }
}

/// <summary>
/// The hearts and drumsticks beside the ways into build mode and the bag, and
/// the panel a click on them opens, with the skills, the level of each and what
/// it is good for (makeBody of body.js).
///
/// The live server counts all of it (live.py, Body) and says it to its member
/// alone. A guest, whom it does not know, is never hungry and sees none of it.
/// </summary>
public sealed class BodyKeeper
{
    // How many pictures a row has, how wide each is, and how far one is from the next
    private const double Many = 5, Wide = 9, Step = 10;
    // The pictures of the panel, in pixels: two for one of the artwork
    private const double Size = 32;
    // What one no longer has, inside its outline
    private const string Outline = "k", None = ".", Empty = "#6b6478";

    // Drawn for this village, a letter a pixel, as in drawings.py. Here and not
    // in the atlas: they are of the page, not of the map
    private static readonly Table<string, string> s_inks = Inks();
    private static readonly Rows<string> s_heart = Rows.Of(
        ".kkk.kkk.",
        "krrrkrrrk",
        "krhrrrrrk",
        "krrrrrrdk",
        ".krrrrdk.",
        "..krrdk..",
        "...kdk...",
        "....k....",
        ".........");
    private static readonly Rows<string> s_food = Rows.Of(
        "...kkkkk.",
        "..kbbbbbk",
        ".kblbbbbk",
        ".kbbbbbmk",
        ".kbbbbmmk",
        "..kbbmmk.",
        ".kwkkkk..",
        "kwwk.....",
        ".kk......");

    private readonly BodyEvents _events;
    private readonly Dom.HTMLElement _openButton, _all, _close, _name, _rows, _note, _skills;
    /// <summary>As the server says it, or null where nobody is hungry.</summary>
    private Being? _now;
    private bool _offered, _opened;

    private sealed class Being
    {
        public readonly double Food, Hearts;
        /// <summary>A plain { skill: how often }.</summary>
        public readonly object Done;
        public Being(double food, double hearts, object done) { Food = food; Hearts = hearts; Done = done; }
    }

    private static Table<string, string> Inks()
    {
        Table<string, string> inks = new Table<string, string>();
        inks.Set("k", "#3a3a50");
        inks.Set("r", "#e2453c");
        inks.Set("h", "#ff9a80");
        inks.Set("d", "#a82c3c");
        inks.Set("b", "#c9763d");
        inks.Set("l", "#efb070");
        inks.Set("m", "#8f4a2c");
        inks.Set("w", "#ffffff");
        return inks;
    }

    /// <summary>To be made once the page is there.</summary>
    public BodyKeeper(BodyEvents on)
    {
        _events = on;
        _openButton = Elements.ById<Dom.HTMLElement>("village-you-open");
        _all = Elements.ById<Dom.HTMLElement>("village-you");
        _close = Elements.ById<Dom.HTMLElement>("village-you-close");
        _name = Elements.ById<Dom.HTMLElement>("village-you-name");
        _rows = Elements.ById<Dom.HTMLElement>("village-you-rows");
        _note = Elements.ById<Dom.HTMLElement>("village-you-note");
        _skills = Elements.ById<Dom.HTMLElement>("village-you-skills");

        Events.Listen(_openButton, "click", _ => Turn());
        Events.Listen(_close, "click", _ => Close());
        Events.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)), false);
        Draw();
    }

    private void Turn()
    {
        if (_opened)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void Pressed(Dom.KeyboardEvent e)
    {
        if (_opened && !BagPage.IsTyping(e) && e.key == "Escape")
        {
            Close();
        }
    }

    // --- the panel ---

    /// <summary>A row of five, of which so many are full: a canvas.</summary>
    private static Dom.HTMLElement RowOf(Rows<string> lines, double full)
    {
        Surface cut = Elements.Make<Surface>("canvas");
        Canvas ctx = cut.Pen();
        cut.Width = (Many * Step) - 1;
        cut.Height = lines.Count;
        Dom.HTMLElement made = Js.As<Dom.HTMLElement>(cut);
        made.className = "village-row";
        for (int n = 0; n < Many; n++)
        {
            for (int y = 0; y < lines.Count; y++)
            {
                Rows<string> letters = Js.Letters(lines[y]);
                for (int x = 0; x < letters.Count; x++)
                {
                    string ink = letters[x];
                    if (ink == None)
                    {
                        continue;
                    }

                    ctx.FillStyle = ink == Outline || x < (full - n) * Wide ? s_inks.Get(ink) : Empty;
                    ctx.FillRect((n * Step) + x, y, 1, 1);
                }
            }
        }

        return made;
    }

    private static Rows<Dom.HTMLElement> RowsOf(Being now, BodyBook rules)
    {
        return Rows.Of(RowOf(s_heart, Body.RowOf(now.Hearts, rules.Hearts)), RowOf(s_food, Body.RowOf(now.Food, rules.Full)));
    }

    /// <summary>A line of the panel: its picture, its name, its level, how far to the next, and what it is good for.</summary>
    private static Dom.HTMLElement LineOf(BodySkill skill)
    {
        Dom.HTMLElement made = Elements.Make<Dom.HTMLElement>("li"), called = Elements.Make<Dom.HTMLElement>("strong"), at = Elements.Make<Dom.HTMLElement>("span");
        Dom.HTMLElement bar = Elements.Make<Dom.HTMLElement>("i"), done = Elements.Make<Dom.HTMLElement>("b"), good = Elements.Make<Dom.HTMLElement>("p");
        Surface picture = Elements.Make<Surface>("canvas");
        picture.Width = picture.Height = Size;
        Canvas ctx = picture.Pen();
        ctx.ImageSmoothingEnabled = false;
        Items.DrawThing(ctx, skill.Thing, 0, Size, Size);
        called.textContent = skill.Name;
        at.textContent = Js.Text(skill.Level);
        at.setAttribute("aria-label", "level " + Js.Text(skill.Level));
        done.style.width = Js.Text(Js.Round(100 * skill.Part)) + "%";
        Elements.Append(bar, done);
        good.textContent = skill.Says;
        Elements.Append(made, picture);
        Elements.Append(made, called);
        Elements.Append(made, at);
        Elements.Append(made, bar);
        Elements.Append(made, good);
        return made;
    }

    public void Draw()
    {
        Being? now = _offered ? _now : null;
        if (now == null)
        {
            _opened = false;
        }

        _openButton.hidden = now == null;
        _openButton.setAttribute("aria-expanded", BagPage.YesNo(_opened));
        _all.hidden = !_opened;
        if (now != null)
        {
            BodyBook rules = Body.Rules;
            string words = "Hearts: " + Js.Text(now.Hearts / 2) + " of " + Js.Text(rules.Hearts / 2) + ". Food: " + Js.Text(now.Food) + " of " + Js.Text(rules.Full);
            Elements.Fill(_openButton, RowsOf(now, rules));
            _openButton.title = words;
            _openButton.setAttribute("aria-label", words);
            if (_opened)
            {
                DrawPanel(now, rules);
            }
        }

        _events.Change?.Invoke();
    }

    private void DrawPanel(Being now, BodyBook rules)
    {
        BodySkills all = Body.SkillsOf(now.Done);
        _name.textContent = "You, level " + Js.Text(all.Level);
        Elements.Fill(_rows, RowsOf(now, rules));
        _note.textContent = Body.WordsOf(now.Food, now.Hearts);
        Elements.Toggle(_note, "data-wrong", now.Food == 0);
        Elements.Fill(_skills, all.Skills.Map(skill => LineOf(skill)));
    }

    public void Open()
    {
        if (!_offered || _now == null || _opened)
        {
            return;
        }

        _opened = true;
        _events.Open?.Invoke();
        Draw();
    }

    public void Close()
    {
        if (!_opened)
        {
            return;
        }

        _opened = false;
        Draw();
    }

    // --- what the page tells ---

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
            ? new Being(Js.As<double>(now.Food), Js.As<double>(now.Hearts), now.Done ?? Plain.Empty())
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

    public bool Opened => _opened;

    public BodyState State
    {
        get
        {
            BodyState state = new BodyState { Offered = _offered, Open = _opened };
            if (_now != null)
            {
                state.Food = _now.Food;
                state.Hearts = _now.Hearts;
                state.Done = Js.Copy(_now.Done);
                state.Level = Body.SkillsOf(_now.Done).Level;
            }

            return state;
        }
    }
}
