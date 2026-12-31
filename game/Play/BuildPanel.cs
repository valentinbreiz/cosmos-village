using System;

namespace Village;

/// <summary>Build mode: the tools, what one does next, and what there is to choose from. The map is beside it, or under it with a stick.</summary>
public sealed class BuildPanel : Panel, IBuildView
{
    /// <summary>What the tools are called here. The first row is what one does with a piece, the second what one paints.</summary>
    private static readonly Phrases s_tools = new Phrases(Rows.Of(
        Builder.Look, "Look", Builder.Shift, "Move", Builder.Erase, "Remove", Builder.Ground, "Ground", Builder.Fence, "Walls"));

    /// <summary>One of the things there is to choose from.</summary>
    private sealed class Card : CardPart
    {
        private readonly BuildArt _art;
        private readonly BuildChoice _choice;

        public Card(BuildArt art, BuildChoice choice) : base("item:" + choice.Key, choice.Name)
        {
            _art = art;
            _choice = choice;
        }

        public override bool IsLarge => _choice.IsHouse;
        protected override Spot PictureSize(double box) => _art.SizeOf(_choice, box);
        protected override void DrawPicture(Canvas pen, double x, double y, double box) => _art.Draw(pen, _choice, x, y, box);
    }

    private readonly BuildArt _art;
    private Builder? _builder;
    /// <summary>The kinds are listed, in the place of what they hold.</summary>
    private bool _picksKind;
    /// <summary>What was listed when it was drawn last, and whether a yes was waited for.</summary>
    private string _listed = "";
    private bool _waited;

    public BuildPanel(IPanelStage stage, Skin skin, BuildArt art, Tabs? tabs = null) : base("build", stage, skin, tabs) { _art = art; }

    public void Serve(Builder builder) => _builder = builder;

    public void Draw()
    {
        // A picture may come before build mode is there
        if (_builder == null)
        {
            return;
        }

        if (!_builder.IsOpen)
        {
            _picksKind = _waited = false;
            _listed = "";
            _art.Forget();
            Hide();
            return;
        }

        if (_builder.IsWaiting && !_waited)
        {
            Lead("sure");
        }

        _waited = _builder.IsWaiting;
        if (_builder.Aim != null && _builder.Aim.IsOn)
        {
            StepAside();
            return;
        }

        string listed = _builder.IsPainting ? _builder.Tool : _builder.Kind + "/" + _builder.Typed;
        if (listed != _listed)
        {
            _listed = listed;
            ToTop();
        }

        Show();
    }

    public override void Close() => _builder?.Close();

    /// <summary>The map is what one builds on: a finger beside the panel goes there.</summary>
    public override void Beside() => _builder?.GoOut();

    private Builder Builder => Js.Sure(_builder);

    protected override void Describe(Sheet sheet)
    {
        bool steered = Stick != null;
        sheet.Fills = true;
        sheet.IsTight = steered;
        Rows<Part> list = List();
        Head(sheet, "Build", "Done");
        sheet.Main();
        Rows<Rows<Part>> tools = Rows.Of(Rows.Of(Tool(Builder.Look), Tool(Builder.Shift), Tool(Builder.Erase)));
        if (Builder.MayPaint)
        {
            tools.Add(Rows.Of(Tool(Builder.Ground), Tool(Builder.Fence)));
        }

        sheet.Add(new ShareBlock(tools));
        // Two lines whatever it says: the pieces under it do not move
        sheet.Add(new FlowBlock(Rows.Of<Part>(new TextPart("note", Builder.Note, Builder.IsWrong ? Skin.Wrong : Skin.Dim, 2))));
        if (Builder.IsWaiting)
        {
            // For a house that takes the place of some pieces
            sheet.Add(new ShareBlock(Rows.Of(Rows.Of<Part>(new ButtonPart("sure", steered ? "Build there" : "Take them away and build", Builder.Confirm, true)))));
        }

        if (!Builder.IsPainting)
        {
            Rows<Part> find = Rows.Of<Part>(new ChoicePart("kind", Builder.Kind, TurnKinds) { IsOn = _picksKind, Next = _picksKind ? "kind:" + Builder.Kind : null });
            if (!steered)
            {
                find.Add(new FieldPart("search", "Search the furniture", Builder.Typed, "Search", Builder.Search));
            }

            sheet.Add(new ShareBlock(Rows.Of(find)));
        }

        sheet.AddBeside(new FlowBlock(Rows.Of<Part>(new NowPart("name", NameOn, 2))));
        sheet.Aside();
        sheet.Roll();
        sheet.Add(_picksKind || list.Count == 0 || list[0].Key == "none" ? new FlowBlock(list) : new CardsBlock(list));
        sheet.Start = list.Count > 0 && !_picksKind ? list[0].Key : null;
    }

    /// <summary>The name of the thing one is on, or has in hand: where there are only pictures.</summary>
    private string NameOn() => PartOn is CardPart card ? card.Words : Builder.Item?.Name ?? "";

    private Part Tool(string tool) => new ButtonPart("tool:" + tool, s_tools.Of(tool), () =>
    {
        _picksKind = false;
        Builder.Pick(tool);
    })
    {
        IsOn = Builder.Tool == tool,
        // Of one that paints, yes again leads to what one paints with
        Next = Builder.IsPainting && Builder.Tool == tool ? "item:" + (Builder.Item?.Key ?? "") : null,
    };

    /// <summary>What there is to choose from, or the kinds of it.</summary>
    private Rows<Part> List()
    {
        _picksKind = _picksKind && !Builder.IsPainting;
        if (_picksKind)
        {
            return Builder.Kinds().Map<Part>(kind => new ButtonPart("kind:" + kind, kind, () => TakeKind(kind)) { IsOn = kind == Builder.Kind });
        }

        Rows<BuildChoice> choices = Builder.Choices();
        return choices.Count == 0
            ? Rows.Of<Part>(new TextPart("none", "Nothing by that name.", Skin.Dim))
            : choices.Map<Part>(choice => new Card(_art, choice) { IsOn = choice == Builder.Item, Press = () => Builder.Choose(choice) });
    }

    private void TurnKinds()
    {
        _picksKind = !_picksKind;
        ToTop();
        Show();
    }

    private void TakeKind(string kind)
    {
        _picksKind = false;
        Lead(null);
        Builder.List(kind);
    }
}
