using System;

namespace Village;

/// <summary>
/// What one does with something of the map, drawn by the game for a version that
/// is met with a stick: the page has boxes of its own, of HTML. It is narrow, so
/// that one sees the player and what it is of beside it.
/// </summary>
public abstract class BoxPanel : Panel
{
    private const double Wide = 190;

    protected BoxPanel(string name, IPanelStage stage, Skin skin) : base(name, stage, skin) { }

    /// <summary>What it is of, then what is said of it: what is "" is left out.</summary>
    protected void Say(Sheet sheet, string name, Rows<TextPart> lines)
    {
        sheet.Narrow = Wide;
        Head(sheet, name, "Close");
        for (int i = 0; i < lines.Count; i++)
        {
            if (lines[i].Words != "")
            {
                sheet.Add(new FlowBlock(Rows.Of<Part>(lines[i])));
            }
        }
    }

    /// <summary>Then what one does with it: one is on the first of those.</summary>
    protected static void Offer(Sheet sheet, Rows<Part> deeds)
    {
        if (deeds.Count > 0)
        {
            sheet.Start = deeds[0].Key;
            sheet.Add(new FlowBlock(deeds));
        }
    }
}

/// <summary>A piece of furniture one chose with a finger: to use it, move it, delete it.</summary>
public sealed class PiecePanel : BoxPanel, IPieceView
{
    private Handling? _handling;
    private PieceOffer? _offer;

    public PiecePanel(IPanelStage stage, Skin skin) : base("piece", stage, skin) { }

    public void Serve(Handling handling) => _handling = handling;
    public void Open(PieceOffer offer, MapClick at) => Draw(offer);

    public void Draw(PieceOffer offer)
    {
        _offer = offer;
        Show();
    }

    public override void Close()
    {
        _handling?.Close();
        Hide();
    }

    /// <summary>What is said for a moment goes where all of it does (Game.Told), and what is in hand is on the map.</summary>
    public void DrawBar(Notice notice, bool carrying) { }

    protected override void Describe(Sheet sheet)
    {
        Handling handling = Js.Sure(_handling);
        PieceOffer offer = Js.Sure(_offer);
        Say(sheet, offer.Kind.Name, Rows.Of(new TextPart("note", offer.Note, Skin.Dim)));
        Rows<Part> deeds = new Rows<Part>();
        if (offer.Use != null)
        {
            deeds.Add(new ButtonPart("use", offer.Use, handling.Use, true) { IsOff = offer.IsAsking || !offer.CanUse });
        }

        if (offer.IsMovable)
        {
            bool isOff = offer.IsAsking || offer.IsKept;
            deeds.Add(new ButtonPart("move", "Move", () => NetPage.Loose(handling.Lift())) { IsOff = isOff });
            deeds.Add(new ButtonPart("delete", "Delete", () => NetPage.Loose(handling.Remove())) { IsOff = isOff });
        }

        Offer(sheet, deeds);
    }
}

/// <summary>An animal one looks at.</summary>
public sealed class AnimalPanel : BoxPanel, IMeetingView
{
    private Meeting? _meeting;
    private AnimalOffer? _offer;

    public AnimalPanel(IPanelStage stage, Skin skin) : base("animal", stage, skin) { }

    public void Serve(Meeting meeting) => _meeting = meeting;

    public void Open(AnimalOffer offer, double left, double top, double size)
    {
        _offer = offer;
        Show();
    }

    public override void Close()
    {
        _meeting?.Close();
        Hide();
    }

    protected override void Describe(Sheet sheet)
    {
        AnimalOffer offer = Js.Sure(_offer);
        Say(sheet, offer.Kind.Name, Rows.Of(new TextPart("note", offer.Note, Skin.Dim)));
        Offer(sheet, offer.Deeds.MapN<Part>((deed, n) => new ButtonPart("deed:" + deed, offer.LabelOf(deed), () => Js.Sure(_meeting).Do(deed), n == 0)));
    }
}

/// <summary>A building, or a parcel and the house on it: to go in, to claim it, to give it back.</summary>
public sealed class ParcelPanel : BoxPanel, IPlaceView
{
    private PlaceCard? _card;
    private bool _wasSure;

    public ParcelPanel(IPanelStage stage, Skin skin) : base("place", stage, skin) { }

    public void Serve(PlaceCard card) => _card = card;

    public void Draw()
    {
        bool isSure = Js.Sure(_card).Parcel.IsSure;
        if (isSure && !_wasSure)
        {
            // Where one pressed is the yes now: pressing twice is not to do it
            Lead("keep");
        }

        _wasSure = isSure;
        Show();
    }

    /// <summary>Nothing is chosen any more: it does not come back as the card of a page does once what covered it is gone.</summary>
    public override void Close()
    {
        if (_card != null && !_card.IsEmpty)
        {
            _card.Clear();
        }

        _wasSure = false;
        Hide();
    }

    protected override void Describe(Sheet sheet)
    {
        PlaceCard card = Js.Sure(_card);
        ParcelOffer parcel = card.Parcel;
        Say(sheet, card.Name, Rows.Of(
            new TextPart("hint", card.Hint, Skin.Dim),
            new TextPart("room", card.Talk == "" ? "" : "Inside, one talks in " + card.Talk + ".", Skin.Dim),
            new TextPart("note", parcel.Note, Skin.Wrong)));
        Rows<Part> deeds = new Rows<Part>();
        if (parcel.CanClaim)
        {
            deeds.Add(Button("claim", "Claim this parcel", card.ClaimParcel, true));
        }

        if (card.Inside != null && !parcel.IsSure)
        {
            deeds.Add(Button("enter", "Go in", card.Enter, !parcel.CanClaim));
        }

        if (parcel.CanRaze)
        {
            deeds.Add(Button("raze", parcel.RazeLabel, card.RazeHouse));
        }

        if (parcel.CanFree)
        {
            deeds.Add(Button("free", parcel.FreeLabel, card.FreeParcel));
        }

        if (parcel.IsSure)
        {
            deeds.Add(Button("keep", "Cancel", card.KeepParcel));
        }

        Offer(sheet, deeds);
    }

    private Part Button(string key, string words, Action press, bool isMain = false) => new ButtonPart(key, words, press, isMain) { IsOff = Js.Sure(_card).Parcel.IsAsking };
}
