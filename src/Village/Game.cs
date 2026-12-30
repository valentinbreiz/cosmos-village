using System.Globalization;

namespace Village;

/// <summary>The village on a console: a picture of the screen is a light, a scene, the light laid over it, then what shines by itself.</summary>
internal sealed unsafe class Game
{
    private const int Tile = World.Tile;
    private const int Sheet = 128;
    private const int FieldWidth = 640, FieldHeight = 480;
    private const int GlowSize = 128;
    private const int LineHeight = 15;
    private const int White = 0, Token = 1, Puddles = 4, RainSheets = 16, Disc = 24;
    private const int HitPictures = 32;
    private const int Embers = 256;
    private const int Fireflies = 22;
    private const int GustLines = 9;
    private const float DeadZone = 9000;

    private static readonly (float Red, float Green, float Blue)[] s_leaves =
    [
        (143, 209, 79), (92, 184, 60), (185, 222, 90), (116, 194, 71), (232, 173, 63), (217, 121, 58), (128, 88, 58),
    ];

    // Pace and strength of the four sheets of rain: gentle near and far, hard near and far
    private static readonly (float Pace, float Lean, float Alpha)[] s_rain = [(330, 0.2f, 0.6f), (240, 0.2f, 0.36f), (460, 0.62f, 0.62f), (350, 0.62f, 0.4f)];

    private struct Ember
    {
        public float X, Y, SpeedX, SpeedY, Age, Life;
    }

    private struct PaneHours
    {
        public float Until, Rises;
        public bool Dark;
    }

    private readonly nint _renderer, _light, _glow, _halo, _panel;
    private readonly World _world;
    private readonly Player _player;
    private readonly Batch _batch;
    private readonly Sky _sky = new();
    private readonly int _zoom, _width, _height, _wide, _high;
    private readonly PaneHours[] _paneHours;
    private readonly bool[] _paneLit;
    private readonly (int Phase, int X, int Y)[] _hits = new (int, int, int)[150];
    private readonly Ember[] _embers = new Ember[Embers];
    private readonly char[] _text = new char[128];
    private Random _random = new(1);

    private nint _gamepad;
    private double? _hour = 21.4;
    private Weather? _weather = Weather.Fair;
    private bool _lantern = true, _running = true;
    private int _held;
    private int _nextEmber;
    private double _seconds, _skyAt = double.MinValue;
    private float _left, _top;
    private float _shine;

    private readonly Machine _machine;
    private readonly Meter _meter;

    private Game(Machine machine)
    {
        _machine = machine;
        _meter = new Meter(machine.Log);
        fixed (byte* title = "Village"u8)
        {
            nint window = Sdl.SDL_CreateWindow(title, machine.Width, machine.Height, machine.WindowFlags);
            Sdl.Check(window != 0, "the window");
            _renderer = Sdl.SDL_CreateRenderer(window, null);
        }

        Sdl.Check(_renderer != 0, "the renderer");
        Sdl.SDL_SetRenderVSync(_renderer, 1);
        int width, height;
        Sdl.Check(Sdl.SDL_GetCurrentRenderOutputSize(_renderer, &width, &height) != 0, "the size of the screen");
        (_zoom, _width, _height) = (machine.Zoom, width, height);
        _wide = (width / _zoom) + 2;
        _high = (height / _zoom) + 2;
        _world = World.Load(machine, _renderer);
        _player = new Player(_world);
        _batch = new Batch(_renderer);
        _light = Sdl.SDL_CreateTexture(_renderer, Sdl.PixelsRgba, Sdl.AccessTarget, _wide, _high);
        Sdl.Check(_light != 0, "the light");
        Sdl.SDL_SetTextureScaleMode(_light, Sdl.ScaleNearest);
        _glow = MakeGlow(1);
        _halo = MakeGlow(2.4f);
        _panel = machine.OpenPanel?.Invoke() ?? 0;

        _paneLit = new bool[_world.Panes.Length];
        _paneHours = new PaneHours[_world.Panes.Length];
        for (int n = 0; n < _paneHours.Length; n++)
        {
            int seed = (int)_world.Panes[n].Seed;
            _paneHours[n] = new PaneHours { Until = 22 + ((float)Sky.Chance(seed, 30) * 6.5f), Rises = 5 + ((float)Sky.Chance(seed, 31) * 2), Dark = Sky.Chance(seed, 32) < 0.15 };
        }

        for (int n = 0; n < _hits.Length; n++)
        {
            _hits[n] = ((int)(Sky.Chance(n, 10) * HitPictures), (int)(Sky.Chance(n, 11) * Sheet), (int)(Sky.Chance(n, 12) * Sheet));
        }
    }

