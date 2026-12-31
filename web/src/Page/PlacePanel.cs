using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The card of a place, on the page, with the form a manager chooses the room of a building in.</summary>
public sealed class PlacePanel : IPlaceView
{
    /// <summary>The canvas of the village, which gets the keys back.</summary>
    private readonly Dom.HTMLCanvasElement _canvas;
    private readonly Dom.HTMLElement _box = Elements.ById<Dom.HTMLElement>("village-place"), _name = Elements.ById<Dom.HTMLElement>("village-place-name"),
        _hint = Elements.ById<Dom.HTMLElement>("village-place-hint"), _room = Elements.ById<Dom.HTMLElement>("village-place-room"),
        _enter = Elements.ById<Dom.HTMLElement>("village-place-enter"), _link = Elements.ById<Dom.HTMLElement>("village-place-link"),
        _note = Elements.ById<Dom.HTMLElement>("village-place-note"), _linkForm = Elements.ById<Dom.HTMLElement>("village-link"),
        _linkNote = Elements.ById<Dom.HTMLElement>("village-link-note"), _linkCancel = Elements.ById<Dom.HTMLElement>("village-link-cancel");
    private readonly Dom.HTMLButtonElement _claim = Elements.ById<Dom.HTMLButtonElement>("village-place-claim"), _raze = Elements.ById<Dom.HTMLButtonElement>("village-place-raze"),
        _free = Elements.ById<Dom.HTMLButtonElement>("village-place-free"), _keep = Elements.ById<Dom.HTMLButtonElement>("village-place-keep"),
        _linkSave = Elements.ById<Dom.HTMLButtonElement>("village-link-save");
    private readonly Dom.HTMLSelectElement _linkRoom = Elements.ById<Dom.HTMLSelectElement>("village-link-room");
    private PlaceCard _card = null;
    private Company _company = null;
    /// <summary>The building whose room is being chosen, by its id.</summary>
    private string? _linking;

    public PlacePanel(Dom.HTMLCanvasElement canvas) { _canvas = canvas; }

    public void Serve(PlaceCard card)
    {
        _card = card;
        _company = card.Company;
        Events.Listen(_enter, "click", _ => card.Enter());
        Events.Listen(_claim, "click", _ => card.ClaimParcel());
        Events.Listen(_free, "click", _ => card.FreeParcel());
        Events.Listen(_raze, "click", _ => card.RazeHouse());
        Events.Listen(_keep, "click", _ => card.KeepParcel());
        ListenLink();
    }

    public void Close() => _box.hidden = true;

    public void Draw()
    {
        ParcelOffer parcel = _card.Parcel;
        _box.hidden = false;
        _name.textContent = _card.Name;
        Tell(_hint, _card.Hint);
        Tell(_room, _card.Talk == "" ? "" : "Inside, one talks in " + _card.Talk + ".");
        Tell(_note, parcel.Note);
        _claim.hidden = !parcel.CanClaim;
        _raze.hidden = !parcel.CanRaze;
        _raze.textContent = parcel.RazeLabel;
        _free.hidden = !parcel.CanFree;
        _free.textContent = parcel.FreeLabel;
        _keep.hidden = !parcel.IsSure;
        _claim.disabled = _raze.disabled = _free.disabled = _keep.disabled = parcel.IsAsking;
        _enter.hidden = _card.Inside == null || parcel.IsSure;
        // The form is of the building it was opened on, for who may still use it
        if (_linking != null && (_linking != _card.Building?.Id || !_company.IsManager))
        {
            _linking = null;
        }

        _link.hidden = !_card.CanLink || _linking != null || parcel.IsSure;
        _linkForm.hidden = _linking == null;
    }

    /// <summary>Words, and nothing in their place where there are none.</summary>
    private static void Tell(Dom.HTMLElement line, string words)
    {
        line.textContent = words;
        line.hidden = words == "";
    }

    // --- the room of a building ---

    private void NoteLink(string words) => Tell(_linkNote, words);

    private void CloseLink()
    {
        _linking = null;
        _card.Draw();
    }

