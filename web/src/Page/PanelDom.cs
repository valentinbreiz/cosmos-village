using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the panels ask of the page, where a binding of Transpose.Core has no exact form of it. Each is one JavaScript expression.</summary>
internal static class PanelDom
{
    /// <summary>The element of the page that has that id, seen as that type.</summary>
    [Template("document.getElementById({id})")] public static extern T ById<T>(string id);
    [Template("Array.from(document.querySelectorAll({selectors}))")] public static extern Rows<T> All<T>(string selectors);
    [Template("document.createElement({tag})")] public static extern T Make<T>(string tag);
    [Template("{element}.addEventListener({type}, {then})")] public static extern void Listen(object element, string type, Action<Dom.Event> then);
    /// <summary>The window's own listeners. `first`: before whoever listens under it.</summary>
    [Template("globalThis.addEventListener({type}, {then}, {first})")] public static extern void ListenAll(string type, Action<Dom.Event> then, bool first);
    [Template("{element}.replaceChildren(...{children})")] public static extern void Fill(object element, Rows<Dom.HTMLElement> children);
    [Template("Array.from({element}.children)")] public static extern Rows<Dom.HTMLElement> Children(object element);
    /// <summary>A data-* of an element that has it.</summary>
    [Template("{element}.dataset[{name}]")] public static extern string Data(object element, string name);
    [Template("({element}.dataset[{name}] = {value})")] public static extern void SetData(object element, string name, string value);
    /// <summary>An attribute without a value, there or not.</summary>
    [Template("{element}.toggleAttribute({name}, {on})")] public static extern void Toggle(object element, string name, bool on);
    /// <summary>Whether that is an element, itself or something above it one of those.</summary>
    [Template("({target} instanceof Element && !!{target}.closest({selectors}))")] public static extern bool IsIn(object? target, string selectors);
    /// <summary>The keys go to that element, and the page does not scroll to it.</summary>
    [Template("{element}.focus({ preventScroll: true })")] public static extern void Focus(object element);
    [Template("{element}.getBoundingClientRect()")] public static extern Box Room(object element);
    [Template("{text}.trim().toLowerCase()")] public static extern string Searched(string text);
    [Template("{text}.toLowerCase()")] public static extern string Lower(string text);
    [Template("{text}.includes({part})")] public static extern bool Holds(string text, string part);
    [Template("({image}.src = {address})")] public static extern void Load(Photo image, string? address);
    [Template("{image}.decode()")] public static extern es5.Promise<object?> Decode(Photo image);
}
