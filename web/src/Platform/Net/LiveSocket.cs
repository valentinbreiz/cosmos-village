using System;
using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>The connection itself, as the browser has it.</summary>
[External, Name("WebSocket")]
internal sealed class LiveSocket
{
    [Template("new WebSocket({address})")] public extern LiveSocket(string address);
    /// <summary>1: open.</summary>
    [Name("readyState")] public extern int ReadyState { get; }
    [Name("binaryType")] public extern string BinaryType { get; set; }
    [Name("onopen")] public extern Action OnOpen { get; set; }
    [Name("onmessage")] public extern Action<LiveEvent> OnMessage { get; set; }
    [Name("onclose")] public extern Action OnClose { get; set; }
    [Name("send")] public extern void Send(string text);
    [Name("close")] public extern void Close();
}

/// <summary>What the connection asks of the page and of the window, where there is one.</summary>
internal static class LivePage
{
    [Template("globalThis.addEventListener?.({type}, {then})")] public static extern void Listen(string type, Action<LiveEvent> then);
    [Template("globalThis.removeEventListener?.({type}, {then})")] public static extern void Unlisten(string type, Action<LiveEvent> then);
    [Template("globalThis.document?.addEventListener({type}, {then})")] public static extern void ListenPage(string type, Action then);
    [Template("globalThis.document?.removeEventListener({type}, {then})")] public static extern void UnlistenPage(string type, Action then);
    [Template("(globalThis.document?.visibilityState === \"visible\")")] public static extern bool IsShown();
    /// <summary>Whether a next frame will be drawn.</summary>
    [Template("(globalThis.document?.visibilityState === \"visible\" && !!globalThis.requestAnimationFrame)")] public static extern bool Draws();
    [Template("requestAnimationFrame({then})")] public static extern void NextFrame(Action then);
    [Template("({data} instanceof ArrayBuffer)")] public static extern bool IsBuffer(object? data);
    /// <summary>The first four bytes, the highest first.</summary>
    [Template("new DataView({buffer}).getUint32(0)")] public static extern double FirstNumber(es5.ArrayBuffer buffer);
}
