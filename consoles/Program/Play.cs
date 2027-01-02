using System;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// The village on a console: the game that is the same everywhere (Game), with a
/// window, a gamepad and the artist in the place of the page. What is written over
/// it is Banner's, the second screen SidePanel's, the sky one asks for SkyDial's.
/// </summary>
public sealed unsafe class Play
{
    private readonly Machine _machine;
    private readonly Game _game;
    private readonly Controls _controls = new Controls();
    private readonly SkyDial _dial = new SkyDial();
    private readonly Together _together;
    private readonly AccountPanel _account;
    private readonly WritePanel _writing;
    private readonly Banner _banner;
    private readonly SidePanel _panel;
    /// <summary>The panels of the game, and the bar of what is at hand.</summary>
    private readonly PanelScreen _panels;
    private readonly HandBar _hand;
    /// <summary>What build mode says while one points at the map.</summary>
    private readonly Caption _note = new Caption();
    /// <summary>What was said of the connection last.</summary>
    private string _state = Together.Guest;
    private bool _hasBeenThere;
    /// <summary>The place one is at, as it is written.</summary>
    private string _placed = "";
    private bool _isNewPlace;

    private Play(Machine machine)
    {
        _machine = machine;
        _banner = new Banner();
        _panel = new SidePanel(machine);
        _panels = new PanelScreen(machine.Stick);
        _hand = new HandBar(machine.UseButton, machine.Stick.Panels);
        _writing = new WritePanel { Hints = machine.PanelHints };
        _game = new Game(ReadScene(machine), false, new GameViews { Panels = _panels, Hand = _hand, Body = _hand, Writing = _writing, Free = () => Over == null }) { Arrived = Arrive, Told = Say };
        _hand.Game = _game;
        _together = new Together(_game) { Changed = TakeChange };
        _account = new AccountPanel(_together) { Hints = machine.PanelHints };
        _controls.SaysYesAtRight = machine.SaysYesAtRight;
        _controls.Touched = Touch;
        _controls.Takes = (x, y) => Aim == null && _hand.Touch(x, y);
        _controls.Steered = _game.StopWalking;
    }

    private static Scene ReadScene(Machine machine)
    {
        double began = Stage.Now();
        byte[] text = File.ReadAllBytes(Path.Combine(machine.Root, "scene.json"));
        double read = Stage.Now();
        object? json = Json.Read(text);
        double known = Stage.Now();
        Scene scene = Js.As<Scene>(json);
        machine.Log($"scene: file {read - began:F0}, JSON {known - read:F0}, objects {Stage.Now() - known:F0} ms, begun at {began:F0}");
        return scene;
    }

    public static void Run(Machine machine)
    {
        nint renderer = OpenWindow(machine);
        SdlArtist artist = OpenStage(machine, renderer);
        Play play = new Play(machine);
        play.Begin();
        GC.Collect();
        machine.Log($"READY in {Stage.Now():F0} ms, {GC.GetTotalMemory(false) / 1048576} MB, {artist.TextureBytes / 1048576} MB of textures");
        play.Loop(renderer, artist);
        play._together.Leave();
        Wires.Stop();
        SdlWindow.SDL_Quit();
    }

