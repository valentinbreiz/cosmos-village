using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the engine tells the page: the calls Valour's engine makes through invokeMethodAsync.</summary>
public interface IEngineHost
{
    void OnZoomChanged(double percent);
    /// <summary>The player walked through a door. False sends them back.</summary>
    bool OnMapChanged(string mapId, double x, double y);
    void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId);
    /// <summary>A click outside build mode: the piece it is on or null, the click on the canvas, then on the map in tiles of `size` pixels.</summary>
    void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size);
    void OnBuildingSelected(string? buildingId, string mapId);
    void OnPlotSelected(string? plotId, string mapId);
    /// <summary>In build mode: a tile, with the piece on it or the one in hand.</summary>
    Task OnBuildTileSelected(double x, double y, string? objectId);
    Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key);
    Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key);
}

/// <summary>`config` of setBuildMode: what one builds with. Null closes the build mode.</summary>
public sealed class BuildConfig
{
    public bool Enabled;
    /// <summary>"Furnish", "Move", "Erase", "Paint", "Walls" or "Pan".</summary>
    public string? Tool;
    public Furnishing? Definition;
    public WallSet? WallSet;
    public Piece? Moving;
    public string? SelectionKey;
}

/// <summary>`result` of applyBuildResult: what changed of the furniture of a map.</summary>
public sealed class BuildResult
{
    public string? MapId;
    public Rows<string> RemovedObjectIds = new Rows<string>();
    public Rows<Piece> Decorations = new Rows<Piece>();
}

/// <summary>A stroke of the ground or of walls, while the pointer is down.</summary>
public sealed class Stroke
{
    public string SelectionKey = "";
    public Table<string, Spot> Cells = new Table<string, Spot>();
    public double? OptimisticToken;
    public bool Area;
    public Spot Origin = new Spot();
}

/// <summary>The ground of a map as it was before a stroke was shown on it.</summary>
public sealed class Rollback
{
    public double Token;
    public string MapId = "";
    public Rows<Piece> GroundTiles = new Rows<Piece>();
    public Rows<string> TerrainGrid = new Rows<string>();
    public Group<string> PaintedCells = new Group<string>();
}

/// <summary>`state.build` of the engine. The brushes of Valour (state.build.brush) are left out: the page never gives one.</summary>
public sealed class BuildState
{
    public bool Enabled, PanKey, Submitting;
    public string Tool = "Furnish", SelectionKey = "";
    public Furnishing? Definition;
    public WallSet? WallSet;
    public Piece? MovingObject;
    public double? HoverX, HoverY, PointerId;
    public Spot? LastDragTile, CameraOffset;
    public Stroke? Stroke;
    public Rollback? OptimisticRollback;
    public double NextOptimisticId = 1, LastSubmitAt;
    public string? LastSubmitKey;
    public Pan? Pan;
    public HandledPointer? HandledPointerUp;
}

public sealed class Pan { public double PointerId, X, Y; }

public sealed class HandledPointer { public double X, Y, At; }

/// <summary>`state.touch`: the joystick that springs up under a finger.</summary>
public sealed class TouchState
{
    public bool Active, Moved, Far;
    public double? PointerId;
    public double OriginX, OriginY, Dx, Dy;
    public string? Direction;
}

/// <summary>`state.pinch`: two fingers that zoom.</summary>
public sealed class PinchState
{
    public bool Active;
    public double StartDistance = 1, StartZoom = 1;
}

/// <summary>`state.staticLayer`: the ground of a map on one picture.</summary>
public sealed class StaticLayer
{
    public readonly string MapId;
    public readonly double Px;
    public readonly Surface Canvas;
    public StaticLayer(string mapId, double px, Surface canvas) { MapId = mapId; Px = px; Canvas = canvas; }
}

/// <summary>
/// The engine: engine/village.js, whose `state` is the fields here and whose
/// functions are methods. Left out, because nothing of the page calls them:
/// the calls (spatial audio, voice peers), the admin tools, the handheld
/// controls, interact, replaceScene, terrain brushes.
/// </summary>
public sealed partial class Engine
{
    private readonly Surface _canvas;
    /// <summary>The same canvas, as an element of the page.</summary>
    private readonly Dom.HTMLCanvasElement _element;
    private Canvas _ctx;
    private readonly IEngineHost _host;
    private readonly Scene _scene;
    /// <summary>The player as the scene has them: the page changes their id, name and picture while it runs.</summary>
    private Character _localAppearance;
    /// <summary>Null only while drawWhole draws a map with nobody on it.</summary>
    private string? _currentMapId;
    private bool _transitioning, _destroyed, _sprints, _canvasVisible = true;
    private string? _selectedBuildingId, _selectedPlotId;
    private readonly Group<string> _keys = new Group<string>();
    private string? _lastDirectionKey;
    private double _stepDurationMs = 75;
    private double _lastTimestamp;
    private double _zoom = 0.65, _targetZoom = 0.65, _lastReportedZoomPercent = 65, _lastZoomReportAt;
    private readonly Table<string, double> _zoomByMap = new Table<string, double>();
    private double _currentScale = 2;
    private double _cameraX, _cameraY, _renderCameraX, _renderCameraY;
    private double _viewportWidth, _viewportHeight, _devicePixelRatio = 1;
    private Table<string, Person> _localPlayerByMap = new Table<string, Person>();
    private readonly Table<string, Group<double>> _collisionByMap = new Table<string, Group<double>>();
    private Table<string, Person> _remotes = new Table<string, Person>();
    private readonly Table<string, Rows<ChatBubble>> _bubbles = new Table<string, Rows<ChatBubble>>();
    private readonly Table<string, Tileset> _tilesets = new Table<string, Tileset>();
    private readonly Table<string, WallSet> _wallSets = new Table<string, WallSet>();
    /// <summary>`renderedFrames` of a wall set: its frames once drawn, by the key of the set then by the frame.</summary>
    private readonly Table<string, Table<int, Surface>> _wallFrames = new Table<string, Table<int, Surface>>();
    private readonly Table<string, Texture> _textureCache = new Table<string, Texture>();
    private readonly TouchState _touch = new TouchState();
    private readonly PinchState _pinch = new PinchState();
    private readonly Table<double, Spot> _pointers = new Table<double, Spot>();
    private readonly BuildState _build = new BuildState();
    private bool _showTouchControls;
    private StaticLayer? _staticLayer;
}
