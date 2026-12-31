using System;

namespace Village;

/// <summary>The bag: what one has on, what is in it, and what can be done with the thing one chose.</summary>
public sealed class BagPanel : Panel, IBagView
{
    /// <summary>Where one has a thing on, in the order they are shown.</summary>
    private static readonly Rows<string> s_slots = Rows.Of("hand", "head", "face");

    private BagKeeper? _bag;

    public BagPanel(IPanelStage stage, Skin skin) : base("bag", stage, skin) { }

    public void Serve(BagKeeper bag) => _bag = bag;

    public void Draw()
    {
        // A picture of the skin may come before the bag
        if (_bag == null)
        {
            return;
        }

        if (_bag.IsOpen)
        {
            Show();
        }
        else
        {
            Hide();
        }
    }

    public override void Close() => _bag?.Close();

    private BagKeeper Bag => Js.Sure(_bag);

    protected override void Describe(Sheet sheet)
    {
        sheet.Add(new EndsBlock(new TextPart("title", "Bag", Skin.Ink), new ButtonPart("close", "Close", Bag.Close)));
        sheet.Main();
        sheet.Add(new GridBlock(s_slots.Map(Worn)));
        Rows<string> keys = Bag.Things;
        Rows<Part> things = keys.Map(key => Slot(key, Bag.ManyOf(key), null));
        for (int i = things.Count; i < Bag.Room; i++)
        {
            things.Add(new SlotPart("room" + Js.Text(i), ""));
        }

        sheet.Add(new GridBlock(things));
        sheet.Start = keys.Count > 0 ? "thing:" + keys[0] : null;
        sheet.Aside();
        DescribeChosen(sheet);
    }

    private Part Worn(string slot)
    {
        string? key = Js.Field<string>(Bag.Worn, slot);
        return key != null ? Slot(key, 1, slot) : new SlotPart("none:" + slot, Items.Slots.Get(slot) ?? "");
    }

    /// <summary>One place with a thing in it, which is on them when it has a slot.</summary>
    private Part Slot(string key, double many, string? slot)
    {
        string name = Items.NameOf(key);
        BagPick? chosen = Bag.Chosen;
        Action choose = () => Bag.Choose(key, slot);
        return new SlotPart(slot != null ? "on:" + slot : "thing:" + key, slot != null ? name + ", on you" : many > 1 ? name + ", " + Js.Text(many) + " of them" : name,
            (pen, left, top) => Items.DrawThing(pen, key, left, top + SlotPart.Picture, SlotPart.Picture), many)
        {
            Press = choose,
            Reached = choose,
            Next = Bag.ChosenUse != null ? "use" : "hold",
            IsOn = chosen != null && chosen.Key == key && (chosen.Slot ?? null) == slot,
        };
    }

    /// <summary>What the one chosen is for, or what went wrong with it, and what can be done with it.</summary>
    private void DescribeChosen(Sheet sheet)
    {
        Thing? kind = Bag.ChosenKind;
        string name = kind != null ? kind.Name : Bag.IsEmpty ? "Nothing yet: pick up what lies about." : "Choose something";
        sheet.Add(new FlowBlock(Rows.Of<Part>(new TextPart("name", name, Skin.Ink),
            Bag.Note != "" ? new TextPart("note", Bag.Note, Skin.Wrong, 2) : new TextPart("hint", kind?.Hint ?? "", Skin.Dim, 2))));
        sheet.Add(new FlowBlock(kind == null ? new Rows<Part>() : Deeds(kind), true));
    }

    private Rows<Part> Deeds(Thing kind)
    {
        Rows<Part> does = new Rows<Part>();
        if (Bag.ChosenUse != null)
        {
            does.Add(Button("use", Js.Sure(Bag.ChosenUse), Bag.UseChosen, true));
        }

        does.Add(Button("hold", Bag.Chosen?.Slot != null ? "Put away" : kind.Slot == "hand" ? "Hold" : "Wear", Bag.HoldChosen));
        does.Add(Button("lay", "Lay down", Bag.LayChosen));
        if (Bag.ChosenMany > 1)
        {
            does.Add(Button("every", "Lay all " + Js.Text(Bag.ChosenMany) + " down", Bag.LayEvery));
        }

        return does;
    }

    private Part Button(string key, string words, Action press, bool isMain = false) => new ButtonPart(key, words, press, isMain) { IsOff = Bag.IsAsking };
}
