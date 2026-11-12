using System.Text;

namespace PCL.Core.Minecraft;

public sealed class OptionsTxtUpdateResult {

    public string CurrentLanguage { get; init; } = "none";
    public string RequiredLanguage { get; init; } = "none";
    public bool LanguageChanged { get; init; }

}

/// <summary>
/// 更新 options.txt 的语言与全屏设置。
/// </summary>
public static class OptionsTxtUpdater {

    public static OptionsTxtUpdateResult Update(
        string path,
        bool hasSaves,
        bool versionValid,
        int vanillaMajor,
        bool helpChinese,
        int windowType) {
        var values = Read(path);
        var current = values.TryGetValue("lang", out var language) ? language : "none";
        var required = current == "none" || !hasSaves
            ? (helpChinese ? "zh_cn" : "en_us")
            : current.ToLowerInvariant();
        if (!versionValid || vanillaMajor <= 10) {
            required = ToLegacyLanguageCode(required);
        }

        var changed = current != required;
        if (changed) {
            values["lang"] = "-";
            Write(path, values);
            values["lang"] = required;
        }

        if (windowType == 0) {
            values["fullscreen"] = "true";
        } else if (windowType != 1) {
            values["fullscreen"] = "false";
        }
        Write(path, values);
        return new OptionsTxtUpdateResult {
            CurrentLanguage = current,
            RequiredLanguage = required,
            LanguageChanged = changed
        };
    }

    private static Dictionary<string, string> Read(string path) {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!File.Exists(path)) return result;
        foreach (var line in File.ReadAllLines(path, Encoding.UTF8)) {
            var separator = line.IndexOf(':');
            if (separator <= 0) continue;
            result[line.Substring(0, separator)] = line.Substring(separator + 1);
        }
        return result;
    }

    private static void Write(string path, Dictionary<string, string> values) {
        var builder = new StringBuilder();
        foreach (var pair in values) {
            builder.Append(pair.Key).Append(':').Append(pair.Value).Append("\r\n");
        }
        File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
    }

    /// <summary>
    /// 老版本要求 ll_CC 形式（如 zh_cn → zh_CN）。
    /// 值不是两段结构时保持原样——空串、"lzh" 这类短值直接截取会抛异常或产生无效语言码。
    /// </summary>
    public static string ToLegacyLanguageCode(string? lang) {
        if (string.IsNullOrEmpty(lang)) return lang ?? "";
        var parts = lang.Split('_');
        if (parts.Length != 2 || parts[0].Length == 0 || parts[1].Length != 2) return lang;
        return parts[0] + "_" + parts[1].ToUpperInvariant();
    }

}
