using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

// The room of a building, which a manager chooses
public sealed partial class Host
{
    private readonly Dom.HTMLElement _linkForm = Find<Dom.HTMLElement>("village-link"), _linkNote = Find<Dom.HTMLElement>("village-link-note");
    private readonly Dom.HTMLSelectElement _linkRoom = Find<Dom.HTMLSelectElement>("village-link-room");
    private readonly Dom.HTMLButtonElement _linkSave = Find<Dom.HTMLButtonElement>("village-link-save");
    /// <summary>The building whose room is being chosen, by its id.</summary>
    private string? _linking;

    /// <summary>The room the live server lists for that map, or null.</summary>
    private LiveRoom? RoomOf(string mapId) => Js.Field<LiveRoom>(_rooms, mapId);

    private void NoteLink(string words)
    {
        _linkNote.textContent = words;
        _linkNote.hidden = words == "";
    }

    private void CloseLink()
    {
        _linking = null;
        DrawPlace();
    }

    private static Dom.HTMLOptionElement OptionOf(string value, string words)
    {
        Dom.HTMLOptionElement made = PanelDom.Make<Dom.HTMLOptionElement>("option");
        made.value = value;
        made.textContent = words;
        return made;
    }

    /// <summary>The rooms to choose from, under the space each is in, the building's own chosen.</summary>
    private void FillLink(Rows<LiveChoice> choices, LiveRoom? current)
    {
        Table<string, Dom.HTMLOptGroupElement> groups = new Table<string, Dom.HTMLOptGroupElement>();
        HostPage.Fill(_linkRoom, OptionOf("", "No room"));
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
                    group = PanelDom.Make<Dom.HTMLOptGroupElement>("optgroup");
                    group.label = under;
                    groups.Set(under, group);
                    HostPage.Append(_linkRoom, group);
                }

                into = group;
            }

            HostPage.Append(into, OptionOf(choice.Room, choice.Name));
        }

        // Linked, and not among those offered: by invitation, or gone from the
        // space. It is shown as it is and may be kept
        if (current != null && !choices.Any(choice => choice.Room == current.Room))
        {
            Dom.HTMLOptionElement kept = OptionOf(current.Room, (Js.Truthy(current.Name) ? current.Name : current.Room) + " (no longer offered)");
            kept.disabled = true;
            HostPage.Prepend(_linkRoom, kept);
        }

        _linkRoom.value = current?.Room ?? "";
    }

    private async Task OpenLink()
    {
        Building? building = BuildingOf(_view.Building);
        if (building == null || !Js.Truthy(building.InteriorMapId) || _live == null)
        {
            return;
        }

        string mine = building.Id;
        _linking = mine;
        HostPage.Empty(_linkRoom);
        _linkRoom.disabled = _linkSave.disabled = true;
        NoteLink("Reading the rooms…");
        DrawPlace();
        LiveAnswer answer = await _live.Choices();
        if (_linking != mine)
        {
            return;
        }

        if (!Js.IsArray(answer.Rooms))
        {
            NoteLink(Said(s_notLinked, answer.Error, "unreachable"));
            return;
        }

        FillLink(Js.As<Rows<LiveChoice>>(answer.Rooms), RoomOf(Js.As<string>(building.InteriorMapId)));
        _linkRoom.disabled = _linkSave.disabled = false;
        NoteLink("");
        PanelDom.Focus(_linkRoom);
    }

    private async Task SaveLink()
    {
        string? mine = _linking, map = BuildingOf(mine)?.InteriorMapId;
        if (map == null || map == "" || _linkSave.disabled)
        {
            return;
        }

        string? wanted = Js.Truthy(_linkRoom.value) ? _linkRoom.value : null, now = RoomOf(map)?.Room ?? null;
        // As it is already: nothing to ask
        if (wanted != now)
        {
            _linkSave.disabled = true;
            NoteLink("Saving…");
            LiveAnswer answer = await Js.As<Live>(_live).Link(map, wanted);
            if (_linking != mine)
            {
                return;
            }

            _linkSave.disabled = false;
            bool failed = Js.Truthy(answer.Error);
            NoteLink(failed ? Said(s_notLinked, answer.Error, "unreachable") : "");
            if (failed)
            {
                return;
            }
        }

        CloseLink();
        GiveKeysBack();
    }

    private void ListenLink()
    {
        PanelDom.Listen(_placeLink, "click", _ => NetPage.Loose(OpenLink()));
        PanelDom.Listen(Find<Dom.HTMLElement>("village-link-cancel"), "click", _ => CloseLink());
        PanelDom.Listen(_linkForm, "keydown", e =>
        {
            if (Js.As<Dom.KeyboardEvent>(e).key != "Escape")
            {
                return;
            }

            CloseLink();
            GiveKeysBack();
        });
        PanelDom.Listen(_linkForm, "submit", e =>
        {
            e.preventDefault();
            NetPage.Loose(SaveLink());
        });
    }
}
