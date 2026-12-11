using System.Net;
using System.Text.RegularExpressions;

namespace OrderFlow.API.Services;

public static partial class InputSanitizer
{
    [GeneratedRegex(@"<[^>]*>", RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();

    [GeneratedRegex(@"[\u0000-\u001F\u007F]+", RegexOptions.Compiled)]
    private static partial Regex ControlCharRegex();

    public static string SanitizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var withoutControlChars = ControlCharRegex().Replace(value, " ");
        var withoutTags = HtmlTagRegex().Replace(withoutControlChars, string.Empty);
        var decoded = WebUtility.HtmlDecode(withoutTags);
        return HtmlTagRegex().Replace(decoded, string.Empty).Trim();
    }
}