    public static void Run(Machine machine)
    {
        Sdl.SDL_SetMainReady();
        Sdl.Check(Sdl.SDL_Init(Sdl.InitVideo | Sdl.InitGamepad) != 0, "SDL");
        Game game = new(machine);
        game.ReadStart(machine.StartPath);
        machine.Log($"READY {game._width} x {game._height}, {game._world.Pieces.Length} pieces, {game._world.Pages.Length} pages");
        GC.Collect();
        game._meter.Start();
        ulong before = Sdl.SDL_GetTicksNS();
        while (game._running)
        {
            ulong now = Sdl.SDL_GetTicksNS();
            float ms = Math.Min(100, (now - before) / 1e6f);
            before = now;
            game.Update(ms);
            game.Draw();
            game._meter.Picture(now, Sdl.SDL_GetTicksNS(), game._batch.Quads, game._batch.Calls);
            Sdl.SDL_RenderPresent(game._renderer);
        }

        Sdl.SDL_Quit();
    }

    /// <summary>For trials: a file that says where one starts, at what hour and in which weather (0 fair, 1 rain, 2 storm).</summary>
    private void ReadStart(string path)
    {
        if (!File.Exists(path))
        {
            return;
        }

        string[] words = File.ReadAllText(path).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (words.Length < 4)
        {
            return;
        }

        _player.Put(float.Parse(words[0], CultureInfo.InvariantCulture), float.Parse(words[1], CultureInfo.InvariantCulture));
        _hour = double.Parse(words[2], CultureInfo.InvariantCulture);
        _weather = (Weather)int.Parse(words[3], CultureInfo.InvariantCulture);
    }

    /// <summary>A round light: white in the middle, nothing at the edge. The softer, the sooner it fades.</summary>
    private nint MakeGlow(float softness)
    {
        uint[] pixels = new uint[GlowSize * GlowSize];
        const float middle = (GlowSize - 1) / 2f;
        for (int n = 0; n < pixels.Length; n++)
        {
            float x = (n % GlowSize - middle) / (middle - 1), y = (n / GlowSize - middle) / (middle - 1);
            float alpha = MathF.Pow(1 - MathF.Pow(MathF.Min(1, MathF.Sqrt((x * x) + (y * y))), 1 / 1.15f), softness);
            pixels[n] = 0xFFFFFF | ((uint)((alpha * 255) + 0.5f) << 24);
        }

        nint texture = World.MakeTexture(_renderer, GlowSize, Sdl.ScaleLinear);
        fixed (uint* data = pixels)
        {
            Sdl.Check(Sdl.SDL_UpdateTexture(texture, null, data, GlowSize * 4) != 0, "the glow");
        }

        return texture;
    }

    // --- what one does ---

    private void Update(float ms)
    {
        SdlEvent next;
        while (Sdl.SDL_PollEvent(&next) != 0)
        {
            if (next.Type == Sdl.EventQuit)
            {
                _running = false;
            }
            else if (next.Type == Sdl.EventGamepadAdded && _gamepad == 0)
            {
                _gamepad = Sdl.SDL_OpenGamepad(next.Which);
                _machine.Log($"PAD {_gamepad != 0}");
            }
        }

        _seconds += ms / 1000;
        int across = 0, down = 0, buttons = 0;
        if (_gamepad != 0)
        {
            for (int n = 0; n <= Pad.Right; n++)
            {
                buttons |= Sdl.SDL_GetGamepadButton(_gamepad, n) << n;
            }

            across = (Is(buttons, Pad.Right) ? 1 : 0) - (Is(buttons, Pad.Left) ? 1 : 0);
            down = (Is(buttons, Pad.Down) ? 1 : 0) - (Is(buttons, Pad.Up) ? 1 : 0);
            float x = Sdl.SDL_GetGamepadAxis(_gamepad, Pad.AxisX), y = Sdl.SDL_GetGamepadAxis(_gamepad, Pad.AxisY);
            if ((x * x) + (y * y) > DeadZone * DeadZone)
            {
                // The nearest of eight ways: a side counts when it is over sin(22.5 degrees) of the whole
                float least = MathF.Sqrt((x * x) + (y * y)) * 0.3827f;
                across = x > least ? 1 : x < -least ? -1 : 0;
                down = y > least ? 1 : y < -least ? -1 : 0;
            }
        }

        int pressed = buttons & ~_held;
        _held = buttons;
        if (Is(pressed, Pad.Start))
        {
            _running = false;
        }

        if (Is(pressed, Pad.West))
        {
            _lantern = !_lantern;
        }

        if (Is(pressed, Pad.North))
        {
            _weather = (Weather)(((int)(_weather ?? Weather.Storm) + 1) % 3);
            _skyAt = double.MinValue;
        }

        if (Is(pressed, Pad.Back))
        {
            _hour = null;
            _weather = null;
            _skyAt = double.MinValue;
        }

        int turn = (Is(buttons, Pad.RightShoulder) ? 1 : 0) - (Is(buttons, Pad.LeftShoulder) ? 1 : 0);
        if (turn != 0)
        {
            _hour = ((_hour ?? _sky.Hour) + (turn * ms * 0.0025) + 24) % 24;
            _skyAt = double.MinValue;
        }

        double unix = (DateTime.UtcNow - DateTime.UnixEpoch).TotalMilliseconds;
        if (Math.Abs(unix - _skyAt) > (_sky.Storm > 0 ? 0 : 100))
        {
            _skyAt = unix;
            _sky.At(unix, _hour, _weather);
        }

        _player.Update(ms, across, down, Is(buttons, Pad.South));
        // The camera goes by whole pixels of the screen, and stays on the map
        _left = Math.Clamp(((_player.X + 0.5f) * Tile) - (_width / 2f / _zoom), 0, (_world.Width * Tile) - (_width / (float)_zoom));
        _top = Math.Clamp(((_player.Y + 0.5f) * Tile) - (_height / 2f / _zoom), 0, (_world.Height * Tile) - (_height / (float)_zoom));
        _left = MathF.Round(_left * _zoom) / _zoom;
        _top = MathF.Round(_top * _zoom) / _zoom;
        _shine = Math.Clamp(((float)_sky.Dark - 0.12f) / 0.4f, 0, 1);
        for (int n = 0; n < _paneLit.Length; n++)
        {
            _paneLit[n] = IsLit(n);
        }

        MoveEmbers(ms / 1000);
    }

