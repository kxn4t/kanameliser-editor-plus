using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// Derives the menu item name of each color from the names of the color Prefabs.
    /// <para>
    /// The token rules are ported from Color Variant Prefab Generator's <c>VariantAnalyzer</c>
    /// (<c>DeriveVariantName</c> / <c>StripCommonAffixTokens</c>); the packages do not depend on each
    /// other, so keep both in sync when changing them.
    /// </para>
    /// </summary>
    internal static class ColorNameDeriver
    {
        /// <summary>Separators used to tokenize Prefab names.</summary>
        private static readonly char[] NameSeparators = { '_', '-', '.', ' ' };

        /// <summary>Derives one name per Prefab, in order. The base Prefab is one of them.</summary>
        public static List<string> DeriveNames(IReadOnlyList<GameObject> prefabs)
        {
            return DeriveNames(prefabs.Select(p => (p.name, GetParentName(p))).ToList());
        }

        /// <summary>
        /// Name-only core of <see cref="DeriveNames(IReadOnlyList{GameObject})"/>.
        /// <paramref name="prefabs"/> holds each Prefab's name and, for a Prefab Variant, its parent's
        /// name (null otherwise).
        /// <list type="number">
        /// <item>Token sequences shared by the start or end of every name are removed, which handles
        /// sets like "Knit_Airi_Black" / "Knit_Airi_White" whether or not they are Variants.</item>
        /// <item>When nothing is shared, each Variant drops its parent's tokens first (e.g. "Knit" +
        /// "Knit_Red" gives "Red"), then shared tokens are removed again.</item>
        /// </list>
        /// </summary>
        internal static List<string> DeriveNames(IReadOnlyList<(string name, string parentName)> prefabs)
        {
            var fullNames = prefabs.Select(p => p.name).ToList();
            var stripped = StripCommonAffixTokens(fullNames);
            if (!stripped.SequenceEqual(fullNames)) return stripped;

            var derived = prefabs
                .Select(p => p.parentName != null ? DeriveVariantName(p.parentName, p.name) : p.name)
                .ToList();
            return StripCommonAffixTokens(derived);
        }

        private static string GetParentName(GameObject prefab)
        {
            // A scene instance is not a Variant of its Prefab: its own name is what the user sees
            if (!EditorUtility.IsPersistent(prefab)) return null;
            var parent = PrefabUtility.GetCorrespondingObjectFromSource(prefab);
            return parent != null && parent != prefab ? parent.name : null;
        }

        /// <summary>
        /// Removes the parent's name from a Variant's name: the parent name when it is a strict prefix,
        /// otherwise every token of the parent name wherever it appears. Falls back to the full name when
        /// nothing would remain. e.g. parent "Knit_Airi_Base", variant "Knit_Airi_Black" gives "Black".
        /// </summary>
        internal static string DeriveVariantName(string parentName, string variantName)
        {
            // The prefix path also handles variants repeating a parent token ("White_Knit" + "White_Knit_White")
            if (variantName.StartsWith(parentName))
            {
                string suffix = variantName.Substring(parentName.Length).TrimStart('_', '-', ' ');
                if (!string.IsNullOrEmpty(suffix)) return suffix;
            }

            var parentTokens = new HashSet<string>(
                parentName.Split(NameSeparators, StringSplitOptions.RemoveEmptyEntries),
                StringComparer.OrdinalIgnoreCase);

            var remaining = variantName
                .Split(NameSeparators, StringSplitOptions.RemoveEmptyEntries)
                .Where(t => !parentTokens.Contains(t))
                .ToList();

            return remaining.Count > 0 ? string.Join("_", remaining) : variantName;
        }

        /// <summary>
        /// Strips leading and trailing token sequences shared by all names, always leaving at least one
        /// token per name. Returns a copy of the input when fewer than two names are given or nothing is
        /// shared.
        /// </summary>
        internal static List<string> StripCommonAffixTokens(IReadOnlyList<string> names)
        {
            var result = new List<string>(names);
            if (names.Count < 2) return result;

            var tokens = names
                .Select(n => n.Split(NameSeparators, StringSplitOptions.RemoveEmptyEntries))
                .ToArray();
            if (tokens.Any(t => t.Length == 0)) return result;

            int minLength = tokens.Min(t => t.Length);

            // Longest shared leading sequence, capped so the shortest name keeps one token
            int prefix = 0;
            while (prefix < minLength - 1 && TokensMatchAcross(tokens, prefix, fromEnd: false))
                prefix++;

            // Longest shared trailing sequence, capped so every name keeps one token after both cuts
            int maxSuffix = tokens.Min(t => t.Length - prefix) - 1;
            int suffix = 0;
            while (suffix < maxSuffix && TokensMatchAcross(tokens, suffix, fromEnd: true))
                suffix++;

            if (prefix == 0 && suffix == 0) return result;

            for (int i = 0; i < tokens.Length; i++)
            {
                var t = tokens[i];
                result[i] = string.Join("_", t.Skip(prefix).Take(t.Length - prefix - suffix));
            }
            return result;
        }

        private static bool TokensMatchAcross(string[][] tokens, int index, bool fromEnd)
        {
            string first = fromEnd ? tokens[0][tokens[0].Length - 1 - index] : tokens[0][index];
            for (int i = 1; i < tokens.Length; i++)
            {
                string other = fromEnd ? tokens[i][tokens[i].Length - 1 - index] : tokens[i][index];
                if (!string.Equals(first, other, StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            return true;
        }
    }
}
