using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Village;

/// <summary>Plays the steps tests/reel.mjs wrote (reel.json) and writes what comes of them as it did: OUT/reel.net.txt is to be the same as reel.txt.</summary>
internal sealed class Reel : IEngineHost
{
    private readonly string _site;
    private readonly WritingArtist _artist = new WritingArtist();
    private readonly List<TaskCompletionSource<byte[]?>> _asked = new List<TaskCompletionSource<byte[]?>>();
    private readonly List<string> _said = new List<string>();
    private double _now = 1000, _date = 1798650000000, _seed = 20261230;
    private Engine _engine = null!;
    private Scene _scene = null!;

    private Reel(string site) { _site = site; }

    /// <summary>On this machine: writes the lines, and a number for each step (reel.sums).</summary>
    public static int Run(string site, string folder)
    {
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        List<string> sums = new List<string>();
        using (StreamWriter text = new StreamWriter(Path.Combine(folder, "reel.net.txt"), false, new UTF8Encoding(false)))
        {
            new Reel(site).Play(folder, (step, lines) =>
            {
                text.Write("## " + step + "\n");
                foreach (string line in lines)
                {
                    text.Write(line + "\n");
                }

                sums.Add(Sum(lines).ToString("x"));
            });
        }

        File.WriteAllText(Path.Combine(folder, "reel.sums"), string.Join("\n", sums));
        Console.WriteLine($"{sums.Count} steps in {watch.ElapsedMilliseconds} ms");
        return 0;
    }

    /// <summary>On a console: plays the same and compares the number of each step with those of this machine.</summary>
    /// <param name="keep">Where the lines of the first steps that differ go, to be laid beside reel.net.txt; or null.</param>
    public static void Check(string site, string folder, Action<string> log, string? keep = null)
    {
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        string[] sums = File.ReadAllText(Path.Combine(folder, "reel.sums")).Split('\n');
        int steps = 0, wrong = 0;
        long lines = 0;
        new Reel(site).Play(folder, (step, said) =>
        {
            steps++;
            lines += said.Count;
            if (step >= sums.Length || Sum(said).ToString("x") != sums[step])
            {
                wrong++;
                if (wrong <= 5)
                {
                    log($"step {step} differs, {said.Count} lines, the first: {(said.Count > 0 ? said[0] : "")}");
                    if (keep != null)
                    {
                        File.WriteAllText($"{keep}/reel-{step}.txt", string.Join("\n", said) + "\n");
                    }
                }
            }

            if (step % 400 == 0)
            {
                log($"step {step} of {sums.Length}, {GC.GetTotalMemory(false) / 1024} KB");
            }
        });
        log($"REEL {steps} steps of {sums.Length}, {lines} lines, {wrong} that differ, {watch.ElapsedMilliseconds} ms");
    }

    /// <summary>One number for those lines. The numbers in a colour count to ten digits: no two sines are the same to the last bit.</summary>
    private static uint Sum(List<string> lines)
    {
        uint sum = 2166136261;
        foreach (string line in lines)
        {
            bool isColour = line.StartsWith("fillStyle", StringComparison.Ordinal) || line.StartsWith("strokeStyle", StringComparison.Ordinal);
            foreach (char letter in isColour ? Shorter(line) : line)
            {
                sum = unchecked((sum ^ letter) * 16777619);
            }

            sum = unchecked((sum ^ '\n') * 16777619);
        }

        return sum;
    }

    private static string Shorter(string line)
    {
        int from = line.LastIndexOf(' ') + 1, to = line.Length - 1;
        return to - from > 12 && line[to] == ')' && double.TryParse(line.AsSpan(from, to - from), System.Globalization.CultureInfo.InvariantCulture, out double last)
            ? line.Substring(0, from) + last.ToString("E9", System.Globalization.CultureInfo.InvariantCulture) : line;
    }

    private Task<byte[]?> Read(string name)
    {
        if (name.StartsWith("tilesets/", StringComparison.Ordinal))
        {
            // It comes when the step "arrive" says so
            TaskCompletionSource<byte[]?> later = new TaskCompletionSource<byte[]?>();
            _asked.Add(later);
            return later.Task;
        }

        string path = Path.Combine(_site, name.Split('?')[0]);
        return Task.FromResult<byte[]?>(File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>());
    }

