using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The window the village is in, and the browser around it. Each is one JavaScript expression.</summary>
internal static class Screen
{
    [Template("innerWidth")] public static extern double Wide();
    [Template("innerHeight")] public static extern double High();
    [Template("(devicePixelRatio || 1)")] public static extern double PixelRatio();
    /// <summary>A question asked of the screen, as a style sheet asks it.</summary>
    [Template("matchMedia({query})")] public static extern Dom.MediaQueryList Asks(string query);
    [Template("document.fullscreenEnabled")] public static extern bool MayFillScreen();
    /// <summary>What the browser says of it, or else its name: whether it is a phone's.</summary>
    [Template("(navigator.userAgentData?.mobile ?? /Android|iPhone|iPad|iPod/.test(navigator.userAgent))")] public static extern bool IsPhone();
    /// <summary>The test village.css uses for its hint.</summary>
    [Template("matchMedia(\"(hover: none) and (pointer: coarse)\").matches")] public static extern bool IsTouched();
    /// <summary>Whether the browser says nobody touched the page yet. One that says nothing of it is no.</summary>
    [Template("(navigator.userActivation?.hasBeenActive === false)")] public static extern bool IsUntouched();
    [Template("(document.visibilityState === \"visible\")")] public static extern bool IsShown();
    [Template("document.addEventListener(\"visibilitychange\", {then})")] public static extern void WhenSeen(Action then);

    // --- frames ---

    [Template("requestAnimationFrame({then})")] public static extern double NextFrame(Action then);
    [Template("cancelAnimationFrame({asked})")] public static extern void ForgetFrame(double asked);
    /// <summary>The time of the last frame: the same for all that is drawn in one.</summary>
    [Template("document.timeline.currentTime")] public static extern double? FrameTime();
    /// <summary>Tells which lines come into sight: { target, isIntersecting } each.</summary>
    [Template("new IntersectionObserver((entries) => { for (const { target, isIntersecting } of entries) if (isIntersecting) ({then})(target); })")]
    public static extern Watcher WatchSight(Action<object> then);
    [Template("Object.assign({element}.style, { transform: {transform}, width: {width}, height: {height}, zIndex: {over} })")]
    public static extern void Lay(object element, string transform, string width, string height, double over);

    // --- the page itself ---

    [Template("document.documentElement.dataset.build")] public static extern string? Build();
    [Template("location.href")] public static extern string Here();
    [Template("location.reload()")] public static extern void Reload();
    /// <summary>The live server's address, beside the page.</summary>
    [Template("((address) => { address.protocol = address.protocol === \"https:\" ? \"wss:\" : \"ws:\"; return address.href; })(new URL(\"live\", document.baseURI))")]
    public static extern string LiveAddress();
    /// <summary>An address beside the page, as new URL(name, import.meta.url) has it of a script beside it.</summary>
    [Template("new URL({name}, document.baseURI)")] public static extern Dom.URL Beside(string name);
    /// <summary>What went wrong, as the browser threw it: under an Exception of C# there is an Error of its own.</summary>
    [Template("console.error(\"village:\", {error}.errorStack ?? {error})")] public static extern void Complain(object error);
}
