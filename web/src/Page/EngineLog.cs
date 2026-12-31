using System.Threading.Tasks;

namespace Village;

/// <summary>What the engine tells the game, passed on, and the name of each call kept for a test to read.</summary>
internal sealed class EngineLog : IEngineHost
{
    private const int Most = 200;
    private readonly IEngineHost _to;
    private readonly Rows<string> _calls;

    public EngineLog(IEngineHost to, Rows<string> calls)
    {
        _to = to;
        _calls = calls;
    }

    /// <summary>The last ones are kept.</summary>
    private void Note(string call)
    {
        _calls.Add(call);
        if (_calls.Count > Most)
        {
            _calls.Cut(0, 1);
        }
    }

    public void OnZoomChanged(double percent)
    {
        Note("OnZoomChanged");
        _to.OnZoomChanged(percent);
    }

    public bool OnMapChanged(string mapId, double x, double y)
    {
        Note("OnMapChanged");
        return _to.OnMapChanged(mapId, x, y);
    }

    public void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId)
    {
        Note("OnLocalMoved");
        _to.OnLocalMoved(x, y, facing, buildingId, mapId);
    }

    public void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size)
    {
        Note("OnObjectSelected");
        _to.OnObjectSelected(objectId, mapId, left, top, x, y, size);
    }

    public void OnBuildingSelected(string? buildingId, string mapId)
    {
        Note("OnBuildingSelected");
        _to.OnBuildingSelected(buildingId, mapId);
    }

    public void OnPlotSelected(string? plotId, string mapId)
    {
        Note("OnPlotSelected");
        _to.OnPlotSelected(plotId, mapId);
    }

    public Task OnBuildTileSelected(double x, double y, string? objectId)
    {
        Note("OnBuildTileSelected");
        return _to.OnBuildTileSelected(x, y, objectId);
    }

    public Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key)
    {
        Note("OnBuildTerrainStrokeSelected");
        return _to.OnBuildTerrainStrokeSelected(tiles, key);
    }

    public Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key)
    {
        Note("OnBuildWallStrokeSelected");
        return _to.OnBuildWallStrokeSelected(tiles, key);
    }
}
