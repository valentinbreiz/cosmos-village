using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What is asked of `fetch` with an address: only the keys that are set are there.</summary>
[ObjectLiteral]
internal sealed class HttpOptions
{
    [Name("method")] public string? Method;
    [Name("headers")] public object? Headers;
    [Name("body")] public object? Body;
    [Name("cache")] public string? Cache;
    [Name("credentials")] public string? Credentials;
    [Name("referrerPolicy")] public string? ReferrerPolicy;
    [Name("redirect")] public string? Redirect;
    [Name("signal")] public object? Signal;
}

/// <summary>What `fetch` gives. Its promises are seen as tasks: see NetPage.</summary>
[External, Name("Response")]
internal sealed class HttpAnswer
{
    private extern HttpAnswer();
    [Name("ok")] public extern bool Ok { get; }
    [Name("status")] public extern int Status { get; }
    [Template("{this}.headers.get({name})")] public extern string? Header(string name);
    [Name("json")] public extern Task<object?> Json();
    [Name("text")] public extern Task<string> Text();
    [Name("blob")] public extern Task<PastedFile> Blob();
}

/// <summary>A URL, once read.</summary>
[External, Name("URL")]
internal sealed class WebAddress
{
    [Template("new URL({address})")] public extern WebAddress(string address);
    [Name("protocol")] public extern string Protocol { get; }
    [Name("hostname")] public extern string Hostname { get; }
    [Name("username")] public extern string Username { get; }
    [Name("password")] public extern string Password { get; }
    [Name("search")] public extern string Search { get; }
    [Name("hash")] public extern string Hash { get; }
    [Name("origin")] public extern string Origin { get; }
    [Name("pathname")] public extern string Pathname { get; }
    [Name("href")] public extern string Href { get; }
}

/// <summary>What a regular expression found: its groups by number, a missing one is null.</summary>
[External, Name("Array")]
internal sealed class Found
{
    private extern Found();
    [Name("index")] public extern int Index { get; }
    [Template("{this}[{group}]")] public extern string? Group(int group);
}

/// <summary>
/// What the network's part asks of the browser. Each is one JavaScript expression.
/// A promise of the browser is seen here as a Task, to be awaited and nothing else:
/// `await` takes it as it is, without a step more than the JavaScript has.
/// </summary>
internal static class NetPage
{
    [Template("fetch({address}, {options})")] public static extern Task<HttpAnswer> Fetch(object address, HttpOptions options);
    [Template("AbortSignal.timeout({ms})")] public static extern object Timeout(double ms);
    /// <summary>Whichever comes first: that long, or `signal` when there is one.</summary>
    [Template("AbortSignal.any([AbortSignal.timeout({ms}), ...({signal} ? [{signal}] : [])])")] public static extern object TimeoutOr(double ms, Dom.AbortSignal? signal);
    [Template("({ \"Content-Type\": \"application/json\" })")] public static extern object JsonHeaders();
    /// <summary>Those headers and the token's: made for one request, and kept nowhere.</summary>
    [Template("({ ...{headers}, Authorization: \"Bearer \" + {token} })")] public static extern object Bearer(object? headers, string token);
    [Template("URL.createObjectURL({blob})")] public static extern string AddressOf(PastedFile blob);
    [Template("URL.revokeObjectURL({address})")] public static extern void LetGo(string address);
    [Template("encodeURIComponent({text})")] public static extern string Encoded(string text);

    [Template("globalThis.localStorage")] public static extern SiteStorage Storage();
    [Template("navigator")] public static extern BrowserSeen Browser();

    /// <summary>{}: a plain object with nothing in it.</summary>
    [Template("({})")] public static extern T Nothing<T>();
    /// <summary>`===`, for what the network says, whose type is not known.</summary>
    [Template("({a} === {b})")] public static extern bool Same(object? a, object? b);
    /// <summary>Whether that is undefined: null is not.</summary>
    [Template("({x} === undefined)")] public static extern bool Missing(object? x);
    /// <summary>A plain object, and no array.</summary>
    [Template("((x) => typeof x === \"object\" && x !== null && !Array.isArray(x))({x})")] public static extern bool IsRecord(object? x);
    [Template("Object.hasOwn({item}, {key})")] public static extern bool Owns(object item, object? key);
    /// <summary>A field by a name C# has no word for, of something that may not be there.</summary>
    [Template("{item}?.[{key}]")] public static extern object? Of(object? item, string key);

    [Template("{text}.trim()")] public static extern string Trim(string text);
    [Template("{text}.trimEnd()")] public static extern string TrimEnd(string text);
    [Template("{text}.toLowerCase()")] public static extern string Lower(string text);
    [Template("{text}.slice({from})")] public static extern string From(string text, int from);
    [Template("{text}.slice({from}, {to})")] public static extern string Slice(string text, int from, int to);
    [Template("{text}.replace({what}, {with})")] public static extern string Replace(string text, es5.RegExp what, string with);
    [Template("{text}.includes({part})")] public static extern bool Holds(string text, string part);
    /// <summary>One unit of a text, as text[at].</summary>
    [Template("{text}[{at}]")] public static extern string LetterAt(string text, int at);
    [Template("{text}.normalize()")] public static extern string Normal(string text);
    [Template("{text}.toWellFormed()")] public static extern string WellFormed(string text);
    [Template("({x}).toString(36)")] public static extern string Base36(double x);
    [Template("{pattern}.test({text})")] public static extern bool Fits(es5.RegExp pattern, string? text);
    [Template("{pattern}.exec({text})")] public static extern Found? Find(es5.RegExp pattern, string text);

    [Template("document.visibilityState")] public static extern string Shown();
    [Template("document.addEventListener({type}, {then})")] public static extern void ListenPage(string type, Action then);
    /// <summary>An address beside the page, as new URL(name, import.meta.url) is for a script beside it.</summary>
    [Template("new URL({name}, document.baseURI)")] public static extern object Beside(string name);
    [Template("clearTimeout({id})")] public static extern void Forget(int? id);

    /// <summary>
    /// Nobody waits for that one. What goes wrong in it is told by the browser,
    /// as for a promise nobody caught: a task alone would keep it to itself.
    /// </summary>
    [Template("Transpose.toPromise({task})")] public static extern void Loose(Task task);
}
