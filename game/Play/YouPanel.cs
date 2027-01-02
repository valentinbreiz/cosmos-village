using System;

namespace Village;

/// <summary>The hearts and the food, two pixels for one of the drawing: beside each other, or the food under the hearts.</summary>
internal sealed class BeingPart : Part
{
    private const double Large = 2, Between = 8, Under = 4;
    private readonly BodyKeeper.Being _now;
    private bool _isWide;

    public BeingPart(BodyKeeper.Being now) : base("being", Body.CountOf(now.Food, now.Hearts)) { _now = now; }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        _isWide = room >= (2 * Large * BodyArt.Across) + Between;
        Width = room;
        Height = _isWide ? Large * BodyArt.High : (2 * Large * BodyArt.High) + Under;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        pen.Save();
        pen.Translate(X, Y);
        pen.Scale(Large, Large);
        BodyArt.DrawHearts(pen, _now.Hearts, 0, 0);
        BodyArt.DrawFood(pen, _now.Food, _isWide ? Math.Floor(Width / Large) - BodyArt.Across : 0, _isWide ? 0 : BodyArt.High + (Under / Large));
        pen.Restore();
    }
}

/// <summary>A skill: its picture, its name, its level, how far to the next, and what it is good for.</summary>
internal sealed class SkillPart : Part
{
    private const double Picture = 32, Beside = 8, Bar = 8, Edge = 2;
    private readonly BodySkill _skill;
    private readonly string _level;
    private Rows<string> _lines = new Rows<string>();
    private double _levelWide;

    public SkillPart(BodySkill skill) : base("skill:" + skill.Key, skill.Name + ", level " + Js.Text(skill.Level) + ". " + skill.Says)
    {
        _skill = skill;
        _level = Js.Text(skill.Level);
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        _lines = Skin.Wrap(pen, _skill.Says, room - Picture - Beside);
        _levelWide = pen.MeasureText(_level).Width;
        Width = room;
        Height = Skin.Line + Bar + (_lines.Count * Skin.Line);
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        double left = X + Picture + Beside, wide = Width - Picture - Beside, top = Y + Skin.Line;
        Items.DrawThing(pen, _skill.Thing, X, Y + Math.Floor((Height + Picture) / 2), Picture);
        Skin.Write(pen, _skill.Name, left, Y - 1, Skin.Ink);
        Skin.Write(pen, _level, X + Width - Math.Ceiling(_levelWide), Y - 1, Skin.Ink);
        pen.FillStyle = Skin.Dim;
        pen.FillRect(left, top, wide, Bar);
        pen.FillStyle = Skin.LowPaper;
        pen.FillRect(left + Edge, top + Edge, wide - (2 * Edge), Bar - (2 * Edge));
        pen.FillStyle = Skin.Wood;
        pen.FillRect(left + Edge, top + Edge, Math.Round((wide - (2 * Edge)) * _skill.Part), Bar - (2 * Edge));
        for (int i = 0; i < _lines.Count; i++)
        {
            Skin.Write(pen, _lines[i], left, top + Bar + (i * Skin.Line), Skin.Dim);
        }
    }
}

/// <summary>
/// How one is, drawn by the game for a version that is met with a stick: the
/// hearts, the food, what to do about them, and the skills. The page has its own
/// (BodyPanel), which a click on the hearts opens.
/// </summary>
public sealed class YouPanel : Panel
{
    private BodyKeeper? _body;

    public YouPanel(IPanelStage stage, Skin skin, Tabs? tabs = null) : base("you", stage, skin, tabs) { }

    public void Serve(BodyKeeper body) => _body = body;

    public void Draw()
    {
        // A picture of the skin may come before it is known how one is
        if (_body == null)
        {
            return;
        }

        if (_body.IsOpen)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public override void Close() => _body?.Close();

    protected override void Describe(Sheet sheet)
    {
        BodyKeeper.Being now = Js.Sure(Js.Sure(_body).Shown);
        BodySkills all = now.Skills;
        // The skills have long lines, and nothing beside them is a slot
        sheet.Across = 3;
        sheet.Start = "tab:" + Name;
        Head(sheet, "You", "Close");
        sheet.Main();
        sheet.Add(new FlowBlock(Rows.Of<Part>(new TextPart("level", "You, level " + Js.Text(all.Level), Skin.Ink))));
        sheet.Add(new FlowBlock(Rows.Of<Part>(new BeingPart(now))));
        sheet.Add(new FlowBlock(Rows.Of<Part>(new TextPart("note", Body.WordsOf(now.Food, now.Hearts), now.Food == 0 ? Skin.Wrong : Skin.Dim))));
        sheet.Aside();
        for (int i = 0; i < all.Skills.Count; i++)
        {
            sheet.Add(new FlowBlock(Rows.Of<Part>(new SkillPart(all.Skills[i]))));
        }
    }
}
