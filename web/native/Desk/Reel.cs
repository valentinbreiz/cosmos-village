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

    public static int Run(string site, string folder)
    {
        Reel reel = new Reel(site);
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        int steps = reel.Play(folder);
        Console.WriteLine($"{steps} steps in {watch.ElapsedMilliseconds} ms");
        return 0;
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

    private int Play(string folder)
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
        using StreamWriter text = new StreamWriter(Path.Combine(folder, "reel.net.txt"), false, new UTF8Encoding(false));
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

            text.Write("## " + i + "\n");
            foreach (string line in pen.Lines)
            {
                text.Write(line + "\n");
            }

            foreach (string line in _said)
            {
                text.Write("> " + line + "\n");
            }

            pen.Lines.Clear();
            _said.Clear();
        }

        return steps.Count;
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