    private static bool Is(int buttons, int button) => (buttons & (1 << button)) != 0;

    /// <summary>Whether somebody has the light on behind a window at that hour: weather.js, awake.</summary>
    private bool IsLit(int number)
    {
        if (_sky.Dark < 0.22)
        {
            return false;
        }

        if (_world.Panes[number].Flags != 0)
        {
            return true;
        }

        ref readonly PaneHours pane = ref _paneHours[number];
        double hour = _sky.Hour;
        return !pane.Dark && (hour > 12 ? hour < pane.Until : hour + 24 < pane.Until || hour > pane.Rises);
    }

    private void MoveEmbers(float seconds)
    {
        float wind = (float)(_sky.Side * _sky.Push) * 9;
        for (int n = 0; n < _embers.Length; n++)
        {
            ref Ember ember = ref _embers[n];
            if (ember.Age >= ember.Life)
            {
                continue;
            }

            ember.Age += seconds;
            ember.X += (ember.SpeedX + wind) * seconds;
            ember.Y += ember.SpeedY * seconds;
        }

        foreach (ref readonly Lamp lamp in _world.Lamps.AsSpan())
        {
            // Rain puts the embers out
            if (!lamp.Flickers || _sky.Rain + _sky.Storm > 0.5 || !IsNear(lamp.X, lamp.Y, 16) || _random.NextSingle() > seconds * 9)
            {
                continue;
            }

            _embers[_nextEmber] = new Ember
            {
                X = lamp.X + (_random.NextSingle() * 8) - 4, Y = lamp.Y, SpeedX = (_random.NextSingle() * 8) - 4,
                SpeedY = -14 - (_random.NextSingle() * 16), Life = 0.8f + (_random.NextSingle() * 1.2f),
            };
            _nextEmber = (_nextEmber + 1) % Embers;
        }
    }

    private bool IsNear(float x, float y, float reach) => x > _left - reach && y > _top - reach && x < _left + _wide + reach && y < _top + _high + reach;

    // --- the picture ---

    private void Draw()
    {
        _batch.Begin();
        bool dark = _sky.Dark > 0.004 || _sky.Flash > 0;
        // The light first: a Vita draws its screen in one pass that way
        if (dark)
        {
            DrawLight();
        }

        DrawGround();
        DrawWet();
        DrawStanding();
        if (dark)
        {
            _batch.Use(_light, _wide, _high, Sdl.BlendMultiply);
            float left = MathF.Floor(_left), top = MathF.Floor(_top);
            _batch.Add(0, 0, _wide, _high, (left - _left) * _zoom, (top - _top) * _zoom, _wide * _zoom, _high * _zoom);
        }

        DrawGlows();
        DrawCarried();
        DrawRain();
        DrawWords();
        _batch.Flush();
    }

