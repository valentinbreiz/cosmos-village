using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace Village;

/// <summary>What the game itself costs a frame, with a canvas that draws nothing: time, and what it leaves to the garbage collector.</summary>
internal static class Bench
{
    private sealed class Nothing : Canvas
    {
        private static readonly Measure s_ten = new Measure(10);
        public static int Calls;
        public Nothing(Surface surface) : base(surface) { }
        protected override void Resized() { }
        public override void ClearRect(double x, double y, double width, double height) => Calls++;
        public override void FillRect(double x, double y, double width, double height) => Calls++;
        public override void StrokeRect(double x, double y, double width, double height) => Calls++;
        public override void BeginPath() { }
        public override void ClosePath() { }
        public override void MoveTo(double x, double y) { }
        public override void LineTo(double x, double y) { }
        public override void Arc(double x, double y, double radius, double from, double to) { }
        public override void ArcBack(double x, double y, double radius, double from, double to, bool back) { }
        public override void ArcTo(double x1, double y1, double x2, double y2, double radius) { }
        public override void Ellipse(double x, double y, double radiusX, double radiusY, double rotation, double from, double to) { }
        public override void Rect(double x, double y, double width, double height) { }
        public override void RoundRect(double x, double y, double width, double height, double radius) { }
        public override void QuadraticCurveTo(double cx, double cy, double x, double y) { }
        public override void Fill() => Calls++;
        public override void FillBy(string rule) => Calls++;
        public override void Stroke() => Calls++;
        public override void Clip() { }
        public override void ClipBy(string rule) { }
        public override void FillText(string text, double x, double y) => Calls++;
        public override void StrokeText(string text, double x, double y) => Calls++;
        public override Measure MeasureText(string text) => s_ten;
        public override void DrawAt(Picture picture, double x, double y) => Calls++;
        public override void DrawTo(Picture picture, double x, double y, double width, double height) => Calls++;
        public override void DrawImage(Picture picture, double sx, double sy, double sw, double sh, double x, double y, double width, double height) => Calls++;
        public override void PutImageData(Pixels pixels, double x, double y) => Calls++;
        public override Pixels GetImageData(double x, double y, double width, double height) => new Pixels((int)width, (int)height);
    }

    private sealed class Nobody : IArtist
    {
        public Canvas PenFor(Surface surface) => new Nothing(surface);
        public void Develop(Photo photo, byte[] png) => photo.Came(1536, 1600);
    }

    private sealed class Deaf : IEngineHost
    {
        public void OnZoomChanged(double percent) { }
        public bool OnMapChanged(string mapId, double x, double y) => true;
        public void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId) { }
        public void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size) { }
        public void OnBuildingSelected(string? buildingId, string mapId) { }
        public void OnPlotSelected(string? plotId, string mapId) { }
        public Task OnBuildTileSelected(double x, double y, string? objectId) => Task.CompletedTask;
        public Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key) => Task.CompletedTask;
        public Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key) => Task.CompletedTask;
    }

    private const double Hour = 3600000, Day = 1798652760000, Night = 1798650000000, Rain = 1798678880000, Storm = 1798679780000;

    public static int Run(string site, Action<string> log)
    {
        double now = 1000, date = Day;
        Stage.Now = () => now;
        Stage.Date = () => date;
        Stage.Files = name =>
        {
            string path = Path.Combine(site, name.Split('?')[0]);
            return Task.FromResult<byte[]?>(File.Exists(path) ? File.ReadAllBytes(path) : null);
        };
        Stage.Artist = new Nobody();
        Stage.Open();
        long began = System.Diagnostics.Stopwatch.GetTimestamp();
        Scene scene = Js.As<Scene>(Json.Read(File.ReadAllBytes(Path.Combine(site, "scene.json"))));
        Bases.Know(scene.BuildCatalog);
        Items.Know(scene.Items);
        Animals.KnowAnimals(scene.Animals);
        Animals.LoadFauna();
        Acts.KnowWater(scene.Maps);
        Engine engine = new Engine("village-canvas", new Deaf(), scene, false);
        for (int i = 0; i < 5; i++)
        {
            Stage.Turn();
        }

        log($"ready in {System.Diagnostics.Stopwatch.GetElapsedTime(began).TotalMilliseconds:F0} ms, {GC.GetTotalMemory(true) / 1048576} MB kept");
        Rows<Presence> crowd = new Rows<Presence>();
        for (int i = 0; i < 40; i++)
        {
            crowd.Add(new Presence { UserId = "@u" + i + ":x", Name = "Somebody " + i, X = 140 + (i % 10), Y = 42 + (i / 10 * 2), Facing = i % 4 });
        }

        (string Name, string Map, double X, double Y, double Date, bool Crowd)[] scenes =
        {
            ("square, day", "1", 144, 45, Day, false), ("square, night", "1", 144, 45, Night, false), ("storm, night", "1", 144, 45, Storm, false), ("forest, rain", "1", 60, 30, Rain, false),
            ("40 players", "1", 144, 45, Day, true), ("town hall", "2", 11, 12, Day, false), ("castle, night", "7", 23, 40, Night, false),
        };
        using Leaks? leaks = Environment.GetEnvironmentVariable("LEAKS") != null ? new Leaks() : null;
        log("scene              ms/frame   worst    calls   bytes/frame  collections");
        foreach ((string Name, string Map, double X, double Y, double Date, bool Crowd) one in scenes)
        {
            date = one.Date;
            engine.SetMap(one.Map);
            engine.Put(one.X, one.Y);
            engine.SetPresences(one.Crowd ? crowd : new Rows<Presence>());
            double worst = 0, total = 0;
            long bytes = 0;
            int calls = 0, collected = 0;
            const int Warm = 400, Frames = 1200;
            for (int i = 0; i < Warm + Frames; i++)
            {
                if (i == Warm)
                {
                    bytes = GC.GetAllocatedBytesForCurrentThread();
                    calls = Nothing.Calls;
                    total = worst = 0;
                    collected = GC.CollectionCount(0);
                    leaks?.Tell(int.MaxValue);
                }

                now += 1000 / 60.0;
                date += 1000 / 60.0;
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                Stage.Turn();
                Stage.Frame(now);
                double took = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                total += took;
                worst = Math.Max(worst, took);
            }

            log($"{one.Name,-18} {total / Frames,8:F3} {worst,8:F2} {(Nothing.Calls - calls) / Frames,8} {(GC.GetAllocatedBytesForCurrentThread() - bytes) / Frames,10} {GC.CollectionCount(0) - collected,6}");
            leaks?.Tell(Frames);
        }

        return 0;
    }
}
