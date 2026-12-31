using Transpose;

namespace Village;

/// <summary>The bytes of a picture seen four at a time, a pixel each: a Uint32Array over them.</summary>
[External, Name("Uint32Array")]
internal sealed class WholePixels
{
    [Template("new Uint32Array({bytes}.buffer)")] public extern WholePixels(Bytes bytes);
    [Name("fill")] public extern void Fill(double pixel);
    public extern double this[int index] { get; }
}
