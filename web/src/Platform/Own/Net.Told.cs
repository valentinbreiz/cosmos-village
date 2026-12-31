using Transpose;

namespace Village;

internal sealed partial class ToldDeed
{
    [Template("({ id: {id}, do: \"throw\", key: {key}, to: [{to}] })")] public static extern ToldDeed Throw(string id, string? key, Rows<double>? to);
    [Template("({ id: {id}, do: \"read\", key: \"book\" })")] public static extern ToldDeed Read(string id);
}
