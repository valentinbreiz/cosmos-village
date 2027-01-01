using System;
using System.Globalization;

namespace Village;

/// <summary>A URL, once read: of the few forms the village asks, http, https, ws and wss. Anything else is refused, as `new URL` does.</summary>
internal sealed class WebAddress
{
    public string Protocol { get; }
    public string Hostname { get; }
    public string Username => "";
    public string Password => "";
    public string Search { get; } = "";
    public string Hash { get; } = "";
    public string Origin { get; }
    public string Pathname { get; }
    public int Port { get; }
    public bool IsSecure => Protocol is "https:" or "wss:";
    /// <summary>With the port, unless it is the usual one.</summary>
    public string Host { get; }
    public string Href => Origin + Pathname + Search + Hash;
    /// <summary>What a request asks for.</summary>
    public string Target => Pathname + Search;

    public WebAddress(string address)
    {
        int colon = address.IndexOf("://", StringComparison.Ordinal);
        Protocol = colon < 0 ? "" : address.Substring(0, colon + 1).ToLowerInvariant();
        if (Protocol is not ("https:" or "http:" or "wss:" or "ws:"))
        {
            throw Wrong();
        }

        foreach (char letter in address)
        {
            if (letter is <= ' ' or > '~' or '\\' or '"' or '<' or '>')
            {
                throw Wrong();
            }
        }

        int from = colon + 3, end = address.AsSpan(from).IndexOfAny('/', '?', '#');
        string host = end < 0 ? address.Substring(from) : address.Substring(from, end), rest = end < 0 ? "/" : address.Substring(from + end);
        int port = IsSecure ? 443 : 80, usual = port, at = host.LastIndexOf(':');
        if (at >= 0)
        {
            if (!int.TryParse(host.AsSpan(at + 1), NumberStyles.None, CultureInfo.InvariantCulture, out port) || port is < 1 or > 65535)
            {
                throw Wrong();
            }

            host = host.Substring(0, at);
        }

        Hostname = host.ToLowerInvariant();
        foreach (char letter in Hostname)
        {
            // No name and password before an @, and no address in brackets
            if (!char.IsAsciiLetterOrDigit(letter) && letter is not ('.' or '-'))
            {
                throw Wrong();
            }
        }

        if (Hostname == "")
        {
            throw Wrong();
        }

        Port = port;
        Host = port == usual ? Hostname : Hostname + ":" + port.ToString(CultureInfo.InvariantCulture);
        Origin = Protocol + "//" + Host;
        int hash = rest.IndexOf('#');
        if (hash >= 0)
        {
            Hash = rest.Substring(hash) == "#" ? "" : rest.Substring(hash);
            rest = rest.Substring(0, hash);
        }

        int search = rest.IndexOf('?');
        if (search >= 0)
        {
            Search = rest.Substring(search) == "?" ? "" : rest.Substring(search);
            rest = rest.Substring(0, search);
        }

        Pathname = rest == "" ? "/" : rest;
    }

    // Not the address: it may be one somebody typed a password in
    private static FormatException Wrong() => new FormatException("No address to ask.");
}