    private void Play(string folder, Action<int, List<string>> over)
    {
        Stage.Now = () => _now;
        Stage.Date = () => _date;
        Stage.Random = () => (_seed = _seed * 16807 % 2147483647) / 2147483647;
        Stage.Files = Read;
        Stage.Artist = _artist;
        Stage.Box = new Bounds(12, 34, 1000, 640);
        Stage.Open();
        Stage.Screen = new Surface(300, 150);
        Know(out _scene);

        Rows<object> steps = Js.As<Rows<object>>(Json.Read(File.ReadAllBytes(Path.Combine(folder, "reel.json"))));
        WritingCanvas pen = (WritingCanvas)Stage.Screen.Pen();
        for (int i = 0; i < steps.Count; i++)
        {
            object step = steps[i];
            Do(step);
            Stage.Turn();
            if (Js.Field<string>(step, "do") == "start")
            {
                pen.Lines.Clear();
                _said.Clear();
            }

            foreach (string line in _said)
            {
                pen.Lines.Add("> " + line);
            }

            over(i, pen.Lines);
            pen.Lines.Clear();
            _said.Clear();
        }
    }

    private void Know(out Scene scene)
    {
        scene = Js.As<Scene>(Json.Read(File.ReadAllBytes(Path.Combine(_site, "scene.json"))));
        Bases.Know(scene.BuildCatalog);
        Items.Know(scene.Items);
        Animals.KnowAnimals(scene.Animals);
        Animals.LoadFauna();
        Acts.KnowWater(scene.Maps);
    }

    private void Do(object step)
    {
        string what = Js.Field<string>(step, "do")!;
        double Number(string key) => Js.Field<double>(step, key);
        string Word(string key) => Js.Field<string>(step, key)!;
        switch (what)
        {
            case "start": _engine = new Engine("village-canvas", this, _scene, Js.Field<bool>(step, "mobile")); break;
            case "step":
                _now += Number("ms");
                _date += Number("ms");
                Stage.Frame(_now);
                break;
            case "arrive":
                foreach (TaskCompletionSource<byte[]?> one in _asked.ToArray())
                {
                    one.SetResult(File.ReadAllBytes(Path.Combine(_site, "tilesets/exterior-tileset-0.json")));
                }

                _asked.Clear();
                break;
            case "images":
                Photo[] came = _artist.Coming.ToArray();
                Array.Sort(came, (a, b) => a.Turn - b.Turn);
                _artist.Coming.Clear();
                foreach (Photo photo in came)
                {
                    photo.Came(1536, 1600);
                }

                break;
            case "date": _date = Number("ms"); break;
            case "key": Stage.Fire(Stage.Window, Word("type"), new KeyEvent { Key = Word("key"), ShiftKey = Js.Truthy(Js.Field<object>(step, "shift")) }); break;
            case "pointer":
                Stage.Fire(Stage.Screen, Word("type"), new PointerEvent { Type = Word("type"), PointerId = Number("id"), ClientX = Number("x"), ClientY = Number("y"), ShiftKey = Js.Truthy(Js.Field<object>(step, "shift")) });
                break;
            case "engine": OfEngine(Word("name"), Js.Field<Rows<object>>(step, "args")!); break;
            case "build": _engine.SetBuildMode(Tool(Js.Field<object>(step, "with"))); break;
            case "whole": _engine.DrawWhole(Stage.Screen.Pen(), Word("map"), Number("px")); break;
            case "speak":
                Spot at = Js.Field<Spot>(step, "at")!;
                Voices.Speak(Word("speaker"), Word("map"), () => at);
                break;
            case "seat": Seats.Seat(Word("id"), Place(Js.Field<object>(step, "place"))); break;
            case "call": Call(Word("of") + "." + Word("name"), Js.Field<Rows<object>>(step, "args")!); break;
            default: throw new InvalidOperationException(what);
        }
    }

    private static BuildConfig? Tool(object? with) => with == null ? null : new BuildConfig
    {
        Enabled = Js.Field<bool>(with, "enabled"), Tool = Js.Field<string>(with, "tool"), Definition = Js.Field<Furnishing>(with, "definition"), WallSet = Js.Field<WallSet>(with, "wallSet"),
        Moving = Js.Field<Piece>(with, "moving"), SelectionKey = Js.Field<string>(with, "selectionKey"),
    };

    private static SeatPlace? Place(object? at) => at == null ? null : new SeatPlace { Map = Js.Field<string>(at, "map")!, X = Js.Field<double>(at, "x"), Y = Js.Field<double>(at, "y"), Front = Js.Field<double>(at, "front"), Behind = Js.Field<bool>(at, "behind") };

    private void OfEngine(string name, Rows<object> args)
    {
        switch (name)
        {
            case "setMap": _engine.SetMap(Js.As<string>(args[0])); break;
            case "put": _engine.Put(Js.As<double>(args[0]), Js.As<double>(args[1])); break;
            case "zoomTo": _engine.ZoomTo(Js.As<double>(args[0])); break;
            case "setPresences": _engine.SetPresences(Js.As<Rows<Presence>>(args[0])); break;
            case "pushBubble": _engine.PushBubble(Js.As<string>(args[0]), Js.As<string>(args[1]), Js.As<string?>(args[2])); break;
            default: throw new InvalidOperationException(name);
        }
    }

