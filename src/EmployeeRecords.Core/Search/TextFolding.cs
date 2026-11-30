using System.Text;

namespace EmployeeRecords.Core.Search;

public static class TextFolding
{
    private static readonly Dictionary<char, char> VietnameseMap = BuildMap();

    public static string Fold(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var builder = new StringBuilder(text.Length);
        var lastWasSpace = true;
        foreach (var raw in text.ToLowerInvariant())
        {
            if (raw is >= '̀' and <= 'ͯ')
                continue;

            var c = VietnameseMap.GetValueOrDefault(raw, raw);
            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace)
                    builder.Append(' ');
                lastWasSpace = true;
                continue;
            }

            builder.Append(c);
            lastWasSpace = false;
        }

        return builder.ToString().TrimEnd();
    }

    private static Dictionary<char, char> BuildMap()
    {
        var groups = new Dictionary<char, string>
        {
            ['a'] = "àáạảãâầấậẩẫăằắặẳẵ",
            ['e'] = "èéẹẻẽêềếệểễ",
            ['i'] = "ìíịỉĩ",
            ['o'] = "òóọỏõôồốộổỗơờớợởỡ",
            ['u'] = "ùúụủũưừứựửữ",
            ['y'] = "ỳýỵỷỹ",
            ['d'] = "đ",
        };

        var map = new Dictionary<char, char>();
        foreach (var (plain, accented) in groups)
            foreach (var c in accented)
                map[c] = plain;
        return map;
    }
}
