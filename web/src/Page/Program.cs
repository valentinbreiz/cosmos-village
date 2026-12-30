using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Where both pages start: the village (index.html), and the one a phone signs in from (login.html).</summary>
internal static class Program
{
    private static void Main()
    {
        // Before anything else of the game: it sets the static fields of every class
        Speed.Settle();
        if (Dom.document.getElementById("village-canvas") != null)
        {
            new Host().Run();
        }
        else
        {
            LoginPage.Start();
        }
    }
}