    /// <summary>The window, and what draws in it.</summary>
    private static nint OpenWindow(Machine machine)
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
        return renderer;
    }

    /// <summary>What stands for the browser: the files, the clock, the screen.</summary>
    private static SdlArtist OpenStage(Machine machine, nint renderer)
    {
        int width, height;
        SdlWindow.Check(SdlWindow.SDL_GetCurrentRenderOutputSize(renderer, &width, &height) != 0, "the size of the screen");

        SdlArtist artist = new SdlArtist(renderer, Path.Combine(machine.Root, "fonts"));
        Stage.Artist = artist;
        Stage.Sounds = SdlSounds.Open(machine.Log);
        Stage.Say = machine.Log;
        Stage.Box = new Bounds(0, 0, width, height);
        Stage.Files = name => Task.FromResult<byte[]?>(Read(Path.Combine(machine.Root, name.Split('?')[0])));
        Stage.Open();
        machine.Log($"screen {width} x {height}, {Marshal.PtrToStringUTF8((nint)SdlWindow.SDL_GetRendererName(renderer))}");
        return artist;
    }

    private void Begin()
    {
        Engine engine = _game.Start();
        // What it asked for, the atlas first, comes before the first picture
        for (int i = 0; i < 4; i++)
        {
            Stage.Turn();
        }

        Zoom();
        _placed = _game.NameOf(_game.MapId);
        Say(_placed);
        ReadTrial(engine);
        engine.KnowBlocked();
        _isNewPlace = false;
        Connect();
        if (_machine.ShowPanel == null)
        {
            _banner.ShowHints(_together.UserId == "" ? _machine.GuestHints : _machine.Hints);
        }
    }

    /// <summary>The network: without one, the village is walked alone.</summary>
    private void Connect()
    {
        SiteStorage.Path = _machine.KeepPath;
        // For a trial: a village on one's own machine, that a package of its own names
        byte[]? site = Read(Path.Combine(_machine.Root, "site.txt")), roots = Read(Path.Combine(_machine.Root, "roots.pem"));
        if (site != null)
        {
            NetPage.Site = System.Text.Encoding.ASCII.GetString(site).Trim();
        }

        if (roots != null && Wires.Start(roots))
        {
            NetPage.Loose(_together.Begin());
        }
    }

    private static byte[]? Read(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    private void Loop(nint renderer, SdlArtist artist)
    {
        Meter meter = new Meter(_machine.Log);
        while (true)
        {
            _machine.Mark?.Invoke();
            double began = Stage.Now();
            bool aims = Aim != null;
            Controls.Pressed pressed = _controls.Read(Over != null || _panels.IsOpen || aims, aims);
            if ((pressed & Controls.Pressed.Leave) != 0)
            {
                return;
            }

            bool wasTaken = _game.IsTaken;
            if (Over != null)
            {
                Over.Do(pressed);
            }
            else if (_panels.IsOpen)
            {
                _panels.Do(pressed);
            }
            else if (aims)
            {
                Build(pressed);
            }
            else if (pressed != Controls.Pressed.None)
            {
                Do(pressed);
            }

            if (_game.IsTaken && !wasTaken)
            {
                _controls.Rest();
            }

            Stage.Turn();
            artist.Begin();
            Stage.Frame(began);
            if (Over != null)
            {
                Over.Draw(Stage.Screen.Pen());
            }
            else
            {
                DrawOver(Stage.Screen.Pen(), began);
            }

            _panel.Draw(_placed, _dial, AccountWords());
            if (_isNewPlace)
            {
                _isNewPlace = false;
                _game.Engine?.KnowBlocked();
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

    /// <summary>What has the whole screen and all the buttons, or null.</summary>
    private Overlay? Over => _account?.IsOpen == true ? _account : _writing.IsOpen ? _writing : null;

    /// <summary>What is written over the village, or the panel that is open.</summary>
    private void DrawOver(Canvas pen, double now)
    {
        double foot = 0;
        if (_panels.IsOpen)
        {
            _panels.Draw(pen);
            // It may show another one of them afterwards
            _hand.Draw();
        }
        else
        {
            double scale = Caption.Scale, room = Aim == null ? _hand.Room : 0;
            // The line of what one may do is over the bar, or at the foot for a guest
            foot = Aim != null ? 0 : (room + Caption.Room) * scale;
            pen.Save();
            pen.Scale(scale, scale);
            _game.DrawFresh(pen, Stage.Box.Width / scale, Stage.Box.Height / scale, room + Caption.Room);
            pen.Restore();
            if (Aim != null)
            {
                _note.Draw(pen, _game.AimNote, _game.IsAimWrong);
            }
            else
            {
                _hand.Draw(pen);
            }
        }

        _banner.Draw(pen, now, foot);
    }

    // --- the buttons ---

    private void Do(Controls.Pressed pressed)
    {
        const Controls.Pressed Sides = Controls.Pressed.Earlier | Controls.Pressed.Later;
        bool isGuest = _together.UserId == "";
        // A guest has no panel but the one they sign in from
        if ((pressed & (isGuest ? Controls.Pressed.Bag : Controls.Pressed.Sky)) != 0)
        {
            _account.Open();
            return;
        }

        if ((pressed & Controls.Pressed.Around) != 0 && _game.Around?.Do() == false)
        {
            Say("Nothing to do here");
        }

        if ((pressed & (Controls.Pressed.Bag | Controls.Pressed.Use)) != 0)
        {
            Handle((pressed & Controls.Pressed.Bag) != 0);
        }

        if ((pressed & Sides) != 0 && !isGuest)
        {
            // The sky is for a guest, who has nothing to choose
            _game.Bag?.TakeNext((pressed & Controls.Pressed.Later) != 0 ? 1 : -1);
            pressed &= ~Sides;
        }

        if ((pressed & Controls.Pressed.Closer) != 0)
        {
            _game.Engine?.ZoomIn();
        }

        if ((pressed & Controls.Pressed.Further) != 0)
        {
            _game.Engine?.ZoomOut();
        }

        if ((pressed & (Controls.Pressed.Sky | Controls.Pressed.Earlier | Controls.Pressed.Later)) != 0)
        {
            Say(_dial.Turn(pressed));
        }
    }

    /// <summary>Opens the panel one had last, or picks up what is at hand, or uses what is in it.</summary>
    private void Handle(bool opens)
    {
        BagKeeper? bag = _game.Bag;
        if (opens ? !_game.Tabs.Open() : bag == null || !bag.IsOffered)
        {
            Say(_together.UserId == "" ? "Sign in to carry things" : "Nothing can be carried for now");
        }
        else if (!opens)
        {
            bag!.TakeOrUse();
        }
    }

    /// <summary>What one points at, in build mode or with a piece one carries, while the stick is for that.</summary>
    private Aim? Aim => _game.Aim;

    /// <summary>The buttons, while one points at the map: one is held to paint, the shoulders are for the zoom.</summary>
    private void Build(Controls.Pressed pressed)
    {
        Aim aim = Aim!;
        (int across, int down) = Controls.StepOf(pressed);
        aim.Move(across, down, _controls.HoldsErase);
        if ((pressed & (Controls.Pressed.Yes | Controls.Pressed.Erase)) != 0)
        {
            aim.Press((pressed & Controls.Pressed.Yes) == 0);
        }
        else if (!_controls.HoldsYes && !_controls.HoldsErase)
        {
            aim.Release();
        }

        if ((pressed & Controls.Pressed.Capitals) != 0)
        {
            _game.Engine?.ZoomOut();
        }

        if ((pressed & Controls.Pressed.Signs) != 0)
        {
            _game.Engine?.ZoomIn();
        }

        if ((pressed & Controls.Pressed.No) != 0)
        {
            _game.LeaveAim(false);
        }

        if ((pressed & Controls.Pressed.Space) != 0)
        {
            _game.LeaveAim(true);
        }
    }

    /// <summary>A finger while a panel is open.</summary>
    private void Touch(double x, double y)
    {
        if (Over != null)
        {
            Over.Touch(x, y);
        }
        else
        {
            _panels.Touch(x, y);
        }
    }

    private void Say(string text)
    {
        _banner.Say(text);
        _panel.Wait(_banner.FramesLeft);
    }

    /// <summary>As close as looks well on this screen.</summary>
    private void Zoom()
    {
        if (_machine.Zoom > 0)
        {
            _game.Engine?.ZoomTo(_machine.Zoom);
        }
    }

    // --- what happens in the game ---

    /// <summary>The place, and how many are there when one is not alone.</summary>
    private void NamePlace()
    {
        int others = _game.Company.People;
        _placed = _game.NameOf(_game.MapId) + (others == 0 ? "" : ", " + Js.Text(others + 1) + " here");
    }

    private void Arrive()
    {
        NamePlace();
        _isNewPlace = true;
        Say(_placed);
        Zoom();
        _controls.PressAgain();
    }

    /// <summary>What the second screen says of whoever is signed in, or "".</summary>
    private string AccountWords()
    {
        return _together.UserId == "" ? "" : AccountPanel.Words(_state) is string words and not "" ? words : "Signed in as " + _together.Name;
    }

    /// <summary>Something of the others is not as it was: the connection, how many they are, whose a house is.</summary>
    private void TakeChange()
    {
        NamePlace();
        string state = _together.State;
        if (state == _state)
        {
            return;
        }

        _state = state;
        _machine.Log("village: " + state);
        if (_together.UserId != "")
        {
            // A member has no button for it, and the sky of the others
            _dial.LetGo();
        }

        if (state == LiveStates.Live)
        {
            // Back after a cut: nothing more to say
            Say(_hasBeenThere ? "Back with the others" : "Welcome, " + _together.Name);
            _hasBeenThere = true;
        }
        else if (state == Together.Guest)
        {
            _hasBeenThere = false;
            Say("Signed out");
        }
        else if (state is LiveStates.Offline or LiveStates.Elsewhere or LiveStates.Refused or Together.Unreachable)
        {
            Say(AccountPanel.Words(state));
        }
    }

    // --- a trial ---

    /// <summary>For trials: a file with "MAP X Y HOUR WEATHER ZOOM" (0 fair, 1 rain, 2 storm), and maybe a tool of build mode, pointed before one's feet.</summary>
    private void ReadTrial(Engine engine)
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
        engine.SetMap(words[0]);
        engine.Put(Number(1), Number(2));
        _dial.Set(Number(3), (int)Number(4));
        engine.ZoomTo(Number(5));
        if (words.Length > 6)
        {
            engine.SetBuildMode(new BuildConfig { Enabled = true, Tool = words[6] });
            engine.PointAt(Number(1) + 0.5, Number(2) + 1.5);
        }
    }
}
