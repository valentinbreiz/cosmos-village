using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Village;

/// <summary>The village on a console: the engine of the web, with a window, a gamepad and the artist in the place of the page.</summary>
public sealed unsafe class Play : IEngineHost
{
    private const double SaidMs = 3500, FadeMs = 500, HintsMs = 9000;
    private const int LettersAtOnce = 2;

    private readonly Machine _machine;
    private readonly Scene _scene;
    private readonly Engine _engine;
    private readonly Controls _controls = new Controls();
    private string _said = "", _placed = "", _shown = "";
    private double _saidUntil, _hintsUntil;
    /// <summary>How many of its letters are there yet: a new one takes a 3DS a few milliseconds.</summary>
    private int _saidLetters;
    /// <summary>The frames to go before the second screen is looked at: not the one that has new words on the first.</summary>
    private int _panelIn;
    private bool _isNewPlace;
    /// <summary>What the player made of the sky, or null for the real one.</summary>
    private double? _hour;
    private int? _weather;

    private Play(Machine machine)
    {
        _machine = machine;
        double began = Stage.Now();
        byte[] text = File.ReadAllBytes(Path.Combine(machine.Root, "scene.json"));
        double read = Stage.Now();
        object? scene = Json.Read(text);
        double known = Stage.Now();
        _scene = Js.As<Scene>(scene);
        machine.Log($"scene: file {read - began:F0}, JSON {known - read:F0}, objects {Stage.Now() - known:F0} ms, begun at {began:F0}");
        Bases.Know(_scene.BuildCatalog);
        Items.Know(_scene.Items);
        Animals.KnowAnimals(_scene.Animals);
        Animals.LoadFauna();
        Acts.KnowWater(_scene.Maps);
        _engine = new Engine("village-canvas", this, _scene, false);
    }

    public static void Run(Machine machine)
    {
        SdlWindow.SDL_SetMainReady();
        // The back of a Vita feels the fingers that hold it
        fixed (byte* name = "SDL_VITA_ENABLE_BACK_TOUCH"u8, off = "0"u8)
        {
            SdlWindow.SDL_SetHint(name, off);
        }

        SdlWindow.Check(SdlWindow.SDL_Init(SdlWindow.InitVideo | SdlWindow.InitGamepad) != 0, "SDL");
        nint window, renderer;
        fixed (byte* title = "Cosmos Village"u8)
        {
            window = SdlWindow.SDL_CreateWindow(title, machine.Width, machine.Height, machine.WindowFlags);
            SdlWindow.Check(window != 0, "the window");
            renderer = SdlWindow.SDL_CreateRenderer(window, null);
        }

        SdlWindow.Check(renderer != 0, "the renderer");
        SdlWindow.SDL_SetRenderVSync(renderer, 1);
        int width, height;
        SdlWindow.Check(SdlWindow.SDL_GetCurrentRenderOutputSize(renderer, &width, &height) != 0, "the size of the screen");

        SdlArtist artist = new SdlArtist(renderer, Path.Combine(machine.Root, "fonts"));
        Stage.Artist = artist;
        Stage.Say = machine.Log;
        Stage.Box = new Bounds(0, 0, width, height);
        Stage.Files = name => Task.FromResult<byte[]?>(Read(Path.Combine(machine.Root, name.Split('?')[0])));
        Stage.Open();
        machine.Log($"screen {width} x {height}, {Marshal.PtrToStringUTF8((nint)SdlWindow.SDL_GetRendererName(renderer))}");

        Play play = new Play(machine);
        // What it asked for, the atlas first, comes before the first picture
        for (int i = 0; i < 4; i++)
        {
            Stage.Turn();
        }

        play.Zoom();
        play._placed = play.PlaceName(play._scene.StartingMapId);
        play.Say(play._placed);
        play.ReadTrial();
        play._engine.KnowBlocked();
        play._isNewPlace = false;
        play._hintsUntil = machine.ShowPanel == null ? Stage.Now() + HintsMs : 0;
        GC.Collect();
        machine.Log($"READY in {Stage.Now():F0} ms, {GC.GetTotalMemory(false) / 1048576} MB, {artist.TextureBytes / 1048576} MB of textures");
        play.Loop(renderer, artist);
        SdlWindow.SDL_Quit();
    }

