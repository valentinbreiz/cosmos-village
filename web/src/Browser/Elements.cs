using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The elements of the page, where a binding of Transpose.Core has no exact form of what is asked. Each is one JavaScript expression: an element that stands twice in one is to be given as a local.</summary>
internal static class Elements
{
    // --- finding and making ---

    /// <summary>The element of the page that has that id, seen as that type.</summary>
    [Template("document.getElementById({id})")] public static extern T ById<T>(string id);
    /// <summary>The first one, which is there.</summary>
    [Template("document.querySelector({selectors})")] public static extern Dom.HTMLElement First(string selectors);
    [Template("Array.from(document.querySelectorAll({selectors}))")] public static extern Rows<T> All<T>(string selectors);
    [Template("document.createElement({tag})")] public static extern T Make<T>(string tag);
    /// <summary>What stands in an element of the page, copied, to stand elsewhere.</summary>
    [Template("{element}.cloneNode(true)")] public static extern object Copy(object element);

    // --- what is in one ---

    [Template("{element}.append({part})")] public static extern void Append(object element, object part);
    /// <summary>Words, as words: nothing in them is read as HTML.</summary>
    [Template("{element}.append({words})")] public static extern void Write(object element, string words);
    [Template("{element}.append({words}, {part})")] public static extern void WriteThen(object element, string words, object part);
    [Template("{element}.append({one}, {two})")] public static extern void AppendBoth(object element, object one, object two);
    [Template("{element}.append(...{children})")] public static extern void AppendAll<T>(object element, Rows<T> children);
    [Template("{element}.prepend({part})")] public static extern void Prepend(object element, object part);
    [Template("{element}.after({other})")] public static extern void After(object element, object other);
    [Template("{element}.replaceChildren(...{children})")] public static extern void Fill<T>(object element, Rows<T> children);
    [Template("{element}.replaceChildren({child})")] public static extern void FillWith(object element, object child);
    [Template("{element}.replaceChildren()")] public static extern void Empty(object element);
    [Template("{element}.replaceWith({part})")] public static extern void Replace(object element, object part);
    [Template("{part}.remove()")] public static extern void Remove(object part);
    [Template("Array.from({element}.children)")] public static extern Rows<Dom.HTMLElement> Children(object element);
    [Template("Array.from({element}.childNodes)")] public static extern Rows<object> Parts(object element);
    [Template("{element}.isConnected")] public static extern bool IsThere(object element);
    /// <summary>The first line of the log but for the one whose video plays.</summary>
    [Template("{log}.querySelector(\":scope > li:not([data-playing])\")")] public static extern Dom.HTMLElement Oldest(object log);
    [Template("({element}.scrollTop = {element}.scrollHeight)")] public static extern void ScrollToEnd(object element);

    // --- what is said of one ---

    /// <summary>A data-* of an element that has it.</summary>
    [Template("{element}.dataset[{name}]")] public static extern string Data(object element, string name);
    [Template("({element}.dataset[{name}] = {value})")] public static extern void SetData(object element, string name, string value);
    [Template("delete {element}.dataset[{name}]")] public static extern void DropData(object element, string name);
    /// <summary>An attribute that says "true" or "false".</summary>
    [Template("{element}.setAttribute({name}, String({yes}))")] public static extern void Mark(object element, string name, bool yes);
    /// <summary>An attribute without a value, there or not.</summary>
    [Template("{element}.toggleAttribute({name}, {on})")] public static extern void Toggle(object element, string name, bool on);
    [Template("({element}.style[{side}] = {value})")] public static extern void Style(object element, string side, string value);
    [Template("getComputedStyle({element}).gridTemplateColumns.split(\" \").length")] public static extern int Columns(Dom.Element element);

    // --- where it is ---

    [Template("{element}.getBoundingClientRect()")] public static extern Bounds Room(object element);
    /// <summary>Whether that is an element, itself or something above it one of those.</summary>
    [Template("({target} instanceof Element && !!{target}.closest({selectors}))")] public static extern bool IsIn(object? target, string selectors);
    /// <summary>That element or the first above it that is one of those, or null.</summary>
    [Template("({target} instanceof Element ? {target}.closest({selectors}) : null)")] public static extern object? Closest(object? target, string selectors);
    [Template("({target} instanceof Element && {target}.matches({selectors}))")] public static extern bool IsOne(object? target, string selectors);
    /// <summary>The keys go to that element, and the page does not scroll to it.</summary>
    [Template("{element}.focus({ preventScroll: true })")] public static extern void Focus(object element);
    [Template("{element}.focus()")] public static extern void FocusAndShow(object element);
    [Template("document.activeElement")] public static extern object? Active();
    [Template("{element}.requestFullscreen?.().catch(() => {})")] public static extern void FillScreen(object element);
}
