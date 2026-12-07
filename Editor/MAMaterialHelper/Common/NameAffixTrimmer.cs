using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Kanameliser.Editor.MAMaterialHelper.Common
{
    /// <summary>
    /// Removes user-given words from the start and end of object names, so that names differing only by
    /// an added word compare equal in <see cref="ObjectMatcher"/>: with the word "Outfit", "Hat_Outfit",
    /// "Outfit Hat", "Hat (Outfit)" and "Hat" all become "Hat".
    /// <para>
    /// Words match case-insensitively, together with the separators (<c>_ - . space</c>) and brackets
    /// around them. A word is not required to stand alone, so "HatOutfit" becomes "Hat" too. A name is
    /// never trimmed to nothing: a word equal to the whole name stays.
    /// </para>
    /// </summary>
    public sealed class NameAffixTrimmer
    {
        private static readonly char[] WordSeparators = { ',', '、', '，' };

        private const string Separators = @"[\s_\-\.]*";
        private const string OpenBracket = @"[\(\[（【]?";
        private const string CloseBracket = @"[\)\]）】]?";

        private readonly List<Regex> _patterns = new List<Regex>();

        /// <summary>The words to remove, in the order given, without duplicates.</summary>
        public IReadOnlyList<string> Words { get; }

        private NameAffixTrimmer(IReadOnlyList<string> words)
        {
            Words = words;
            foreach (var word in words)
            {
                string body = OpenBracket + Regex.Escape(word) + CloseBracket;
                const RegexOptions options = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
                _patterns.Add(new Regex("^" + Separators + body + Separators, options));
                _patterns.Add(new Regex(Separators + body + Separators + "$", options));
            }
        }

        /// <summary>
        /// Reads comma-separated words (ASCII or Japanese commas); null when there are none, so callers
        /// can pass the result on as "no trimming".
        /// </summary>
        public static NameAffixTrimmer Parse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;

            var words = text.Split(WordSeparators)
                .Select(w => w.Trim())
                .Where(w => w.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            return words.Count > 0 ? new NameAffixTrimmer(words) : null;
        }

        /// <summary>
        /// Removes the words from both ends of <paramref name="name"/>, repeatedly, so several words (or one
        /// word on both sides) all go.
        /// </summary>
        public string Trim(string name)
        {
            if (string.IsNullOrEmpty(name)) return name ?? "";

            string current = name;
            bool changed = true;
            while (changed)
            {
                changed = false;
                foreach (var pattern in _patterns)
                {
                    var match = pattern.Match(current);
                    if (!match.Success) continue;

                    string rest = current.Remove(match.Index, match.Length);
                    if (rest.Length == 0) continue;

                    current = rest;
                    changed = true;
                }
            }
            return current;
        }

        /// <summary>Trims every segment of a '/'-separated hierarchy path.</summary>
        public string TrimPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path ?? "";
            return string.Join("/", path.Split('/').Select(Trim));
        }
    }
}
