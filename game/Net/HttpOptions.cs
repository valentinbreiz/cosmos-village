using Transpose;

namespace Village;

/// <summary>What is asked of `fetch` with an address: only the keys that are set are there.</summary>
[ObjectLiteral]
internal sealed class HttpOptions
{
    [Name("method")] public string? Method;
    [Name("headers")] public object? Headers;
    [Name("body")] public object? Body;
    [Name("cache")] public string? Cache;
    [Name("credentials")] public string? Credentials;
    [Name("referrerPolicy")] public string? ReferrerPolicy;
    [Name("redirect")] public string? Redirect;
    [Name("signal")] public object? Signal;
}
