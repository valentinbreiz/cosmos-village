using System;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the club, the cinema, their panels and the arcade ask of the browser that the bindings lack, or have in a form that fights back. One expression each.</summary>
internal static class PlacesPage
{
    [Template("(typeof OffscreenCanvas !== \"undefined\")")] public static extern bool HasOffscreen();
    [Template("new OffscreenCanvas({width}, {height})")] public static extern Surface Offscreen(double width, double height);

    /// <summary>An element of the page, known to be there or null, as the one it is.</summary>
    [Template("document.getElementById({id})"), IgnoreGeneric] public static extern T Find<T>(string id);
    [Template("document.querySelector({selector})")] public static extern Dom.HTMLElement First(string selector);
    [Template("document.createElement({tag})"), IgnoreGeneric] public static extern T Make<T>(string tag);
    [Template("document.activeElement")] public static extern Dom.HTMLElement? Active();
    [Template("matchMedia({query})")] public static extern Dom.MediaQueryList Media(string query);

    [Template("addEventListener({type}, {then})")] public static extern void On(string type, Action then);
    [Template("addEventListener(\"message\", {then})")] public static extern void OnMessage(Action<Dom.MessageEvent> then);
    /// <summary>Before whatever is on the page hears it.</summary>
    [Template("addEventListener(\"keydown\", {then}, true)")] public static extern void OnKeyFirst(Action<Dom.KeyboardEvent> then);
    [Template("{element}.addEventListener({type}, {then})")] public static extern void Hears(this Dom.Element element, string type, Action then);
    [Template("{element}.addEventListener({type}, {then})")] public static extern void HearsEvent(this Dom.Element element, string type, Action<Dom.Event> then);
    [Template("{element}.addEventListener(\"keydown\", {then})")] public static extern void HearsKeys(this Dom.Element element, Action<Dom.KeyboardEvent> then);
    [Template("{e}.target")] public static extern Dom.HTMLElement Aim(this Dom.Event e);

    [Template("{element}.append({child})")] public static extern void Append(this Dom.Element element, Dom.Node child);
    [Template("{element}.append(...{children})"), IgnoreGeneric] public static extern void AppendAll<T>(this Dom.Element element, Rows<T> children);
    [Template("{element}.replaceChildren(...{children})"), IgnoreGeneric] public static extern void Refill<T>(this Dom.Element element, Rows<T> children);
    [Template("{element}.toggleAttribute({name}, {on})")] public static extern void Toggle(this Dom.Element element, string name, bool on);
    [Template("{element}.focus({ preventScroll: true })")] public static extern void FocusInPlace(this Dom.HTMLElement element);
    [Template("{element}.getBoundingClientRect()")] public static extern Dom.DOMRect Rect(this Dom.Element element);
    [Template("({element}.style[{side}] = {value})")] public static extern void Style(this Dom.HTMLElement element, string side, string value);
    [Template("{element}.requestFullscreen?.().catch(() => {})")] public static extern void FillScreen(this Dom.HTMLElement element);
    [Template("document.fullscreenEnabled")] public static extern bool MayFillScreen();
    [Template("getComputedStyle({element}).gridTemplateColumns.split(\" \").length")] public static extern int Columns(Dom.Element element);

    [Template("innerWidth")] public static extern double InnerWidth();
    [Template("innerHeight")] public static extern double InnerHeight();
    [Template("(devicePixelRatio || 1)")] public static extern double PixelRatio();
    /// <summary>An address beside the page, as new URL(name, import.meta.url) has it of a script beside it.</summary>
    [Template("new URL({name}, document.baseURI)")] public static extern Dom.URL Beside(string name);

    [Template("({frame}.allow = {what})")] public static extern void Allow(this Dom.HTMLIFrameElement frame, string what);
    [Template("({element}.referrerPolicy = {policy})")] public static extern void Referrer(this Dom.HTMLElement element, string policy);
    [Template("({frame}.sandbox = {what})")] public static extern void Sandbox(this Dom.HTMLIFrameElement frame, string what);
    [Template("({image}.loading = \"lazy\")")] public static extern void Lazy(this Dom.HTMLImageElement image);

    // setTimeout and its like, whose number is null while nothing waits
    [Template("setTimeout({then}, {ms})")] public static extern double? Later(Action then, double ms);
    [Template("clearTimeout({id})")] public static extern void Forget(double? id);
    [Template("setInterval({then}, {ms})")] public static extern double? Every(Action then, double ms);
    [Template("clearInterval({id})")] public static extern void Stop(double? id);

    [Template("encodeURIComponent({text})")] public static extern string Encode(string text);
    [Template("{text}.trim()")] public static extern string Trim(string text);
}

/// <summary>The bytes of a picture seen four at a time, a pixel each: a Uint32Array over them.</summary>
[External, Name("Uint32Array")]
internal sealed class WholePixels
{
    [Template("new Uint32Array({bytes}.buffer)")] public extern WholePixels(Bytes bytes);
    [Name("fill")] public extern void Fill(double pixel);
    public extern double this[int index] { get; }
}
