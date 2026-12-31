using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What happens on the page, and who hears it. Each is one JavaScript expression.</summary>
internal static class Events
{
    // --- of an element ---

    [Template("{element}.addEventListener({type}, {then})")] public static extern void Listen(object element, string type, Action<Dom.Event> then);
    [Template("{element}.addEventListener({type}, {then})")] public static extern void Listen(object element, string type, Action then);
    [Template("{element}.addEventListener(\"keydown\", {then})")] public static extern void ListenKeys(object element, Action<Dom.KeyboardEvent> then);
    [Template("{element}.addEventListener({type}, {then}, { once: true })")] public static extern void Once(object element, string type, Action then);

    // --- of the window ---

    /// <summary>The window's own listeners. `first`: before whoever listens under it.</summary>
    [Template("globalThis.addEventListener({type}, {then}, {first})")] public static extern void ListenAll(string type, Action<Dom.Event> then, bool first = false);
    [Template("addEventListener({type}, {then})")] public static extern void ListenAll(string type, Action then);
    [Template("removeEventListener({type}, {then}, true)")] public static extern void UnlistenFirst(string type, Action<Dom.Event> then);
    [Template("addEventListener(\"message\", {then})")] public static extern void ListenMessages(Action<Dom.MessageEvent> then);
    /// <summary>Before whatever is on the page hears it.</summary>
    [Template("addEventListener(\"keydown\", {then}, true)")] public static extern void ListenKeysFirst(Action<Dom.KeyboardEvent> then);

    // --- of one ---

    [Template("{e}.target")] public static extern Dom.HTMLElement Aim(Dom.Event e);
    [Template("({e}.ctrlKey || {e}.metaKey || {e}.altKey)")] public static extern bool IsShortcut(Dom.KeyboardEvent e);
    /// <summary>Of a "storage" event: what changed, or null for all of it.</summary>
    [Template("{e}.key")] public static extern string? KeptKey(Dom.Event e);
    [Template("{e}.persisted")] public static extern bool IsPersisted(Dom.Event e);
    [Template("{e}.clipboardData")] public static extern Dom.DataTransfer? Clipboard(Dom.Event e);

    /// <summary>Whether whoever presses that key writes, or is in a dialog.</summary>
    public static bool IsTyping(Dom.KeyboardEvent e) => Elements.IsIn(e.target, "input, textarea, select, dialog, [contenteditable]");
}
