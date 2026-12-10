using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Frontier
{
    internal static class FrontierLocale
    {
        internal const string English = "en";
        internal const string SimplifiedChinese = "zh-Hans";

        [Serializable] private sealed class Entry
        {
            public string source;
            public string text;
        }

        [Serializable] private sealed class Catalog
        {
            public Entry[] entries;
            public Entry[] patterns;
        }

        private sealed class TextPattern
        {
            internal readonly Regex expression;
            internal readonly string translation;
            internal readonly int arguments;

            internal TextPattern(Entry entry)
            {
                translation = entry.text;
                string pattern = Regex.Escape(entry.source);
                while (pattern.Contains(@"\{" + arguments + "}"))
                {
                    pattern = pattern.Replace(@"\{" + arguments + "}", "(.+?)");
                    arguments++;
                }
                expression = new Regex("^" + pattern + "$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            }
        }

        private static readonly Dictionary<string, string> Chinese = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<TextPattern> Patterns = new List<TextPattern>();
        private static bool loaded;
        private static readonly string[] Separators = { "\n", " · ", " ×", ": " };

        internal static bool IsSupported(string language) => language == English || language == SimplifiedChinese;

        internal static string Translate(string language, string source)
        {
            if (language != SimplifiedChinese || string.IsNullOrWhiteSpace(source)) return source;
            if (!loaded)
            {
                loaded = true;
                var asset = Resources.Load<TextAsset>("Localization/zh-Hans");
                if (asset == null) return source;
                var catalog = JsonUtility.FromJson<Catalog>(asset.text);
                foreach (var entry in catalog.entries) Chinese.Add(entry.source, entry.text);
                foreach (var entry in catalog.patterns) Patterns.Add(new TextPattern(entry));
            }
            return TranslateParts(source);
        }

        private static string TranslateParts(string source)
        {
            if (Chinese.TryGetValue(source, out var translated)) return translated;

            if (source.StartsWith("<b>", StringComparison.Ordinal) && source.EndsWith("</b>", StringComparison.Ordinal))
                return "<b>" + TranslateParts(source.Substring(3, source.Length - 7)) + "</b>";
            if (source.StartsWith("<color=", StringComparison.Ordinal) && source.EndsWith("</color>", StringComparison.Ordinal))
            {
                int start = source.IndexOf('>') + 1;
                if (start > 0 && start + 8 <= source.Length)
                    return source.Substring(0, start) + TranslateParts(source.Substring(start, source.Length - start - 8)) + "</color>";
            }

            // The compact HUD concatenates independent fields and includes rich-text tooltip headings.
            if (source.Length == 0 || char.IsDigit(source[0]) && source.IndexOf(' ') < 0) return source;
            foreach (string separator in Separators)
            {
                int at = source.IndexOf(separator, StringComparison.Ordinal);
                if (at < 0) continue;
                if (separator == ": " && !Chinese.ContainsKey(source.Substring(0, at))) continue;
                string left = TranslateParts(source.Substring(0, at));
                string right = TranslateParts(source.Substring(at + separator.Length));
                return left + (separator == ": " && left != source.Substring(0, at) ? "：" : separator) + right;
            }

            int key = source.LastIndexOf(" [", StringComparison.Ordinal);
            if (key > 0 && source.EndsWith("]", StringComparison.Ordinal))
                return TranslateParts(source.Substring(0, key).TrimEnd()) + source.Substring(key);
            if (source.StartsWith("[SELECTED] ", StringComparison.OrdinalIgnoreCase))
                return "已选 · " + TranslateParts(source.Substring(11));

            foreach (var candidate in Patterns)
            {
                var match = candidate.expression.Match(source);
                if (!match.Success) continue;
                var values = new object[candidate.arguments];
                for (int i = 0; i < values.Length; i++)
                    values[i] = TranslateParts(match.Groups[i + 1].Value);
                return string.Format(CultureInfo.InvariantCulture, candidate.translation, values);
            }
            return source;
        }
    }
}
