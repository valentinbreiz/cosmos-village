using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the page itself asks of the browser, where a binding of Transpose.Core has no exact form of it. Each is one JavaScript expression. An element that stands twice in one is to be given as a local.</summary>
internal static class HostPage
{
    // --- elements ---

    /// <summary>The first one, which is there.</summary>
    [Template("document.querySelector({selectors})")] public static extern Dom.HTMLElement First(string selectors);
    [Template("{element}.append({part})")] public static extern void Append(object element, object part);
    /// <summary>Words, as words: nothing in them is read as HTML.</summary>
    [Template("{element}.append({words})")] public static extern void Write(object element, string words);
    [Template("{element}.append({words}, {part})")] public static extern void WriteThen(object element, string words, object part);
    [Template("{element}.append({one}, {two})")] public static extern void AppendBoth(object element, object one, object two);
    [Template("{element}.prepend({part})")] public static extern void Prepend(object element, object part);
    [Template("{element}.after({other})")] public static extern void After(object element, object other);
    [Template("{element}.replaceChildren()")] public static extern void Empty(object element);
    [Template("{element}.replaceChildren({child})")] public static extern void Fill(object element, object child);
    [Template("{element}.replaceWith({part})")] public static extern void Replace(object element, object part);
    [Template("Array.from({element}.childNodes)")] public static extern Rows<object> Parts(object element);
    [Template("{part}.remove()")] public static extern void Remove(object part);
    [Template("{element}.isConnected")] public static extern bool IsThere(object element);
    /// <summary>What stands in an element of the page, copied, to stand elsewhere.</summary>
    [Template("{element}.cloneNode(true)")] public static extern object Copy(object element);
    [Template("delete {element}.dataset[{name}]")] public static extern void DropData(object element, string name);
    [Template("{element}.focus()")] public static extern void FocusAndShow(object element);
    /// <summary>The first line of the log but for the one whose video plays.</summary>
    [Template("{log}.querySelector(\":scope > li:not([data-playing])\")")] public static extern Dom.HTMLElement Oldest(object log);
    [Template("({element}.scrollTop = {element}.scrollHeight)")] public static extern void ScrollToEnd(object element);

    // --- events ---

    [Template("addEventListener({type}, {then})")] public static extern void ListenAll(string type, Action<Dom.Event> then);
    [Template("addEventListener({type}, {then}, true)")] public static extern void ListenFirst(string type, Action<Dom.Event> then);
    [Template("removeEventListener({type}, {then}, true)")] public static extern void UnlistenFirst(string type, Action<Dom.Event> then);
    [Template("{element}.addEventListener({type}, {then}, { once: true })")] public static extern void Once(object element, string type, Action then);
    [Template("{e}.target")] public static extern object? Aim(Dom.Event e);
    /// <summary>That element or the first above it that is one of those, or null.</summary>
    [Template("({target} instanceof Element ? {target}.closest({selectors}) : null)")] public static extern object? Closest(object? target, string selectors);
    [Template("({target} instanceof Element && {target}.matches({selectors}))")] public static extern bool IsOne(object? target, string selectors);
    [Template("({e}.ctrlKey || {e}.metaKey || {e}.altKey)")] public static extern bool IsShortcut(Dom.KeyboardEvent e);
    /// <summary>Of a "storage" event: what changed, or null for all of it.</summary>
    [Template("{e}.key")] public static extern string? KeptKey(Dom.Event e);
    [Template("{e}.persisted")] public static extern bool IsPersisted(Dom.Event e);
    [Template("{e}.clipboardData")] public static extern Dom.DataTransfer? Clipboard(Dom.Event e);

    // --- pictures and films ---

