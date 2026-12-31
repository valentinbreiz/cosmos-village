using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>What a browser keeps for a site: localStorage.</summary>
[External, Name("Storage")]
public sealed class SiteStorage
{
    private extern SiteStorage();
    [Name("getItem")] public extern string? Get(string key);
    [Name("setItem")] public extern void Set(string key, string value);
    [Name("removeItem")] public extern void Drop(string key);
}

public static partial class Account
{
    /// <summary>What the rules of a name, a token and an address are written with: the regular expressions of the browser.</summary>
    private static class Own
    {
        private static readonly es5.RegExp s_userId = new es5.RegExp(@"^@[^\s:]+:[^\s]+$", "u");
        /// <summary>What a header can carry.</summary>
        private static readonly es5.RegExp s_token = new es5.RegExp(@"^[\x21-\x7e]+$");
        /// <summary>What the village's own server may be shown: the letters of a token, and not too many.</summary>
        private static readonly es5.RegExp s_openId = new es5.RegExp(@"^[A-Za-z0-9._~+/=-]{1,512}$");
        private static readonly es5.RegExp s_mxc = new es5.RegExp(@"^mxc:\/\/([A-Za-z0-9.-]+(?::\d{1,5})?|\[[0-9A-Fa-f:.]+\](?::\d{1,5})?)\/([A-Za-z0-9_-]+)$");
        /// <summary>
        /// Not drawn, or drawn to mislead: controls, the marks that turn the
        /// direction of text around, the space of no width. The joiners that
        /// scripts and emoji need (U+200C, U+200D) stay.
        /// </summary>
        private static readonly es5.RegExp s_unseen = new es5.RegExp(@"[\u0000-\u001f\u007f-\u009f\u200b\u200e\u200f\u2028-\u202e\u2060-\u2069\ufeff]", "gu");
        private static readonly es5.RegExp s_spaces = new es5.RegExp(@"\s+", "gu");
        private static readonly es5.RegExp s_twoSpaces = new es5.RegExp(" {2,}", "g");
        private static readonly es5.RegExp s_lastSlashes = new es5.RegExp(@"\/+$");
        private static readonly es5.RegExp s_named = new es5.RegExp(@"^@?([^\s:@]+)(?::(\S+))?$", "u");

        /// <summary>@name:server.</summary>
        public static bool IsUserId(string text) => NetPage.Fits(s_userId, text);
        public static bool IsToken(string text) => NetPage.Fits(s_token, text);
        public static bool IsOpenId(string text) => NetPage.Fits(s_openId, text);
        public static string WithoutLastSlashes(string path) => NetPage.Replace(path, s_lastSlashes, "");

        /// <summary>The server and the id of an mxc://server/id, or null.</summary>
        public static Rows<string>? PartsOf(string mxc)
        {
            Found? found = NetPage.Find(s_mxc, mxc);
            return found == null ? null : Rows.Of(Js.As<string>(found.Group(1)), Js.As<string>(found.Group(2)));
        }

        /// <summary>The name and the server of `ada` or `@ada:server`: the second is null for the first. Null for neither.</summary>
        public static Rows<string?>? Named(string typed)
        {
            Found? found = NetPage.Find(s_named, typed);
            return found == null ? null : Rows.Of(found.Group(1), found.Group(2));
        }

        /// <summary>One space for each run of any, and nothing that is not seen.</summary>
        public static string Plain(string text)
        {
            text = NetPage.Replace(text, s_spaces, " ");
            text = NetPage.Replace(text, s_unseen, "");
            return NetPage.Replace(text, s_twoSpaces, " ");
        }
    }
}
