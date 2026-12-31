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

    private Online(string world)
    {
        _game = new Game(Js.As<Scene>(Json.Read(File.ReadAllBytes(Path.Combine(world, "scene.json")))), false, new GameViews())
        {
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
            case "where": Say(FormattableString.Invariant($"where {_game.MapId} {_game.Here.X} {_game.Here.Y} {_game.Here.F}")); break;
            case "piece":
                Piece? piece = _game.Near.Furniture.PieceOf(words[1], words[2]);
                Say(piece == null ? "piece none" : FormattableString.Invariant($"piece {piece.DefinitionKey} {piece.X} {piece.Y}"));
                break;
            case "house": Say("house " + _game.Near.Houses.On(words[1])); break;
        }
    }

    private static async Task Tell(string what, Task<string> asked) => Say(what + ": " + await asked);
}