    /// <summary>The light in a picture of its own, a pixel of the artwork each: what the hour leaves, and what the lamps add.</summary>
    private void DrawLight()
    {
        _batch.Flush();
        Sdl.SDL_SetRenderTarget(_renderer, _light);
        double flash = Math.Min(1, _sky.Flash);
        Sdl.SDL_SetRenderDrawColor(_renderer, Level(_sky.Red, flash), Level(_sky.Green, flash), Level(_sky.Blue, flash), 255);
        Sdl.SDL_RenderClear(_renderer);
        float left = MathF.Floor(_left), top = MathF.Floor(_top);
        if (_shine > 0)
        {
            _batch.Use(_glow, GlowSize, GlowSize, Sdl.BlendAdd);
            foreach (ref readonly Lamp lamp in _world.Lamps.AsSpan())
            {
                Shine(lamp.X - left, lamp.Y - top, lamp.Reach + Breath(in lamp), _world.Colours[lamp.Colour], _shine);
            }

            for (int n = 0; n < _paneLit.Length; n++)
            {
                if (_paneLit[n])
                {
                    ref readonly Pane pane = ref _world.Panes[n];
                    Shine(pane.X + (pane.Width / 2f) - left, pane.Y + (pane.Height / 2f) + 4 - top, 30, _world.Colours[pane.Colour], 0.62f * _shine);
                }
            }

            float x = ((_player.X + 0.5f) * Tile) - left, y = (_player.Y * Tile) - top;
            if (_lantern)
            {
                Shine(x, y + 8, 66 + (float)Math.Sin(_seconds * 5.3), (1, 0.81f, 0.54f), 0.62f * _shine);
            }

            Shine(x, y + 8, 22, (0.24f, 0.24f, 0.2f), _shine);
            // The glass itself, and the member, are as bright as by day
            for (int n = 0; n < _paneLit.Length; n++)
            {
                ref readonly Pane pane = ref _world.Panes[n];
                if (_paneLit[n] && IsNear(pane.X, pane.Y, 32))
                {
                    Fill(pane.X - left, pane.Y - top, pane.Width, pane.Height, 1, 1, 1, _shine, Sdl.BlendAdd);
                }
            }

            ref readonly Picture disc = ref _world.Pictures[_world.Special[Disc]];
            _batch.Use(_world.Pages[disc.Page], _world.PageSize, _world.PageSize, Sdl.BlendAdd);
            _batch.Add(disc.X, disc.Y, disc.Width, disc.Height, MathF.Round(x) - 6, MathF.Round(y) - 1, disc.Width, disc.Height, 0.48f, 0.43f, 0.24f, _shine);
        }

        _batch.Flush();
        Sdl.SDL_SetRenderTarget(_renderer, 0);
    }

    private static byte Level(double light, double flash) => (byte)Math.Max(light, 238 * flash);

    /// <summary>A fire breathes, by whole pixels and never as a flash.</summary>
    private float Breath(in Lamp lamp)
        => lamp.Flickers ? MathF.Round((float)((2 * Math.Sin((_seconds * 5.88) + lamp.TileX)) + (1.5 * Math.Sin((_seconds * 13.7) + lamp.TileY)))) : 0;

    private void Shine(float x, float y, float reach, (float Red, float Green, float Blue) colour, float much)
    {
        if (x < -reach || y < -reach || x > _wide + reach || y > _high + reach)
        {
            return;
        }

        float down = reach * 0.82f;
        _batch.Add(0, 0, GlowSize, GlowSize, x - reach, y - down, reach * 2, down * 2, colour.Red, colour.Green, colour.Blue, much);
    }

    private void DrawGround()
    {
        const int size = World.Chunk;
        for (int row = (int)_top / size; row <= (int)(_top + _high) / size && row < _world.GroundRows; row++)
        {
            for (int column = (int)_left / size; column <= (int)(_left + _wide) / size && column < _world.GroundColumns; column++)
            {
                _batch.Use(_world.Ground[(row * _world.GroundColumns) + column], size, size, Sdl.BlendNone);
                _batch.Add(0, 0, size, size, ((column * size) - _left) * _zoom, ((row * size) - _top) * _zoom, size * _zoom, size * _zoom);
            }
        }
    }

    /// <summary>A picture whose corner is at (x, y) of the map, in pixels of the artwork.</summary>
    private void DrawPicture(int number, float x, float y, float alpha = 1)
    {
        ref readonly Picture picture = ref _world.Pictures[number];
        x += picture.OffsetX - _left;
        y += picture.OffsetY - _top;
        if (x >= _wide || y >= _high || x + picture.Width <= 0 || y + picture.Height <= 0)
        {
            return;
        }

        _batch.Use(_world.Pages[picture.Page], _world.PageSize, _world.PageSize, Sdl.BlendOver);
        _batch.Add(picture.X, picture.Y, picture.Width, picture.Height, x * _zoom, y * _zoom, picture.Width * _zoom, picture.Height * _zoom, 1, 1, 1, alpha);
    }

    /// <summary>A plain rectangle, in the units of what is drawn on.</summary>
    private void Fill(float x, float y, float width, float height, float red, float green, float blue, float alpha, uint blend = Sdl.BlendOver)
    {
        ref readonly Picture white = ref _world.Pictures[_world.Special[White]];
        _batch.Use(_world.Pages[white.Page], _world.PageSize, _world.PageSize, blend);
        _batch.Add(white.X + 1, white.Y + 1, 2, 2, x, y, width, height, red, green, blue, alpha);
    }

    /// <summary>A few pixels of the artwork, from the corner of the view.</summary>
    private void Dot(float x, float y, int width, int height, (float Red, float Green, float Blue) colour, float alpha = 1)
        => Fill((x + MathF.Floor(_left) - _left) * _zoom, (y + MathF.Floor(_top) - _top) * _zoom, width * _zoom, height * _zoom, colour.Red, colour.Green, colour.Blue, alpha);

    private static float InTurn(float value, float size) => value - (MathF.Floor(value / size) * size);

