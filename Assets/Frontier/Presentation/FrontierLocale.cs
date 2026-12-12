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
            internal readonly string prefix;
            internal readonly string translation;
            internal readonly int arguments;
            internal readonly int literalLength;

            internal TextPattern(Entry entry)
            {
                translation = entry.text;
                int marker = entry.source.IndexOf('{');
                prefix = marker < 0 ? entry.source : entry.source.Substring(0, marker);
                string pattern = Regex.Escape(entry.source);
                while (pattern.Contains(@"\{" + arguments + "}"))
                {
                    pattern = pattern.Replace(@"\{" + arguments + "}", "(.+?)");
                    arguments++;
                }
                literalLength = entry.source.Length - 3 * arguments;
                expression = new Regex("^" + pattern + "$", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
            }
        }

        private static readonly Dictionary<string, string> Chinese = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<TextPattern> Patterns = new List<TextPattern>();
        private static bool loaded;
        private static readonly string[] Separators = { "\n", " · ", " + ", " ×", ": ", ", " };
        private static readonly Regex ResourceCosts = new Regex(@"^\d+(?:[.,]\d+)?\s*[FWC](?:\s+(?:/\s*)?\d+(?:[.,]\d+)?\s*[FWC])*$");
        private static readonly Regex ResourceToken = new Regex(@"(\d+(?:[.,]\d+)?)\s*([FWC])");
        private static readonly Regex Seconds = new Regex(@"^\d+(?:[.,]\d+)?s$");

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
                // An exact reason such as an unaffordable shipment takes precedence over "Need {0}".
                Patterns.Sort((a,b)=>b.literalLength.CompareTo(a.literalLength));
            }
            return TranslateParts(source);
        }

        private static string TranslateParts(string source)
        {
            if (Chinese.TryGetValue(source, out var translated)) return translated;
            source = source.Trim(' ', '\t');
            if (Chinese.TryGetValue(source, out translated)) return translated;

            // Adjacent rich-text lines may each contain their own translated
            // placeholders. Never move a closing tag into the next argument.
            if (source.StartsWith("<b>", StringComparison.Ordinal) && source.EndsWith("</b>", StringComparison.Ordinal)
                && source.IndexOf("</b>", StringComparison.Ordinal) == source.Length - 4)
                return "<b>" + TranslateParts(source.Substring(3, source.Length - 7)) + "</b>";
            if (source.StartsWith("<color=", StringComparison.Ordinal) && source.EndsWith("</color>", StringComparison.Ordinal)
                && source.IndexOf("</color>", StringComparison.Ordinal) == source.Length - 8)
            {
                int start = source.IndexOf('>') + 1;
                if (start > 0 && start + 8 <= source.Length)
                    return source.Substring(0, start) + TranslateParts(source.Substring(start, source.Length - start - 8)) + "</color>";
            }

            // The compact HUD concatenates independent fields and includes rich-text tooltip headings.
            if (source.Length == 0) return source;
            if (char.IsDigit(source[0]))
            {
                if (Seconds.IsMatch(source)) return source.Substring(0, source.Length - 1) + " 秒";
                if (ResourceCosts.IsMatch(source))
                {
                    var costs = new List<string>();
                    foreach (Match cost in ResourceToken.Matches(source))
                        costs.Add(cost.Groups[1].Value + " " + (cost.Groups[2].Value switch
                        {
                            "F" => "食物",
                            "W" => "木材",
                            _ => "钱币"
                        }));
                    return string.Join(" / ", costs);
                }
                if (source.IndexOf(' ') < 0) return source;
            }
            foreach (string separator in Separators)
            {
                int at = source.IndexOf(separator, StringComparison.Ordinal);
                if (at < 0) continue;
                // Only split a manifest of counted units here. Whole card
                // titles and prices can use a literal plus in their patterns.
                if (separator == " + " && !source.Contains(" × ")) continue;
                string before = source.Substring(0, at);
                string left = TranslateParts(before);
                string right = TranslateParts(source.Substring(at + separator.Length));
                return left + (separator == ": " && left != before ? "：" :
                    separator == ", " && (left != before || right != source.Substring(at + separator.Length)) ? "、" :
                    separator) + right;
            }

            int key = source.LastIndexOf(" [", StringComparison.Ordinal);
            if (key > 0 && source.EndsWith("]", StringComparison.Ordinal))
                return TranslateParts(source.Substring(0, key).TrimEnd()) + source.Substring(key);
            if (source.StartsWith("[SELECTED] ", StringComparison.OrdinalIgnoreCase))
                return "已选 · " + TranslateParts(source.Substring(11));
            if (source.StartsWith("[IN DECK] ", StringComparison.OrdinalIgnoreCase))
                return "已加入 · " + TranslateParts(source.Substring(10));
            if (source.StartsWith("[ADD] ", StringComparison.OrdinalIgnoreCase))
                return "加入 · " + TranslateParts(source.Substring(6));

            foreach (var candidate in Patterns)
            {
                if (!source.StartsWith(candidate.prefix, StringComparison.OrdinalIgnoreCase)) continue;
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
