using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>Pictures, films and the frames of other sites. Each is one JavaScript expression.</summary>
internal static class Media
{
    // --- pictures and films ---

    [Template("({frame}.src = {address})")] public static extern void SetSource(object frame, string? address);
    [Template("({frame}.width = {width})")] public static extern void SetWidth(object frame, double width);
    [Template("({frame}.height = {height})")] public static extern void SetHeight(object frame, double height);
    [Template("({image}.alt = {words})")] public static extern void SetAlt(object image, string words);
    [Template("({image}.loading = \"lazy\")")] public static extern void Lazy(object image);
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
    [Template("({film}.paused && {film}.play().catch(() => {}))")] public static extern void PlayOn(object film);
    [Template("URL.createObjectURL({blob})")] public static extern string AddressOf(object blob);

    // --- frames ---

    [Template("({frame}.allow = {what})")] public static extern void Allow(object frame, string what);
    [Template("({frame}.referrerPolicy = {policy})")] public static extern void Referrer(object frame, string policy);
    [Template("({frame}.sandbox = {what})")] public static extern void Sandbox(object frame, string what);

    /// <summary>The picture at that address of the village, decoded, or null when it does not come. The engine has it already, as a rule.</summary>
    public static async Task<Photo?> Fetch(string address)
    {
        try
        {
            Table<string, string> found = await Atlas.ResolvePreviewImages(Rows.Of<string?>(address));
            Photo image = new Photo();
            SetSource(image, found.Get(address));
            await Decode(image);
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }
}
