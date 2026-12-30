using System;
using Transpose;

namespace Village;

public static partial class Cinema
{
    [Template("String({title}).normalize(\"NFKD\").replace(/[\\u0300-\\u036f]/g, \"\").replace(/[\\u2018\\u2019]/g, \"'\").replace(/[\\u2013\\u2014|]/g, \"-\").toUpperCase()")]
    private static extern string Capitals(object title);
    [Template("{text}.replace(/ +/g, \" \").replace(/^[ -]+|[ -]+$/g, \"\").slice(0, 120)")]
    private static extern string Tidy(string text);
}
