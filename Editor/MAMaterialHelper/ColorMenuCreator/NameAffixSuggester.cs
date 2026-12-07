using System;
using System.Collections.Generic;
using System.Linq;
using Kanameliser.Editor.MAMaterialHelper.Common;
using UnityEngine;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>A word to add to the ignored words, and how many more objects would match by name with it.</summary>
    internal readonly struct NameAffixSuggestion
    {
        public readonly string Word;

        /// <summary>More objects matched by name, summed over all colors; ranks the suggestions.</summary>
        public readonly int Gain;

        /// <summary>The most of those in a single color, which is what the user sees in one preview.</summary>
        public readonly int GainPerColor;

        public NameAffixSuggestion(string word, int gain, int gainPerColor)
        {
            Word = word;
            Gain = gain;
            GainPerColor = gainPerColor;
        }
    }

    /// <summary>
    /// Suggests words for Color Menu Creator's ignored words. A candidate is a word found at the start or
    /// end of most object names on one side (the base or a color), such as an outfit name added to every
    /// object of the color Prefabs. It is suggested only when matching again with it lets more objects
    /// match by name (<see cref="ColorVariantMatch.NameMatchedRendererCount"/>) and none is lost, so a
    /// word both sides share, or one that changes nothing, is never offered.
    /// </summary>
    internal static class NameAffixSuggester
    {
        /// <summary>Candidates tried at most, most widespread first; each costs one match per color.</summary>
        private const int MaxCandidates = 8;

        /// <summary>Shortest affix taken from characters shared by all names ("HatOutfit", "TopsOutfit").</summary>
        private const int MinCharacterAffixLength = 2;

        private static readonly char[] TokenSeparators =
            { '_', '-', '.', ' ', '　', '(', ')', '[', ']', '（', '）', '【', '】' };

        /// <param name="colors">Scanned materials of each color (the base excluded).</param>
        /// <param name="currentWords">The words already given, which are applied and never suggested again.</param>
        public static List<NameAffixSuggestion> Suggest(GameObject baseRoot, IReadOnlyList<List<MaterialSetupData>> colors,
            string currentWords, int maxSuggestions = 3)
        {
            var suggestions = new List<NameAffixSuggestion>();
            if (baseRoot == null || colors == null) return suggestions;

            var trimmer = NameAffixTrimmer.Parse(currentWords);
            using (ObjectMatcher.MuteLogs())
            {
                // Matching reads names, paths and renderer types only, so colors named alike (the colors of
                // one outfit, usually) are tried once and count as many. Only those with an object not
                // matched by name can gain
                var targets = colors
                    .Where(c => c != null && c.Count > 0)
                    .GroupBy(NamingKey)
                    .Select(g => (setups: g.First(), count: g.Count(), baseline: ColorVariantMatch.Compute(baseRoot, g.First(), trimmer)))
                    .Where(t => t.baseline.NameMatchedRendererCount < t.baseline.SourceRendererCount)
                    .ToList();
                if (targets.Count == 0) return suggestions;

                var nameSets = new List<IEnumerable<string>>
                {
                    baseRoot.GetComponentsInChildren<Renderer>(true).Select(r => r.name),
                };
                nameSets.AddRange(targets.Select(t => t.setups.Select(s => s.objectName)));

                var given = new HashSet<string>(trimmer?.Words ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
                var candidates = FindCandidates(nameSets, trimmer)
                    .Where(w => !given.Contains(w))
                    .Take(MaxCandidates);

                foreach (var word in candidates)
                {
                    var withWord = NameAffixTrimmer.Parse(string.IsNullOrWhiteSpace(currentWords) ? word : currentWords + ", " + word);
                    int gain = 0, gainPerColor = 0, matchedChange = 0;
                    foreach (var target in targets)
                    {
                        var match = ColorVariantMatch.Compute(baseRoot, target.setups, withWord);
                        int colorGain = match.NameMatchedRendererCount - target.baseline.NameMatchedRendererCount;
                        gain += colorGain * target.count;
                        gainPerColor = Math.Max(gainPerColor, colorGain);
                        matchedChange += (match.MatchedRendererCount - target.baseline.MatchedRendererCount) * target.count;
                    }
                    if (gain > 0 && matchedChange >= 0) suggestions.Add(new NameAffixSuggestion(word, gain, gainPerColor));
                }
            }

            return suggestions.OrderByDescending(s => s.Gain).Take(maxSuggestions).ToList();
        }

        /// <summary>What matching reads of a color: its objects' paths and renderer types.</summary>
        private static string NamingKey(List<MaterialSetupData> setups)
        {
            return string.Join("\n", setups.Select(s => s.relativePath + "|" + s.objectName + "|" + s.rendererType));
        }

        /// <summary>
        /// Words at the start or end of at least half (and at least two) of the names of one set, plus the
        /// characters all names of a set start or end with; most widespread first. Names are trimmed of the
        /// given words first. A set of a single name tells nothing and is skipped.
        /// </summary>
        internal static List<string> FindCandidates(IEnumerable<IEnumerable<string>> nameSets, NameAffixTrimmer trimmer)
        {
            var share = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            var order = new List<string>();

            void Add(string word, float value)
            {
                if (string.IsNullOrEmpty(word)) return;
                if (share.TryGetValue(word, out float current))
                {
                    if (value > current) share[word] = value;
                    return;
                }
                share[word] = value;
                order.Add(word);
            }

            foreach (var set in nameSets)
            {
                var names = set
                    .Select(n => trimmer != null ? trimmer.Trim(n) : n)
                    .Where(n => !string.IsNullOrEmpty(n))
                    .Distinct()
                    .ToList();
                if (names.Count < 2) continue;

                // First and last words, each counted once per name
                var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                foreach (var name in names)
                {
                    var tokens = name.Split(TokenSeparators, StringSplitOptions.RemoveEmptyEntries);
                    if (tokens.Length < 2) continue;
                    foreach (var token in new[] { tokens[0], tokens[tokens.Length - 1] }.Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        counts[token] = counts.TryGetValue(token, out int count) ? count + 1 : 1;
                    }
                }

                int needed = Math.Max(2, (names.Count + 1) / 2);
                foreach (var pair in counts.Where(p => p.Value >= needed))
                {
                    Add(pair.Key, (float)pair.Value / names.Count);
                }

                // Affixes joined without a separator. Ranked after the words: shared characters may also be
                // part of a word ("irt" of "Skirt" and "Shirt")
                Add(TrimSeparators(CommonPrefix(names)), 0.5f);
                Add(TrimSeparators(CommonSuffix(names)), 0.5f);
            }

            // Stable: equally widespread words keep the order they were found in
            return order.OrderByDescending(w => share[w]).ToList();
        }

        private static string CommonPrefix(List<string> names)
        {
            int length = names.Min(n => n.Length);
            int i = 0;
            while (i < length && names.All(n => char.ToLowerInvariant(n[i]) == char.ToLowerInvariant(names[0][i]))) i++;
            return names[0].Substring(0, i);
        }

        private static string CommonSuffix(List<string> names)
        {
            int length = names.Min(n => n.Length);
            int i = 0;
            while (i < length && names.All(n =>
                       char.ToLowerInvariant(n[n.Length - 1 - i]) == char.ToLowerInvariant(names[0][names[0].Length - 1 - i]))) i++;
            return names[0].Substring(names[0].Length - i);
        }

        private static string TrimSeparators(string affix)
        {
            string word = affix.Trim(TokenSeparators);
            return word.Length >= MinCharacterAffixLength ? word : null;
        }
    }
}