    /// <summary>The puddles, and the drops that hit the ground.</summary>
    private void DrawWet()
    {
        float falls = (float)Math.Min(1, _sky.Rain + _sky.Storm);
        if (_sky.Wet < 0.02 && falls == 0)
        {
            return;
        }

        foreach (ref readonly Hollow hollow in _world.Hollows.AsSpan())
        {
            int size = Math.Min(2, (int)MathF.Floor(((float)_sky.Wet - hollow.At) / 0.08f));
            if (size >= 0)
            {
                DrawPicture(_world.Special[Puddles + (hollow.Shape * 3) + size], hollow.X, hollow.Y);
            }
        }

        if (falls == 0)
        {
            return;
        }

        int picture = (int)(_seconds * 1000 / 85) % HitPictures;
        float much = (float)Math.Min(1, (0.6 * _sky.Rain) + _sky.Storm), left = MathF.Floor(_left), top = MathF.Floor(_top);
        (float, float, float) drop = (0.89f, 0.94f, 0.98f);
        foreach ((int phase, int hitX, int hitY) in _hits)
        {
            int age = (picture - phase + HitPictures) % HitPictures;
            if (age > 3)
            {
                continue;
            }

            for (float y = InTurn(hitY - top, Sheet); y < _high; y += Sheet)
            {
                for (float x = InTurn(hitX - left, Sheet); x < _wide; x += Sheet)
                {
                    switch (age)
                    {
                        case 0:
                            Dot(x, y, 1, 1, drop, 0.9f * much);
                            break;
                        case 1:
                            Dot(x - 1, y - 1, 1, 1, drop, 0.8f * much);
                            Dot(x + 1, y - 1, 1, 1, drop, 0.8f * much);
                            Dot(x, y, 1, 1, drop, 0.8f * much);
                            break;
                        case 2:
                            Dot(x - 2, y - 1, 1, 1, drop, 0.5f * much);
                            Dot(x + 2, y - 1, 1, 1, drop, 0.5f * much);
                            Dot(x - 1, y, 3, 1, drop, 0.5f * much);
                            break;
                        default:
                            Dot(x - 2, y, 1, 1, drop, 0.3f * much);
                            Dot(x + 2, y, 1, 1, drop, 0.3f * much);
                            break;
                    }
                }
            }
        }
    }

    /// <summary>What stands, from the back to the front, and the player among it.</summary>
    private void DrawStanding()
    {
        // The pieces go by depth, near the bottom of their picture. The tallest is thirteen tiles
        const float spare = 4, tallest = 14;
        Piece[] pieces = _world.Pieces;
        float from = (_top / Tile) - spare, to = ((_top + _high) / Tile) + tallest;
        int first = 0, last = pieces.Length;
        while (first < last)
        {
            int middle = (first + last) / 2;
            (first, last) = pieces[middle].Depth < from ? (middle + 1, last) : (first, middle);
        }

        int pane = 0;
        float feet = _player.Y + 1;
        bool drawn = false;
        for (int n = first; n < pieces.Length && pieces[n].Depth < to; n++)
        {
            ref readonly Piece piece = ref pieces[n];
            if (!drawn && piece.Depth > feet)
            {
                DrawPlayer();
                drawn = true;
            }

            ref readonly Kind kind = ref _world.Kinds[piece.Kind];
            int picture = kind.First;
            if (kind.Frames > 1)
            {
                picture += (int)(_seconds * 1000 / kind.FrameMs) % kind.Frames;
            }

            if (kind.SwayRows > 0 && IsNear(piece.X + 24, piece.Y + (kind.Tall / 2f), 48 + kind.Tall))
            {
                DrawLeaning(picture, in kind, in piece);
            }
            else
            {
                DrawPicture(picture, piece.X, piece.Y);
            }

            while (pane < _world.Panes.Length && _world.Panes[pane].Piece < n)
            {
                pane++;
            }

            for (; pane < _world.Panes.Length && _world.Panes[pane].Piece == n; pane++)
            {
                if (_paneLit[pane])
                {
                    DrawPicture(_world.Panes[pane].Picture, _world.Panes[pane].X, _world.Panes[pane].Y);
                }
            }
        }

        if (!drawn)
        {
            DrawPlayer();
        }
    }

    /// <summary>A plant in the wind: its foot stands and the rows above go to the side, the top one the most. wind.js, bands.</summary>
    private void DrawLeaning(int number, in Kind kind, in Piece piece)
    {
        float lean = _sky.Wind(_seconds, piece.TileX, piece.TileY);
        float push = Math.Max(0, Math.Abs(lean) - kind.Least);
        int side = lean < 0 ? -1 : 1, span = kind.SwayRows - kind.SwayTop;
        float far = Math.Min(12, MathF.Floor((push * kind.Reach * 4) + 0.5f) / 4);
        int shoved = Math.Min(3, (int)MathF.Floor((push * kind.Slide) + 0.5f));
        int from = 0;
        for (int shift = (int)MathF.Floor(far + 0.5f); shift >= 1; shift--)
        {
            int to = Math.Min(kind.SwayRows, (int)MathF.Floor(kind.SwayRows - 0.5f - ((shift - 0.5f) * span / far)) + 1);
            if (to > kind.SwayTop && to > from)
            {
                DrawBand(number, in piece, from, to, side * (shift + shoved));
                from = to;
            }
        }

        DrawBand(number, in piece, from, kind.Tall, side * shoved);
    }

