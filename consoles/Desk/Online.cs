using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// The village without a picture, on a network: what is typed is done, and what comes of it written. For tests/net.py, and to
/// be somebody else in a village one looks at from a console. SITE WORLD ROOTS KEPT.
/// </summary>
internal sealed class Online
{
    private readonly Game _game;
    private readonly Together _together;
    private readonly BlindStage _stage = new BlindStage();

    /// <summary>The panel that is open, or none, without a picture.</summary>
    private sealed class BlindStage : IPanelStage, IHandView, IBodyView, IWriting
    {
        public Panel? Open;
        /// <summary>The line one is asked to write, until it is.</summary>
        public Writing? Asked;
        public Stick Stick { get; } = new Stick();
        public string TakeKey => "A";
        public string UseKey => "A";
        public void Show(Panel panel)
        {
            bool isNew = Open != panel;
            Open = panel;
            panel.Fit(Stage.Screen.Pen(), 396, 236, false);
            if (isNew)
            {
                panel.Begin();
            }
        }

        public void Hide(Panel panel) => Open = Open == panel ? null : Open;
        public void Serve(BagKeeper bag) { }
        public void Serve(BodyKeeper body) { }
        public void Draw() { }
        public void Ask(Writing line)
        {
            Asked = line;
            Say("asks " + line.Title + " | " + line.Words);
        }
    }

    /// <summary>What sounds are played, written, each as long as it lasts.</summary>
    private sealed class SilentSounds : ISounds
    {
        public ISound Play(Clip clip, double volume)
        {
            int loudest = 0;
            foreach (short sample in System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(clip.Samples))
            {
                loudest = Math.Max(loudest, Math.Abs((int)sample));
            }

            Say(FormattableString.Invariant($"sound {clip.Rate} {clip.Channels} {clip.Duration:F3} {loudest * volume:F0}"));
            return new Sound { Until = Stage.Now() + (clip.Duration * 1000) };
        }

        private sealed class Sound : ISound
        {
            public double Until;
            public bool IsOver => Stage.Now() >= Until;
            public void Dispose() => Say(IsOver ? "sound over" : "sound cut");
        }
    }

    private Online(string world)
    {
        _game = new Game(Js.As<Scene>(Json.Read(File.ReadAllBytes(Path.Combine(world, "scene.json")))), false, new GameViews { Panels = _stage, Hand = _stage, Body = _stage, Writing = _stage })
        {
            Told = words => Say("told " + words),
            Arrived = () => Say(FormattableString.Invariant($"map {_game!.MapId} {_game.Here.X} {_game.Here.Y}")),
        };
        _game.Near.Redrawn = map => Say("redrawn " + map);
        _together = new Together(_game);
        _together.Changed = () => Say($"state {_together.State} | {_together.Name} | {_together.UserId} | {_together.People}");
        _game.Start();
    }

    private static void Say(string line)
    {
        Console.WriteLine(line);
        Console.Out.Flush();
    }

    public static int Run(string site, string world, string roots, string kept)
    {
        NetPage.Site = site;
        SiteStorage.Path = kept;
        Stage.Say = Say;
        Stage.Artist = new WritingArtist();
        Stage.Sounds = new SilentSounds();
        Stage.Files = name => Task.FromResult<byte[]?>(File.Exists(Path.Combine(world, name)) ? File.ReadAllBytes(Path.Combine(world, name)) : null);
        Stage.Open();
        if (!Wires.Start(File.ReadAllBytes(roots)))
        {
            return 1;
        }

        ConcurrentQueue<string?> typed = new ConcurrentQueue<string?>();
        new Thread(() =>
        {
            string? line;
            do
            {
                line = Console.ReadLine();
                typed.Enqueue(line);
            }
            while (line != null);
        }) { IsBackground = true }.Start();
        Online online = new Online(world);
        for (int i = 0; i < 4; i++)
        {
            Stage.Turn();
        }

        NetPage.Loose(online._together.Begin());
        Say("ready");
        while (true)
        {
            while (typed.TryDequeue(out string? line))
            {
                if (line is null or "quit")
                {
                    online._together.Leave();
                    Wires.Stop();
                    return 0;
                }

                online.Do(line.Split(' '));
            }

            Stage.Turn();
            Stage.Frame(Stage.Now());
            Thread.Sleep(8);
        }
    }