    private static byte[]? Read(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    private void Loop(nint renderer, SdlArtist artist)
    {
        Meter meter = new Meter(_machine.Log);
        while (true)
        {
            _machine.Mark?.Invoke();
            double began = Stage.Now();
            Controls.Pressed pressed = _controls.Read();
            if ((pressed & Controls.Pressed.Leave) != 0)
            {
                return;
            }

            if (pressed != Controls.Pressed.None)
            {
                Do(pressed);
            }

            Stage.Turn();
            artist.Begin();
            Stage.Frame(began);
            Overlay(Stage.Screen.Pen(), began);
            Panel();
            if (_isNewPlace)
            {
                _isNewPlace = false;
                _engine.KnowBlocked();
                if (_machine.CollectsAtDoors)
                {
                    GC.Collect();
                }
            }

            _machine.Mark?.Invoke();
            double drawn = Stage.Now();
            artist.Show();
            double sent = Stage.Now();
            _machine.Mark?.Invoke();
            SdlWindow.SDL_RenderPresent(renderer);
            meter.Frame(began, drawn, sent, Stage.Now(), artist);
        }
    }

    // --- the buttons ---

    private void Do(Controls.Pressed pressed)
    {
        if ((pressed & Controls.Pressed.Closer) != 0)
        {
            _engine.ZoomIn();
        }

        if ((pressed & Controls.Pressed.Further) != 0)
        {
            _engine.ZoomOut();
        }

        if ((pressed & (Controls.Pressed.Weather | Controls.Pressed.Earlier | Controls.Pressed.Later | Controls.Pressed.RealSky)) == 0)
        {
            return;
        }

        SkyState sky = Sky.Now();
        if ((pressed & Controls.Pressed.RealSky) != 0)
        {
            _hour = null;
            _weather = null;
        }

        if ((pressed & Controls.Pressed.Weather) != 0)
        {
            _weather = ((_weather ?? (sky.Storm > 0 ? 2 : sky.Rain > 0 ? 1 : 0)) + 1) % 3;
        }

        double turn = ((pressed & Controls.Pressed.Later) != 0 ? 1 : 0) - ((pressed & Controls.Pressed.Earlier) != 0 ? 1 : 0);
        if (turn != 0)
        {
            _hour = (Math.Floor(_hour ?? sky.Hour) + turn + 24) % 24;
        }

        Pretend();
        Say(_hour == null && _weather == null ? "The real sky" : (_weather switch { null => "", 0 => "Fair, ", 1 => "Rain, ", _ => "Storm, " }) + Js.Text(Math.Floor(_hour ?? sky.Hour)) + " h");
    }

    private void Pretend() => Sky.Pretend(_hour == null && _weather == null ? null : new SkyTrial { Hour = _hour, Weather = _weather });

    // --- what is written over the village ---

    private void Say(string text)
    {
        _said = text;
        _saidLetters = 0;
        _panelIn = text.Length / LettersAtOnce + 2;
        _saidUntil = Stage.Now() + SaidMs;
    }

    private void Overlay(Canvas pen, double now)
    {
        if (now >= _saidUntil && now >= _hintsUntil)
        {
            return;
        }

        // Of the size they have on a Vita, or as small as can be read
        double size = Math.Clamp(Stage.Box.Height / 544, 0.6, 1);
        pen.Save();
        pen.TextAlign = "center";
        pen.TextBaseline = "middle";
        pen.LineJoin = "round";
        if (now < _saidUntil)
        {
            _saidLetters = Math.Min(_said.Length, _saidLetters + LettersAtOnce);
            Write(pen, _said, _saidLetters, "600 " + Js.Text(Math.Round(30 * size)) + "px sans-serif", 64 * size, (_saidUntil - now) / FadeMs);
        }

        if (now < _hintsUntil)
        {
            Write(pen, _machine.Hints, _machine.Hints.Length, "18px sans-serif", Stage.Box.Height - 34, (_hintsUntil - now) / FadeMs);
        }

        pen.Restore();
    }

    /// <summary>The second screen, drawn again when something on it changed.</summary>
    private void Panel()
    {
        if (_machine.ShowPanel == null || _panelIn-- > 0)
        {
            return;
        }

        SkyState sky = Sky.Now();
        string weather = sky.Storm > 0.3 ? "Storm" : sky.Rain > 0.3 ? "Rain" : "Fair";
        string line = weather + ", " + Js.Text(Math.Floor(sky.Hour)) + " h" + (_hour == null && _weather == null ? "" : "  (not the real sky)");
        if (_placed + line == _shown)
        {
            return;
        }

        _shown = _placed + line;
        Surface panel = new Surface(_machine.PanelWidth, _machine.PanelHeight);
        Canvas pen = panel.Pen();
        pen.FillStyle = "#1b1e2b";
        pen.FillRect(0, 0, panel.Width, panel.Height);
        pen.TextBaseline = "middle";
        pen.FillStyle = "#ffffff";
        pen.Font = "600 20px sans-serif";
        pen.FillText(_placed, 18, 28);
        pen.FillStyle = "#aab2d0";
        pen.Font = "14px sans-serif";
        pen.FillText(line, 18, 54);
        string[] hints = _machine.Hints.Split('\n');
        for (int i = 0; i < hints.Length; i++)
        {
            string[] halves = hints[i].Split(": ");
            double y = 92 + (i * 20);
            pen.FillStyle = "#ffd58a";
            pen.FillText(halves[0], 18, y);
            pen.FillStyle = "#dfe3f3";
            pen.FillText(halves[^1], 160, y);
        }

        _machine.ShowPanel(pen.GetImageData(0, 0, panel.Width, panel.Height).Data.Data);
        panel.Width = 0;
    }

    private void Zoom()
    {
        if (_machine.Zoom > 0)
        {
            _engine.ZoomTo(_machine.Zoom);
        }
    }

    /// <summary>The first letters of a text, where they are once all are there.</summary>
    private static void Write(Canvas pen, string text, int letters, string font, double y, double alpha)
    {
        pen.GlobalAlpha = Math.Min(1, alpha);
        pen.Font = font;
        pen.LineWidth = 5;
        pen.StrokeStyle = "rgba(20, 22, 34, 0.85)";
        double x = Stage.Box.Width / 2;
        if (letters < text.Length)
        {
            x -= pen.MeasureText(text).Width / 2;
            pen.TextAlign = "left";
            text = text.Substring(0, letters);
        }

        pen.StrokeText(text, x, y);
        pen.FillStyle = "#ffffff";
        pen.FillText(text, x, y);
        pen.TextAlign = "center";
    }

    private string PlaceName(string mapId) => _scene.Maps.Find(map => map.Id == mapId)?.Name ?? "";

    // --- a trial ---

    /// <summary>For trials: a file with "MAP X Y HOUR WEATHER ZOOM" (0 fair, 1 rain, 2 storm).</summary>
    private void ReadTrial()
    {
        if (_machine.TrialPath == "" || !File.Exists(_machine.TrialPath))
        {
            return;
        }

        string[] words = File.ReadAllText(_machine.TrialPath).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length < 6)
        {
            return;
        }

        double Number(int at) => double.Parse(words[at], CultureInfo.InvariantCulture);
        _engine.SetMap(words[0]);
        _engine.Put(Number(1), Number(2));
        _hour = Number(3);
        _weather = (int)Number(4);
        Pretend();
        _engine.ZoomTo(Number(5));
    }

    // --- what the engine says ---

    public void OnZoomChanged(double percent) { }

    public bool OnMapChanged(string mapId, double x, double y)
    {
        _placed = PlaceName(mapId);
        _isNewPlace = true;
        Say(_placed);
        Zoom();
        _controls.PressAgain();
        return true;
    }

    public void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId) { }
    public void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size) { }
    public void OnBuildingSelected(string? buildingId, string mapId) { }
    public void OnPlotSelected(string? plotId, string mapId) { }
    public Task OnBuildTileSelected(double x, double y, string? objectId) => Task.CompletedTask;
    public Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key) => Task.CompletedTask;
    public Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key) => Task.CompletedTask;
}