    private void DrawBand(int number, in Piece piece, int from, int to, int shift)
    {
        ref readonly Picture picture = ref _world.Pictures[number];
        int first = Math.Max(from, picture.OffsetY), rows = Math.Min(to, picture.OffsetY + picture.Height) - first;
        float x = piece.X + picture.OffsetX + shift - _left, y = piece.Y + first - _top;
        if (rows <= 0 || x >= _wide || y >= _high || x + picture.Width <= 0 || y + rows <= 0)
        {
            return;
        }

        _batch.Use(_world.Pages[picture.Page], _world.PageSize, _world.PageSize, Sdl.BlendOver);
        _batch.Add(picture.X, picture.Y + first - picture.OffsetY, picture.Width, rows, x * _zoom, y * _zoom, picture.Width * _zoom, rows * _zoom);
    }

    private void DrawPlayer()
    {
        // The token is drawn for the zoom, a pixel of it for one of the screen
        ref readonly Picture token = ref _world.Pictures[_world.Special[Token + Math.Clamp(_zoom - 1, 0, 2)]];
        float x = (((_player.X + 0.5f) * Tile) - _left) * _zoom, y = (((_player.Y + 0.35f) * Tile) - _top) * _zoom;
        float left = MathF.Round(x - (token.Width / 2f)), top = MathF.Round(y - (0.36f * Tile * _zoom) - 1);
        _batch.Use(_world.Pages[token.Page], _world.PageSize, _world.PageSize, Sdl.BlendOver);
        _batch.Add(token.X, token.Y, token.Width, token.Height, left, top, token.Width, token.Height);
    }

    // --- what shines by itself, flies and falls ---

    private void DrawGlows()
    {
        if (_shine <= 0)
        {
            return;
        }

        _batch.Use(_halo, GlowSize, GlowSize, Sdl.BlendAdd);
        foreach (ref readonly Lamp lamp in _world.Lamps.AsSpan())
        {
            if (IsNear(lamp.X, lamp.Y, lamp.Reach))
            {
                Halo(lamp.X, lamp.Y, (lamp.Reach + Breath(in lamp)) * 0.8f, _world.Colours[lamp.Colour], 0.4f * _shine);
            }
        }

        float calm = _shine * (float)Math.Max(0, 1 - _sky.Rain - _sky.Storm);
        if (calm > 0)
        {
            for (int n = 0; n < Fireflies; n++)
            {
                float turn = (float)Sky.Chance(n, 90) * 6.28f, pace = 0.3f + (0.4f * (float)Sky.Chance(n, 91));
                float x = ((float)Sky.Chance(n, 92) * FieldWidth) + (22 * MathF.Sin((float)(_seconds % 1000 * pace) + turn));
                float y = ((float)Sky.Chance(n, 93) * FieldHeight) + (14 * MathF.Sin((float)(_seconds % 1000 * pace * 1.7) + (turn * 2)));
                float alight = MathF.Max(0, MathF.Sin((float)(_seconds % 1000 * (0.9 + pace)) + (turn * 3)));
                x = InTurn(x - _left, FieldWidth) + _left;
                y = InTurn(y - _top, FieldHeight) + _top;
                Halo(x, y, 9, (0.75f, 1, 0.4f), 0.55f * alight * calm);
                Halo(x, y, 2, (0.95f, 1, 0.7f), alight * calm);
            }
        }

        foreach (ref readonly Ember ember in _embers.AsSpan())
        {
            if (ember.Age < ember.Life)
            {
                float left = 1 - (ember.Age / ember.Life);
                Fill((ember.X - _left) * _zoom, (ember.Y - _top) * _zoom, _zoom, _zoom, 1, 0.35f + (0.5f * left), 0.15f * left, left, Sdl.BlendAdd);
            }
        }
    }

    private void Halo(float x, float y, float reach, (float Red, float Green, float Blue) colour, float much)
        => _batch.Add(0, 0, GlowSize, GlowSize, (x - reach - _left) * _zoom, (y - reach - _top) * _zoom, reach * 2 * _zoom, reach * 2 * _zoom, colour.Red, colour.Green, colour.Blue, much);