    private static Dom.HTMLOptionElement OptionOf(string value, string words)
    {
        Dom.HTMLOptionElement made = Elements.Make<Dom.HTMLOptionElement>("option");
        made.value = value;
        made.textContent = words;
        return made;
    }

    /// <summary>The rooms to choose from, under the space each is in, the building's own chosen.</summary>
    private void FillLink(Rows<LiveChoice> choices, LiveRoom? current)
    {
        Table<string, Dom.HTMLOptGroupElement> groups = new Table<string, Dom.HTMLOptGroupElement>();
        Elements.FillWith(_linkRoom, OptionOf("", "No room"));
        for (int i = 0; i < choices.Count; i++)
        {
            LiveChoice choice = choices[i];
            Dom.HTMLElement into = _linkRoom;
            string? under = choice.Under;
            if (under != null && under != "")
            {
                Dom.HTMLOptGroupElement? group = groups.Get(under);
                if (group == null)
                {
                    group = Elements.Make<Dom.HTMLOptGroupElement>("optgroup");
                    group.label = under;
                    groups.Set(under, group);
                    Elements.Append(_linkRoom, group);
                }

                into = group;
            }

            Elements.Append(into, OptionOf(choice.Room, choice.Name));
        }

        // Linked, and not among those offered: by invitation, or gone from the
        // space. It is shown as it is and may be kept
        if (current != null && !choices.Any(choice => choice.Room == current.Room))
        {
            Dom.HTMLOptionElement kept = OptionOf(current.Room, (Js.Truthy(current.Name) ? current.Name : current.Room) + " (no longer offered)");
            kept.disabled = true;
            Elements.Prepend(_linkRoom, kept);
        }

        _linkRoom.value = current?.Room ?? "";
    }

    private async Task OpenLink()
    {
        Building? building = _card.BuildingOf(_card.BuildingId);
        if (building == null || !Js.Truthy(building.InteriorMapId) || _company.Live == null)
        {
            return;
        }

        string mine = building.Id;
        _linking = mine;
        Elements.Empty(_linkRoom);
        _linkRoom.disabled = _linkSave.disabled = true;
        NoteLink("Reading the rooms…");
        _card.Draw();
        LiveAnswer answer = await _company.Live.Choices();
        if (_linking != mine)
        {
            return;
        }

        if (!Js.IsArray(answer.Rooms))
        {
            NoteLink(Refusals.Link.Of(answer.Error));
            return;
        }

        FillLink(Js.As<Rows<LiveChoice>>(answer.Rooms), _company.RoomOf(Js.As<string>(building.InteriorMapId)));
        _linkRoom.disabled = _linkSave.disabled = false;
        NoteLink("");
        Elements.Focus(_linkRoom);
    }

    private async Task SaveLink()
    {
        string? mine = _linking, map = _card.BuildingOf(mine)?.InteriorMapId;
        if (map == null || map == "" || _linkSave.disabled)
        {
            return;
        }

        string? wanted = Js.Truthy(_linkRoom.value) ? _linkRoom.value : null, now = _company.RoomOf(map)?.Room ?? null;
        // As it is already: nothing to ask
        if (wanted != now)
        {
            _linkSave.disabled = true;
            NoteLink("Saving…");
            LiveAnswer answer = await (_company.Live?.Link(map, wanted) ?? LiveAnswer.None());
            if (_linking != mine)
            {
                return;
            }

            _linkSave.disabled = false;
            bool failed = Js.Truthy(answer.Error);
            NoteLink(failed ? Refusals.Link.Of(answer.Error) : "");
            if (failed)
            {
                return;
            }
        }

        CloseLink();
        Elements.Focus(_canvas);
    }

    private void ListenLink()
    {
        Events.Listen(_link, "click", _ => NetPage.Loose(OpenLink()));
        Events.Listen(_linkCancel, "click", _ => CloseLink());
        Events.Listen(_linkForm, "keydown", e =>
        {
            if (Js.As<Dom.KeyboardEvent>(e).key != "Escape")
            {
                return;
            }

            CloseLink();
            Elements.Focus(_canvas);
        });
        Events.Listen(_linkForm, "submit", e =>
        {
            e.preventDefault();
            NetPage.Loose(SaveLink());
        });
    }
}