    private static void Call(string name, Rows<object> args)
    {
        string Word(int at) => Js.As<string>(args[at]);
        double Number(int at) => Js.As<double>(args[at]);
        switch (name)
        {
            case "items.dress": Items.Dress(Word(0), args[1]); break;
            case "items.shrink": Items.Shrink(Word(0), Number(1)); break;
            case "items.lieAll": Items.LieAll(args[0]); break;
            case "items.lie": Items.Lie(Js.As<LandChange>(args[0]), Js.As<Rows<double>>(args[1])); break;
            case "items.growAll": Items.GrowAll(args[0]); break;
            case "items.grow": Items.Grow(Js.As<LandChange>(args[0])); break;
            case "items.showBuried": Items.ShowBuried(Js.As<Rows<Rows<object>>>(args[0])); break;
            case "items.fly": Items.Fly(Js.As<FlightSaid>(args[0])); break;
            case "items.offerThings": Items.OfferThings(Word(0)); break;
            case "items.sayGained": Items.SayGained(Word(0), Number(1)); break;
            case "items.lookFar": Items.LookFar(Js.As<bool>(args[0])); break;
            case "acts.act": Acts.Act(Js.As<ActSaid>(args[0])); break;
            case "acts.endAct": Acts.EndAct(Word(0), args[1]); break;
            case "acts.rise": Acts.Rise(Word(0), Word(1)); break;
            case "ghosts.haunt": Ghosts.Haunt(Word(0), Word(1), Word(2)); break;
            case "ghosts.dress": Ghosts.Dress(Word(0), Word(1)); break;
            case "ghosts.leave": Ghosts.Leave(Word(0)); break;
            case "ghosts.become": Ghosts.Become(Word(0), Js.As<bool>(args[1]), args.Count > 2 ? Number(2) : 0); break;
            case "voices.recite": Voices.Recite(Word(0), Word(1)); break;
            case "animals.tellAnimals": Animals.TellAnimals(args[0]); break;
            case "animals.tendedAnimal": Animals.TendedAnimal(Js.As<Tended>(args[0])); break;
            case "club.light": Club.Light(Word(0), Number(1)); break;
            case "club.unlight": Club.Unlight(); break;
            case "cinema.dim": Cinema.Dim(Number(0)); break;
            case "cinema.lighten": Cinema.Lighten(); break;
            case "cinema.announce": Cinema.Announce(args[0], Js.As<bool>(args[1])); break;
            default: throw new InvalidOperationException(name);
        }
    }

    // --- what the engine says ---

    private static string Quoted(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";

    private static string Quoted(Rows<Spot> spots)
    {
        string[] all = new string[spots.Count];
        for (int i = 0; i < all.Length; i++)
        {
            all[i] = "{\"x\":" + Js.Text(spots[i].X) + ",\"y\":" + Js.Text(spots[i].Y) + "}";
        }

        return "[" + string.Join(",", all) + "]";
    }

    private void Say(string name, params object?[] given)
    {
        string[] all = new string[given.Length];
        for (int i = 0; i < all.Length; i++)
        {
            all[i] = given[i] switch { null => "null", double x => WritingCanvas.Near(x), string text => Quoted(text), Rows<Spot> spots => Quoted(spots), _ => throw new InvalidOperationException() };
        }

        _said.Add(name + " [" + string.Join(",", all) + "]");
    }

    public void OnZoomChanged(double percent) => Say("OnZoomChanged", percent);

    public bool OnMapChanged(string mapId, double x, double y)
    {
        Say("OnMapChanged", mapId, x, y);
        return true;
    }

    public void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId) => Say("OnLocalMoved", x, y, facing, buildingId, mapId);
    public void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size) => Say("OnObjectSelected", objectId, mapId, left, top, x, y, size);
    public void OnBuildingSelected(string? buildingId, string mapId) => Say("OnBuildingSelected", buildingId, mapId);
    public void OnPlotSelected(string? plotId, string mapId) => Say("OnPlotSelected", plotId, mapId);

    public Task OnBuildTileSelected(double x, double y, string? objectId)
    {
        Say("OnBuildTileSelected", x, y, objectId);
        return Task.CompletedTask;
    }

    public Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key)
    {
        Say("OnBuildTerrainStrokeSelected", tiles, key);
        return Task.CompletedTask;
    }

    public Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key)
    {
        Say("OnBuildWallStrokeSelected", tiles, key);
        return Task.CompletedTask;
    }
}