    /// <summary>What the wind carries: leaves that turn over as they go, and in a storm the lines of the gusts.</summary>
    private void DrawCarried()
    {
        DrawLeaves(50, 5, 34, (float)Math.Max(0, 1 - _sky.Rain - _sky.Storm));
        DrawLeaves(60, 12, 80, (float)_sky.Rain);
        DrawLeaves(70, 130, 270, (float)_sky.Storm);
        if (_sky.Storm <= 0)
        {
            return;
        }

        for (int n = 0; n < GustLines; n++)
        {
            double at = (_seconds * (520 + (160 * Sky.Chance(n, 80))) / FieldWidth) + Sky.Chance(n, 81);
            int turn = (int)at, cast = n + (turn * 31);
            float x = InTurn((float)((_sky.Fall * at % 1 * FieldWidth) - (_left % FieldWidth)), FieldWidth);
            float y = InTurn((float)(Sky.Chance(cast, 82) * FieldHeight) - _top, FieldHeight);
            float alpha = 0.42f * (float)(_sky.Storm * Math.Sin((at - turn) * Math.PI));
            int size = 26 + (int)(20 * Sky.Chance(cast, 83));
            for (int part = 0; part < size; part += 4)
            {
                Dot(MathF.Floor(x) + part, MathF.Floor(y) + MathF.Round(MathF.Sin(((x + part + _left) * 0.07f) + n) * 2.5f), 4, 1, (0.92f, 0.95f, 0.98f), alpha);
            }
        }
    }

    private void DrawLeaves(int salt, int many, float pace, float much)
    {
        int way = _sky.Side < 0 ? -1 : 1;
        int count = (int)MathF.Round(many * much * (float)Math.Abs(_sky.Side));
        for (int n = 0; n < count; n++)
        {
            double swift = 0.7 + (0.6 * Sky.Chance(n, salt)), turn = Sky.Chance(n, salt + 1) * 6.28;
            double wideX = (Sky.Chance(n, salt + 2) * FieldWidth) + (way * pace * swift * _seconds);
            double wideY = (Sky.Chance(n, salt + 3) * FieldHeight) + (pace * 0.16 * swift * _seconds) + (Math.Sin((_seconds * (1.4 + (pace / 90)) * swift) + turn) * (5 + (pace / 40)));
            float x = MathF.Floor(InTurn((float)((wideX - _left) % FieldWidth), FieldWidth)), y = MathF.Floor(InTurn((float)((wideY - _top) % FieldHeight), FieldHeight));
            if (x > _wide || y > _high)
            {
                continue;
            }

            int turned = (int)((_seconds * (2 + (pace / 28)) * swift) + turn) & 3;
            bool twig = salt == 70 && n % 9 == 0;
            (float red, float green, float blue) = s_leaves[twig ? 6 : (int)(Sky.Chance(n, salt + 4) * 6)];
            // Less dark at night than what they fly over, or none would be seen
            (float, float, float) shaded = (red / 255 * (0.4f + (0.6f * (float)_sky.Red / 255)), green / 255 * (0.4f + (0.6f * (float)_sky.Green / 255)), blue / 255 * (0.4f + (0.6f * (float)_sky.Blue / 255)));
            if (twig)
            {
                Dot(x, y, 5, 1, shaded);
                Dot(x + ((turned & 1) != 0 ? 1 : 3), y + ((turned & 2) != 0 ? 1 : -1), 1, 1, shaded);
            }
            else if (turned == 0)
            {
                Dot(x, y, 3, 1, shaded);
                Dot(x + 1, y + 1, 3, 1, shaded);
            }
            else if (turned == 1)
            {
                Dot(x, y, 2, 3, shaded);
            }
            else if (turned == 2)
            {
                Dot(x, y + 1, 2, 2, shaded);
                Dot(x + 2, y, 1, 2, shaded);
            }
            else
            {
                Dot(x, y + 1, 4, 1, shaded);
            }
        }
    }

    private void DrawRain()
    {
        float seen = 0.5f + (0.5f * (float)_sky.Green / 255), left = MathF.Floor(_left), top = MathF.Floor(_top);
        for (int layer = 0; layer < s_rain.Length; layer++)
        {
            float much = (float)(layer < 2 ? _sky.Rain : _sky.Storm);
            if (much <= 0)
            {
                continue;
            }

            (float pace, float lean, float alpha) = s_rain[layer];
            double down = _seconds * pace;
            float startX = InTurn((float)(Math.Floor(down * lean * _sky.Fall) % Sheet) - (left % Sheet), Sheet) - Sheet;
            float startY = InTurn((float)(Math.Floor(down) % Sheet) - (top % Sheet), Sheet) - Sheet;
            int picture = _world.Special[RainSheets + (layer * 2) + (_sky.Fall > 0 ? 1 : 0)];
            for (float y = startY; y < _high; y += Sheet)
            {
                for (float x = startX; x < _wide; x += Sheet)
                {
                    DrawPicture(picture, x + left, y + top, much * alpha * seen);
                }
            }
        }

        if (_sky.Flash > 0)
        {
            Fill(0, 0, _width, _height, 1, 1, 1, 0.16f * (float)_sky.Flash, Sdl.BlendAdd);
        }
    }

    // --- the words ---