    [Template("({frame}.src = {address})")] public static extern void SetSource(object frame, string address);
    [Template("({frame}.width = {width})")] public static extern void SetWidth(object frame, double width);
    [Template("({frame}.height = {height})")] public static extern void SetHeight(object frame, double height);
    [Template("({image}.alt = {words})")] public static extern void SetAlt(object image, string words);
    /// <summary>Played without a sound, by itself, over and over, in its place.</summary>
    [Template("({film}.muted = {film}.autoplay = {film}.loop = {film}.playsInline = true, {film}.preload = \"auto\")")] public static extern void Loop(object film);
    /// <summary>Drawn at once with the rest of the page, not a moment later.</summary>
    [Template("({image}.decoding = \"sync\")")] public static extern void DrawAtOnce(object image);
    [Template("(!!{image}.decode)")] public static extern bool CanDecode(object image);
    [Template("{image}.decode().then(() => true, () => false)")] public static extern Task<bool> Decoded(object image);
    /// <summary>The size of an image once it is read, or null for what is no picture.</summary>
    [Template("{image}.decode().then(() => [{image}.naturalWidth, {image}.naturalHeight], () => null)")] public static extern Task<Rows<double>?> SizeOf(object image);
    [Template("{image}.decode()")] public static extern Task Decode(object image);
    [Template("({frame}.naturalWidth || {frame}.videoWidth)")] public static extern double WidthOf(object frame);
    [Template("({frame}.naturalHeight || {frame}.videoHeight)")] public static extern double HeightOf(object frame);
    [Template("Array.from(document.querySelectorAll({selectors}))")] public static extern Rows<object> Films(string selectors);
    [Template("({film}.paused && {film}.play().catch(() => {}))")] public static extern void PlayOn(object film);
    /// <summary>Whether the browser says nobody touched the page yet. One that says nothing of it is no.</summary>
    [Template("(navigator.userActivation?.hasBeenActive === false)")] public static extern bool IsUntouched();
    [Template("URL.createObjectURL({blob})")] public static extern string AddressOf(object blob);
    /// <summary>Tells which lines come into sight: { target, isIntersecting } each.</summary>
    [Template("new IntersectionObserver((entries) => { for (const { target, isIntersecting } of entries) if (isIntersecting) ({then})(target); })")]
    public static extern HostWatcher WatchSight(Action<object> then);
    /// <summary>The time of the last frame: the same for all that is drawn in one.</summary>
    [Template("document.timeline.currentTime")] public static extern double? FrameTime();
    [Template("requestAnimationFrame({then})")] public static extern void NextFrame(Action then);
    [Template("Object.assign({element}.style, { transform: {transform}, width: {width}, height: {height}, zIndex: {over} })")]
    public static extern void Lay(object element, string transform, string width, string height, double over);

    // --- a frame of YouTube's ---

    [Template("({frame}.allow = {what})")] public static extern void Allow(object frame, string what);
    [Template("({frame}.referrerPolicy = {policy})")] public static extern void Referrer(object frame, string policy);
    [Template("({frame}.sandbox = {what})")] public static extern void Sandbox(object frame, string what);

    // --- the window ---

    [Template("document.documentElement.dataset.build")] public static extern string? Build();
    [Template("location.reload()")] public static extern void Reload();
    [Template("location.href")] public static extern string Here();
    [Template("document.activeElement")] public static extern object? Active();
    [Template("innerWidth")] public static extern double Wide();
    [Template("innerHeight")] public static extern double High();
    /// <summary>What the browser says of it, or else its name: whether it is a phone's.</summary>
    [Template("(navigator.userAgentData?.mobile ?? /Android|iPhone|iPad|iPod/.test(navigator.userAgent))")] public static extern bool IsPhone();
    /// <summary>The test village.css uses for its hint.</summary>
    [Template("matchMedia(\"(hover: none) and (pointer: coarse)\").matches")] public static extern bool IsTouched();
    [Template("(document.visibilityState === \"visible\")")] public static extern bool IsShown();
    [Template("document.addEventListener(\"visibilitychange\", {then})")] public static extern void WhenSeen(Action then);
    /// <summary>The live server's address, beside the page.</summary>
    [Template("((address) => { address.protocol = address.protocol === \"https:\" ? \"wss:\" : \"ws:\"; return address.href; })(new URL(\"live\", document.baseURI))")]
    public static extern string LiveAddress();
    /// <summary>That answer, or null once so long has passed without it.</summary>
    [Template("Promise.race([Transpose.toPromise({asked}), new Promise((resolve) => setTimeout(resolve, {ms}, null))])")]
    public static extern Task<Identity?> Within(Task<Identity> asked, double ms);
    /// <summary>What went wrong, as the browser threw it: under an Exception of C# there is an Error of its own.</summary>
    [Template("console.error(\"village:\", {error}.errorStack ?? {error})")] public static extern void Complain(object error);

    // --- values ---

    [Template("Date.parse({text})")] public static extern double DateOf(string? text);
    [Template("/^https:\\/\\//.test({address})")] public static extern bool IsSafe(string? address);
    [Template("{text}.trim()")] public static extern string Trim(string text);
    /// <summary>A number, seen as anything: C# would wrap it in an object of its own.</summary>
    [Template("{x}")] public static extern object Raw(double x);
    [Template("Object.fromEntries({ids}.map((id) => [id, \"\"]))")] public static extern object Unnamed(Rows<string> ids);
    /// <summary>Whether that hand holds the thing one sees far with, as the scene has it.</summary>
    [Template("({worn}.hand === {things}?.far)")] public static extern bool HoldsFar(Outfit worn, ThingBook? things);
}

/// <summary>An IntersectionObserver.</summary>
[External, Name("Object")]
internal sealed class HostWatcher
{
    private extern HostWatcher();
    [Name("observe")] public extern void Observe(object element);
    [Name("unobserve")] public extern void Unobserve(object element);
}
