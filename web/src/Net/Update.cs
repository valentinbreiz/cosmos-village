using System;
using System.Threading.Tasks;
using Transpose.Core;

namespace Village;

/// <summary>
/// Whether the site has a newer village than the one this page runs (update.js).
///
/// A page stays open for days, and a deploy does not reach it: it goes on with
/// the scripts and the world it was loaded with. So build.py names each build by
/// what is in it, in the page itself (data-build) and in a file beside it
/// (build.txt). The page asks for that file once a minute while it is shown, and
/// when one comes back to it. Another name there means that loading the page
/// again brings something else.
///
/// It only says so: when to load it again is up to whoever is walking, or
/// writing, or watching a film.
/// </summary>
public static class Update
{
    private const double EveryMs = 60000;
    private static readonly es5.RegExp s_name = new es5.RegExp("^[0-9a-f]{12}$");

    /// <summary>
    /// Asks from now on. `mine`: the name of the build this page is of.
    /// `on(newer)` is told each time the site has another one than before: false
    /// when that is this page's own again, after a deploy that was taken back.
    /// </summary>
    public static void WatchBuild(string? mine, Action<bool> on)
    {
        if (!NetPage.Fits(s_name, mine))
        {
            return;
        }

        BuildWatch watch = new BuildWatch(Js.As<string>(mine), on);
        Js.Every(watch.Turn, EveryMs);
        NetPage.ListenPage("visibilitychange", watch.Turn);
    }

    private sealed class BuildWatch
    {
        private readonly string _mine;
        private readonly Action<bool> _on;
        private string _last;

        public BuildWatch(string mine, Action<bool> on)
        {
            _mine = mine;
            _on = on;
            _last = mine;
        }

        public void Turn()
        {
            NetPage.Loose(Ask());
        }

        private async Task Ask()
        {
            if (NetPage.Shown() != "visible")
            {
                return;
            }

            Task<HttpAnswer> asked = NetPage.Fetch(NetPage.Beside("build.txt"), new HttpOptions { Cache = "no-store" });
            string name;
            try
            {
                HttpAnswer answer = await asked;
                name = NetPage.Trim(answer.Ok ? await answer.Text() : "");
            }
            catch
            {
                // No answer, or an error in its place: the site is being
                // deployed, or the network is gone. The next minute asks again
                name = "";
            }

            if (!NetPage.Fits(s_name, name) || name == _last)
            {
                return;
            }

            _last = name;
            _on(name != _mine);
        }
    }
}