    private void DrawWords()
    {
        const int size = 2, left = 14;
        const string name = "Guest";
        int wide = 0;
        foreach (char letter in name)
        {
            wide += _world.GlyphOf(letter).Advance;
        }

        Say(name, MathF.Round((((_player.X + 0.5f) * Tile) - _left) * _zoom) - (wide / 2), MathF.Round((((_player.Y + 0.75f) * Tile) - _top) * _zoom), 1);
        (string gap, int help, int credit) = ("  ", _height - 38, _height - 20);
        if (_panel != 0)
        {
            // A screen of their own, with less width: they go to the line
            (gap, help, credit) = ("\n", 118, 218);
            _batch.Flush();
            Sdl.SDL_SetRenderTarget(_renderer, _panel);
            Sdl.SDL_SetRenderDrawColor(_renderer, 22, 27, 38, 255);
            Sdl.SDL_RenderClear(_renderer);
        }

        int minutes = (int)(_sky.Hour * 60);
        ReadOnlySpan<char> weather = _sky.Storm > 0.5 ? "storm" : _sky.Rain > 0.5 ? "rain" : "fair";
        _text.AsSpan().TryWrite(CultureInfo.InvariantCulture, $"{minutes / 60:00}:{minutes % 60:00}  {weather}{(_hour is null ? "" : "  (held)")}", out int length);
        Say("Village Commons", left, 10, size);
        Say(_text.AsSpan(0, length), left, 36, size);
        _text.AsSpan().TryWrite(CultureInfo.InvariantCulture,
            $"cpu {_meter.Average / 10}.{_meter.Average % 10} ms  worst {_meter.Worst / 10}.{_meter.Worst % 10}  picture {_meter.Interval / 10}.{_meter.Interval % 10}{gap}quads {_meter.Quads}  calls {_meter.Calls}{gap}GC {_meter.Collections}  {_meter.Allocated} B", out length);
        if (_machine.GpuTime is not null)
        {
            int gpu = _machine.GpuTime();
            _text.AsSpan(length).TryWrite(CultureInfo.InvariantCulture, $"  gpu {gpu / 10}.{gpu % 10} ms", out int more);
            length += more;
        }

        Say(_text.AsSpan(0, length), left, 64, 1);
        Say(_machine.Help, left, help, 1);
        Say("Art by LimeZu, limezu.itch.io", left, credit, 1);
        if (_panel != 0)
        {
            _batch.Flush();
            Sdl.SDL_SetRenderTarget(_renderer, 0);
        }
    }

    private void Say(ReadOnlySpan<char> words, float x, float y, int size)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            float start = pass == 0 ? x + size : x, at = start, down = pass == 0 ? y + size : y, light = pass;
            foreach (char letter in words)
            {
                if (letter == '\n')
                {
                    at = start;
                    down += LineHeight * size;
                    continue;
                }

                ref readonly Glyph glyph = ref _world.GlyphOf(letter);
                ref readonly Picture picture = ref _world.Pictures[glyph.Picture];
                if (letter != ' ')
                {
                    _batch.Use(_world.Pages[picture.Page], _world.PageSize, _world.PageSize, Sdl.BlendOver);
                    _batch.Add(picture.X, picture.Y, picture.Width, picture.Height, at + (picture.OffsetX * size), down + (picture.OffsetY * size),
                        picture.Width * size, picture.Height * size, light, light, light, pass == 0 ? 0.75f : 1);
                }

                at += glyph.Advance * size;
            }
        }
    }
}

/// <summary>What a picture of the screen costs, over the last hundred and twenty, in tenths of a millisecond.</summary>
internal sealed class Meter(Action<string> log)
{
    private const int Window = 120;
    private const int WindowsToLog = 5;

    private ulong _sum, _worst, _longest, _before;
    private int _pictures, _windows, _quads, _calls;
    private long _allocated;
    private int _collections;

    public int Average, Worst, Interval, Quads, Calls, Collections;
    public long Allocated;

    public void Start()
    {
        _allocated = GC.GetAllocatedBytesForCurrentThread();
        _collections = GC.CollectionCount(0);
    }

    /// <summary>A picture began at that moment and was ready for the screen at the other.</summary>
    public void Picture(ulong from, ulong to, int quads, int calls)
    {
        ulong took = to - from;
        _sum += took;
        _worst = Math.Max(_worst, took);
        _longest = _before == 0 ? 0 : Math.Max(_longest, from - _before);
        _before = from;
        _quads = Math.Max(_quads, quads);
        _calls = Math.Max(_calls, calls);
        if (++_pictures < Window)
        {
            return;
        }

        Average = (int)(_sum / Window / 100_000);
        Worst = (int)(_worst / 100_000);
        Interval = (int)(_longest / 100_000);
        (Quads, Calls) = (_quads, _calls);
        Allocated = GC.GetAllocatedBytesForCurrentThread() - _allocated;
        Collections = GC.CollectionCount(0) - _collections;
        (_sum, _worst, _longest, _pictures, _quads, _calls) = (0, 0, 0, 0, 0, 0);
        if (++_windows % WindowsToLog == 0)
        {
            log($"METER cpu {Average / 10}.{Average % 10} worst {Worst / 10}.{Worst % 10} interval {Interval / 10}.{Interval % 10} quads {Quads} calls {Calls} gc {Collections} allocated {Allocated}");
            // The line above is the only thing here that allocates
            _allocated = GC.GetAllocatedBytesForCurrentThread() - Allocated;
            _before = 0;
        }
    }
}
