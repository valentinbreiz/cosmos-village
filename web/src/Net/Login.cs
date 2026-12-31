using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// The page one signs in from on a phone, and out (login.js, for login.html).
/// What goes to the homeserver and what is kept is Account's, and what is said of
/// it Entry's; here is the form. Program starts it where there is no village on the page.
/// </summary>
public static class LoginPage
{
    private const string Village = "./";

    private const string Unproved = "Please complete the anti-bot check first.";
    private const string Robot = "Anti-bot check failed. Try again.";
    private const string Wrong = "Wrong username or password.";
    private const string Unkept = "This browser keeps nothing for this site, so you cannot stay signed in. A private window may be why.";

    /// <summary>A solved captcha, for the server of /join.</summary>
    [ObjectLiteral]
    private sealed class Proof
    {
        [Name("altcha")] public object? Altcha;
    }

    /// <summary>What that server says of it.</summary>
    [ObjectLiteral]
    private sealed class Checked
    {
        [Name("ok")] public object? Ok;
        [Name("error")] public object? Error;
    }

    [Template("document.getElementById({id})")] private static extern T ById<T>(string id);
    [Template("{element}.addEventListener({type}, {then})")] private static extern void Listen(object element, string type, Action<Dom.Event> then);
    [Template("new FormData({form}).get({name})")] private static extern object? Typed(object form, string name);
    [Template("{form}.dispatchEvent(new Event(\"reset\"))")] private static extern void StartOver(object form);
    [Template("location.replace({address})")] private static extern void GoTo(string address);

    /// <summary>Has the server of /join look at a solved captcha (join/join.py), and that alone: the password is not for it. What is wrong, or "".</summary>
    private static async Task<string> Disproved(object altcha)
    {
        try
        {
            HttpAnswer answer = await NetPage.Fetch("/join/check", new HttpOptions
            {
                Method = "POST",
                Headers = NetPage.JsonHeaders(),
                Body = Js.Json(new Proof { Altcha = altcha }),
                Cache = "no-store",
            });
            Checked said = Js.As<Checked>(await answer.Json());
            return NetPage.Same(said.Ok, true) ? "" : Js.Truthy(said.Error) ? Js.As<string>(said.Error) : Robot;
        }
        catch
        {
            return Entry.Unreachable;
        }
    }

    /// <summary>Signs in with what is typed. What went wrong, or "" once the session is kept.</summary>
    private static async Task<string> Enter()
    {
        string? user = Account.AccountNamed(ById<Dom.HTMLInputElement>("username").value);
        if (user == null)
        {
            return Entry.Other;
        }

        object? altcha = Typed(ById<object>("form"), "altcha");
        if (altcha == null || !Js.Truthy(altcha))
        {
            return Unproved;
        }

        string wrong = await Disproved(altcha);
        if (wrong == "")
        {
            wrong = await Entry.SignInAs(user, ById<Dom.HTMLInputElement>("password").value, Unkept);
        }

        // One try per solved challenge, as on /join: the widget starts over at
        // its form's reset event, and what is typed stays
        if (wrong != "")
        {
            StartOver(ById<object>("form"));
        }

        return wrong;
    }

    /// <summary>Presses `button` for as long as `work` lasts, then goes to the village, or says in `note` why not.</summary>
    private static async Task Press(Dom.HTMLButtonElement button, string words, Dom.HTMLElement note, Func<Task<string>> work)
    {
        string before = Js.As<string>(button.textContent);
        note.textContent = "";
        button.disabled = true;
        button.textContent = words;
        string wrong = await work();
        if (wrong == "")
        {
            GoTo(Village);
            return;
        }

        note.textContent = wrong;
        button.disabled = false;
        button.textContent = before;
    }

    /// <summary>To be called once the page is read: the scripts of login.html are at its end.</summary>
    public static void Start()
    {
        Listen(ById<object>("username"), "input", (e) =>
        {
            string? user = Account.AccountNamed(ById<Dom.HTMLInputElement>("username").value);
            ById<Dom.HTMLElement>("mxid").textContent = user == null ? "" : "@" + user + ":" + Account.Server;
        });
        Listen(ById<object>("form"), "submit", (e) =>
        {
            e.preventDefault();
            Dom.HTMLButtonElement submit = ById<Dom.HTMLButtonElement>("submit");
            if (!submit.disabled)
            {
                NetPage.Loose(Press(submit, "Signing in…", ById<Dom.HTMLElement>("msg"), Enter));
            }
        });
        Listen(ById<object>("sign-out"), "click", (e) =>
        {
            NetPage.Loose(Press(ById<Dom.HTMLButtonElement>("sign-out"), "Signing out…", ById<Dom.HTMLElement>("sign-out-msg"), Entry.Leave));
        });

        Session? signedIn = Account.OwnSession();
        ById<Dom.HTMLElement>("signed-in-as").textContent = signedIn == null ? "" : signedIn.UserId;
        ById<Dom.HTMLElement>("signed-in").hidden = signedIn == null;
        ById<Dom.HTMLElement>("form").hidden = signedIn != null;
    }
}