    private void Do(string[] words)
    {
        switch (words[0])
        {
            case "in": NetPage.Loose(Tell("in", _together.SignIn(words[1], string.Join(' ', words, 2, words.Length - 2)))); break;
            case "out": NetPage.Loose(Tell("out", _together.SignOut())); break;
            case "again": _together.Again(); break;
            case "people":
                foreach (LivePerson one in (_game.Near.Live?.People ?? new Rows<LivePerson>()).Span)
                {
                    Say(FormattableString.Invariant($"person {one.UserId} | {one.Name} | {one.X} {one.Y} {one.Facing} | {(one.AvatarUrl == "" ? "no" : "a")} picture | {Js.Json(one.Worn)} | {(one.Ghost ? "ghost" : "alive")}"));
                }

                Say("people.");
                break;
            case "map": NetPage.Loose(_game.Engine!.SetMap(words[1])); break;
            case "step": Say("step " + _game.Engine!.Step(words[1])); break;
            // The stick, pushed that way for a moment
            case "push":
                Stage.Fire(Stage.Window, "keydown", new KeyEvent { Key = words[1] });
                Stage.Frame(Stage.Now());
                Say("push " + _game.Around!.Label);
                Stage.Fire(Stage.Window, "keyup", new KeyEvent { Key = words[1] });
                break;
            case "where": Say(FormattableString.Invariant($"where {_game.MapId} {_game.Here.X} {_game.Here.Y} {_game.Here.F}")); break;
            case "piece":
                Piece? piece = _game.Near.Furniture.PieceOf(words[1], words[2]);
                Say(piece == null ? "piece none" : FormattableString.Invariant($"piece {piece.DefinitionKey} {piece.X} {piece.Y}"));
                break;
            // The panels: the bag open or closed, build mode, a step of the stick, the button that says yes, and the one of the hand
            case "bag": _game.Bag!.Turn(); Shown(); break;
            case "tab": _stage.Open?.Turn(int.Parse(words[1])); Shown(); break;
            case "close": _stage.Open?.Close(); Shown(); break;
            case "stick": _stage.Open?.Move(int.Parse(words[1]), int.Parse(words[2])); Shown(); break;
            case "yes": _stage.Open?.Yes(); Shown(); break;
            case "hand": _game.Bag!.TakeOrUse(); break;
            // What is at hand: from one to the next, and what the button of the panels opens
            case "next": _game.Bag!.TakeNext(int.Parse(words[1])); Say("held " + _game.Bag.Held + " | " + _game.Tabs.Opens); break;
            case "shown": Shown(); break;
            // What is beside one, and the button for it
            case "around": Say("around " + (_game.Around!.Label ?? "nothing")); break;
            case "beside": Say("beside " + _game.Around!.Do()); Shown(); break;
            case "seat": Say("seat " + Js.Json(_game.Handling!.State.Seat) + " | " + (_game.IsTaken ? "going" : "there")); break;
            case "click": NetPage.Loose(Click(Num(words[1]), Num(words[2]))); break;
            case "put": _game.Engine!.Put(Num(words[1]), Num(words[2])); break;
            // How one is, whether one can sprint, and is a ghost
            case "body":
                BodyKeeper.Being? now = _game.Body!.Shown;
                Say("body " + (now == null ? "none" : Body.CountOf(now.Food, now.Hearts)) + " | " + (PaceOf(true) < PaceOf(false) ? "sprints" : "walks") + " | " + (Ghosts.IsGhost(_together.UserId) ? "ghost" : "alive"));
                break;
            // What one points at in build mode: a step, the button that puts it there or the one of a rectangle, which "up" lets go, and back
            case "aim": _game.Aim?.Move(int.Parse(words[1]), int.Parse(words[2]), words.Length > 3); break;
            case "down": _game.Aim?.Press(words.Length > 1); break;
            case "up": _game.Aim?.Release(); break;
            case "back": _game.LeaveAim(false); Shown(); break;
            case "note": Say("note " + (_game.Aim != null) + " | " + _game.AimNote); break;
            // The line one is asked to write: that, or left as it is
            case "write": Written(string.Join(' ', words, 1, words.Length - 1), true); break;
            case "leave": Written(string.Join(' ', words, 1, words.Length - 1), false); break;
            case "ghosts": Say("ghosts " + Js.Json(Ghosts.List().Map(ghost => ghost.Id + " " + ghost.Name + " " + ghost.Map))); break;
            case "house": Say("house " + _game.Near.Houses.On(words[1])); break;
        }
    }

    private static double Num(string words) => double.Parse(words, System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>A finger on the map there, in tiles: what the engine finds at that place, as it says it.</summary>
    private async Task Click(double x, double y)
    {
        Map map = _game.MapNow!;
        string? plot = map.Plots?.Find(item => x >= item.X && x < item.X + item.Width && y >= item.Y && y < item.Y + item.Height)?.Id;
        Piece? piece = _game.Near.Furniture.Of(map.Id).Find(item => x >= item.X && x < item.X + item.Width && y >= item.Y && y < item.Y + item.Height);
        _game.OnBuildingSelected(null, map.Id);
        _game.OnPlotSelected(plot, map.Id);
        _game.OnObjectSelected(piece?.Id, map.Id, 0, 0, x, y, 32);
        await Task.CompletedTask;
        Shown();
    }

    /// <summary>How long a step takes, in a sprint or not.</summary>
    private static double PaceOf(bool sprints) => Stride.StepMs(100, Spot.Of(0, 0), Spot.Of(0.25, 0), sprints);

    private void Written(string words, bool isDone)
    {
        Writing? asked = _stage.Asked;
        _stage.Asked = null;
        asked?.Then(words, isDone);
    }

    private void Shown()
    {
        Panel? panel = _stage.Open;
        string parts = "";
        foreach (PartState part in (panel?.State ?? new Rows<PartState>()).Span)
        {
            parts += part.Press && !part.Key.StartsWith("room") || part.Key == "note" ? " | " + part.Words + (part.On ? "*" : "") + (part.Off ? " (off)" : "") : "";
        }

        Say(panel == null ? "bag closed" : panel.Name + " on " + panel.WordsOn + parts);
    }

    private static async Task Tell(string what, Task<string> asked) => Say(what + ": " + await asked);
}
