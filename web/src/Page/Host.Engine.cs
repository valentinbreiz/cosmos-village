using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

// The engine's calls. Each name is the one Valour's component answers to; that of
// the parcels is missing because nothing here turns its tool on.
public sealed partial class Host
{
    /// <summary>The last ones are kept, for a test to read.</summary>
    private void Note(string call)
    {
        _view.Calls.Add(call);
        if (_view.Calls.Count > 200)
        {
            _view.Calls.Cut(0, 1);
        }
    }

    public void OnZoomChanged(double percent)
    {
        Note("OnZoomChanged");
        if (_view.Zoom != null && _view.Zoom != percent)
        {
            _objects?.Close();
        }

        _view.Zoom = percent;
        Find<Dom.HTMLElement>("village-zoom-reset").textContent = Js.Text(percent) + "%";
    }

    public bool OnMapChanged(string mapId, double x, double y)
    {
        Note("OnMapChanged");
        // The house was taken down while they walked in
        if (!_houses.Open(mapId))
        {
            return false;
        }

        _view.MapId = mapId;
        _view.X = x;
        _view.Y = y;
        _view.People = 0;
        _palette?.Close();
        _objects?.Drop();
        _objects?.Moved();
        if (_palette != null && _objects != null)
        {
            OfferPalette();
        }

        if (_bag != null)
        {
            _bag.Draw();
            LookAround();
        }

        DrawMap();
        _minimap?.Moved();
        _live?.At(mapId, x, y, _view.Facing);
        OpenRoom();
        _music.Moved();
        _film.Moved();
        _meeting?.Close();
        return true;
    }

    public void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId)
    {
        Note("OnLocalMoved");
        _view.X = x;
        _view.Y = y;
        _view.Facing = facing;
        _view.MapId = mapId;
        _live?.At(mapId, x, y, facing);
        _minimap?.Moved();
        _objects?.Moved();
        _bag?.Moved();
        _meeting?.Close();
    }

    /// <summary>Nothing of the village is selected any more: the click was for something on it.</summary>
    private void SelectNothing(string mapId, ObjectsClick at)
    {
        _engine?.SetSelection(null, null);
        _view.Building = null;
        _view.Plot = null;
        _objects?.Select(null, mapId, at);
        DrawPlace();
    }

    public void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size)
    {
        Note("OnObjectSelected");
        _meeting?.Close();
        ObjectsClick at = new ObjectsClick(left, top, x, y, size);
        bool carrying = _objects?.Carrying == true;
        // What lies there comes first: it is small, and whatever it lies on is not
        Heap? heap = Items.HeapAt(mapId, x, y);
        Animal? animal = heap != null || carrying || _palette?.Opened == true ? null : Animals.AnimalAt(mapId, x, y);
        if (animal != null)
        {
            SelectNothing(mapId, at);
            _meeting?.Select(animal.Id, left, top, size);
            return;
        }

        if (heap != null && !carrying)
        {
            SelectNothing(mapId, at);
            if (_bag != null && _bag.State.Offered)
            {
                _bag.Fetch(mapId, heap);
            }
            else if (_view.Account?.State == "guest")
            {
                _objects?.Say("Sign in to the chat to pick things up.");
            }

            return;
        }

        // A sign stands before its parcel: a click on it is for that one
        string? signed = objectId == null && _view.Building == null && _view.Plot == null ? _parcels.SignAt(mapId, x, y) : null;
        if (signed != null)
        {
            _engine?.SetSelection(null, signed);
            SelectPlot(signed);
        }

        _objects?.Select(objectId, mapId, at);
    }

    /// <summary>Another place: what the last question about a parcel came to is of the one before.</summary>
    private void ForgetQuestion()
    {
        _parcelNote = "";
        _parcelSure = null;
    }

    public void OnBuildingSelected(string? buildingId, string mapId)
    {
        Note("OnBuildingSelected");
        if (_view.Building != buildingId)
        {
            ForgetQuestion();
        }

        _view.Building = buildingId;
        if (buildingId != null)
        {
            _bag?.Close();
        }

        DrawPlace();
    }

    public void OnPlotSelected(string? plotId, string mapId)
    {
        Note("OnPlotSelected");
        SelectPlot(plotId);
    }

    private void SelectPlot(string? plotId)
    {
        if (_view.Plot != plotId)
        {
            ForgetQuestion();
        }

        _view.Plot = plotId;
        if (plotId != null)
        {
            _bag?.Close();
        }

        DrawPlace();
    }

    public Task OnBuildTileSelected(double x, double y, string? objectId)
    {
        Note("OnBuildTileSelected");
        if (_objects != null && _objects.Carrying)
        {
            return _objects.Put(x, y);
        }

        return _palette == null ? Task.CompletedTask : _palette.Chosen(x, y, objectId);
    }

    public Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key)
    {
        Note("OnBuildTerrainStrokeSelected");
        return _palette == null ? Task.CompletedTask : _palette.Painted(tiles, key);
    }

    public Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key)
    {
        Note("OnBuildWallStrokeSelected");
        return _palette == null ? Task.CompletedTask : _palette.Painted(tiles, key);
    }
}
