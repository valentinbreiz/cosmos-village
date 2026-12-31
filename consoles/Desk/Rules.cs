using System;
using System.IO;

namespace Village;

/// <summary>The rules of names, tokens and addresses, that Platform/Net/AccountRules.cs has without the regular expressions of the page: FILE of tests/rules.mjs says what the site's give.</summary>
internal static class Rules
{
    public static int Run(string file)
    {
        Rows<object?> all = (Rows<object?>)Json.Read(File.ReadAllBytes(file))!;
        int wrong = 0;
        for (int i = 0; i < all.Count; i++)
        {
            IRows one = (IRows)all[i]!;
            string what = (string)one.ItemAt(0)!;
            object? with = one.ItemAt(1), expected = one.ItemAt(2), said = what switch
            {
                "shownName" => Account.ShownName(with, "@ada:x"),
                "shownBy" => Account.ShownName(null, (string)with!),
                "oneLine" => Account.OneLine(with, 20),
                "accountNamed" => Account.AccountNamed(with),
                "homeserver" => Account.Homeserver(with),
                "thumbnail" => Account.Thumbnail("https://m.example", with),
                "original" => Account.Original("https://m.example", with),
                "encoded" => NetPage.Encoded((string)with!),
                "date" => NetPage.DateOf((string)with!) is double date && double.IsNaN(date) ? null : NetPage.DateOf((string)with!),
                "json" => Json.Text(with),
                "links" => Links.In((string)with!).Map(link => link.At + "-" + link.End).Join(","),
                "own" => Kept((string?)with),
                _ => throw new InvalidOperationException(what),
            };
            if (!Equals(said, expected))
            {
                wrong++;
                if (wrong <= 20)
                {
                    Console.WriteLine($"WRONG {what} of {Json.Text(with)}: {Json.Text(said)} for {Json.Text(expected)}");
                }
            }
        }

        Console.WriteLine($"rules: {all.Count - wrong} the same, {wrong} different");
        return wrong == 0 ? 0 : 1;
    }

    private static string? Kept(string? text)
    {
        SiteStorage.Path = Path.GetTempFileName();
        SiteStorage storage = new SiteStorage();
        if (text != null)
        {
            storage.Set(Account.OwnKey, text);
        }

        Session? session = Account.OwnSession(storage);
        File.Delete(SiteStorage.Path);
        return session == null ? null : session.UserId + " " + session.AccessToken + " " + session.Homeserver;
    }
}
