using System.Collections.Generic;
using Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator;
using Kanameliser.Editor.MAMaterialHelper.Common;
using NUnit.Framework;
using UnityEngine;

namespace Kanameliser.EditorPlus.Tests
{
    public class NameAffixTrimmerTests
    {
        [TestCase("Hat_Outfit", "Hat")]
        [TestCase("Hat-Outfit", "Hat")]
        [TestCase("Hat Outfit", "Hat")]
        [TestCase("Hat.Outfit", "Hat")]
        [TestCase("HatOutfit", "Hat")]
        [TestCase("Hat (Outfit)", "Hat")]
        [TestCase("Hat（Outfit）", "Hat")]
        [TestCase("Hat[Outfit]", "Hat")]
        [TestCase("Outfit_Hat", "Hat")]
        [TestCase("【Outfit】Hat", "Hat")]
        [TestCase("hat_OUTFIT", "hat")]
        [TestCase("Outfit_Hat_Outfit", "Hat")]
        [TestCase("Hat_Ribbon_Outfit", "Hat_Ribbon")]
        [TestCase("Hat", "Hat")]
        [TestCase("Hat_Outfit_Red", "Hat_Outfit_Red")]
        public void Trim_RemovesTheWordAtEitherEnd(string name, string expected)
        {
            Assert.That(NameAffixTrimmer.Parse("Outfit").Trim(name), Is.EqualTo(expected));
        }

        [Test]
        public void Trim_NeverLeavesANameEmpty()
        {
            var trimmer = NameAffixTrimmer.Parse("Outfit");
            Assert.That(trimmer.Trim("Outfit"), Is.EqualTo("Outfit"));
            Assert.That(trimmer.Trim("_Outfit_"), Is.EqualTo("_Outfit_"));
            Assert.That(trimmer.Trim(""), Is.EqualTo(""));
            Assert.That(trimmer.Trim(null), Is.EqualTo(""));
        }

        [Test]
        public void Trim_RemovesSeveralWords_AndTrimsEveryPathSegment()
        {
            var trimmer = NameAffixTrimmer.Parse("Outfit, Karin");
            Assert.That(trimmer.Trim("Karin_Hat_Outfit"), Is.EqualTo("Hat"));
            Assert.That(trimmer.Trim("Hat_Outfit_Karin"), Is.EqualTo("Hat"));
            Assert.That(trimmer.TrimPath("Outfit_Root/Hat_Outfit/Ribbon_Outfit"), Is.EqualTo("Root/Hat/Ribbon"));
        }

        [Test]
        public void Parse_SplitsOnCommas_AndIgnoresBlanksAndDuplicates()
        {
            Assert.That(NameAffixTrimmer.Parse(null), Is.Null);
            Assert.That(NameAffixTrimmer.Parse("  "), Is.Null);
            Assert.That(NameAffixTrimmer.Parse(" , ,"), Is.Null);
            Assert.That(NameAffixTrimmer.Parse("Outfit, Karin、Red，outfit").Words,
                Is.EqualTo(new[] { "Outfit", "Karin", "Red" }));
        }

        [Test]
        public void Parse_TreatsRegexCharactersLiterally()
        {
            var trimmer = NameAffixTrimmer.Parse("v1.0");
            Assert.That(trimmer.Trim("Hat_v1.0"), Is.EqualTo("Hat"));
            Assert.That(trimmer.Trim("Hat_v1x0"), Is.EqualTo("Hat_v1x0"));
        }
    }

    public class NameAffixMatchingTests : MatchingRegressionTestBase
    {
        /// <summary>
        /// The case the option is for: an outfit rebuilt from its FBX (by a fitting tool, for instance) has
        /// plain names, while the color Prefabs add the outfit name to every object.
        /// </summary>
        [Test]
        public void FindMatchingObject_WithIgnoredWord_MatchesTheTrimmedNames()
        {
            var root = CreateGameObject("Fitted");
            var hat = CreateGameObject("Hat", root);
            var ribbon = CreateGameObject("Hat_Ribbon", root);
            AddMeshRenderer(hat);
            AddMeshRenderer(ribbon);

            var trimmer = NameAffixTrimmer.Parse("Outfit");
            var matched = new HashSet<Transform>();
            Assert.That(ObjectMatcher.FindMatchingObject(root.transform, "Hat_Outfit", "Hat_Outfit", 1, "Outfit_Red",
                matched, "MeshRenderer", trimmer), Is.EqualTo(hat.transform));
            Assert.That(ObjectMatcher.FindMatchingObject(root.transform, "Hat_Ribbon_Outfit", "Hat_Ribbon_Outfit", 1, "Outfit_Red",
                matched, "MeshRenderer", trimmer), Is.EqualTo(ribbon.transform));
        }

        [Test]
        public void FindMatchingObject_WithIgnoredWord_MatchesAPrefixedName()
        {
            var root = CreateGameObject("Fitted");
            var body = CreateGameObject("Body", CreateGameObject("Armature", root));
            AddMeshRenderer(body);

            Assert.That(ObjectMatcher.FindMatchingObject(root.transform, "Karin_Body", "Karin_Body", 1, "Karin_Outfit"),
                Is.Null, "Without the word, the names share no first token");
            Assert.That(ObjectMatcher.FindMatchingObject(root.transform, "Karin_Body", "Karin_Body", 1, "Karin_Outfit",
                null, "", NameAffixTrimmer.Parse("Karin")), Is.EqualTo(body.transform));
        }

        [Test]
        public void FindMatchingObject_WithIgnoredWord_PrefersAnIdenticalName()
        {
            var root = CreateGameObject("Base");
            var plain = CreateGameObject("Hat", root);
            var suffixed = CreateGameObject("Hat_Outfit", root);
            AddMeshRenderer(plain);
            AddMeshRenderer(suffixed);

            var trimmer = NameAffixTrimmer.Parse("Outfit");
            Assert.That(ObjectMatcher.FindMatchingObject(root.transform, "Hat_Outfit", "Hat_Outfit", 1, "Color",
                null, "MeshRenderer", trimmer), Is.EqualTo(suffixed.transform));
            Assert.That(ObjectMatcher.FindMatchingObject(root.transform, "Hat", "Hat", 1, "Color",
                null, "MeshRenderer", trimmer), Is.EqualTo(plain.transform));
        }

        [Test]
        public void ColorVariantMatch_WithIgnoredWord_PreviewsEachMaterialOnItsObject()
        {
            var baseMaterial = CreateMaterial("Base");
            var redHat = CreateMaterial("RedHat");
            var redRibbon = CreateMaterial("RedRibbon");

            var fitted = CreateGameObject("Fitted");
            var hat = AddRenderer(fitted, "Hat", baseMaterial);
            var ribbon = AddRenderer(fitted, "Hat_Ribbon", baseMaterial);

            var color = CreateGameObject("Outfit_Red");
            AddRenderer(color, "Hat_Outfit", redHat);
            AddRenderer(color, "Hat_Ribbon_Outfit", redRibbon);

            var match = ColorVariantMatch.Compute(fitted, ColorVariantMatch.Scan(color), NameAffixTrimmer.Parse("Outfit"));

            Assert.That(match.MatchedRendererCount, Is.EqualTo(2));
            Assert.That(match.PreviewMaterials[hat], Is.EqualTo(new[] { redHat }));
            Assert.That(match.PreviewMaterials[ribbon], Is.EqualTo(new[] { redRibbon }));
        }

        // ── Suggestions ──

        [Test]
        public void Suggest_TheWordEveryColorObjectEndsWith()
        {
            var fitted = CreateOutfit("Fitted", "Hat", "Hat_Ribbon", "Tops");
            var setups = ColorVariantMatch.Scan(CreateOutfit("Outfit_Red", "Hat_Outfit", "Hat_Ribbon_Outfit", "Tops_Outfit"));

            var before = ColorVariantMatch.Compute(fitted, setups);
            Assert.That(before.MatchedRendererCount, Is.EqualTo(3), "Every object pairs with a similar name...");
            Assert.That(before.NameMatchedRendererCount, Is.EqualTo(0), "...but none by its name, so the Match column cannot tell");

            Assert.That(Describe(NameAffixSuggester.Suggest(fitted, new[] { setups }, "")), Is.EqualTo(new[] { "Outfit+3/3" }),
                "'Hat', shared by both sides, leaves objects unmatched and is not offered");
            Assert.That(NameAffixSuggester.Suggest(fitted, new[] { setups }, "outfit"), Is.Empty, "A given word is not offered again");
        }

        [Test]
        public void Suggest_CountsColorsNamedAlike_AndRanksByTheTotal()
        {
            var fitted = CreateOutfit("Fitted", "Hat", "Tops", "Skirt");
            var red = ColorVariantMatch.Scan(CreateOutfit("Outfit_Red", "Hat_Outfit", "Tops_Outfit", "Skirt_Outfit"));
            var blue = ColorVariantMatch.Scan(CreateOutfit("Outfit_Blue", "Hat_Outfit", "Tops_Outfit", "Skirt_Outfit"));
            var other = ColorVariantMatch.Scan(CreateOutfit("Other", "Karin_Hat", "Karin_Tops", "Skirt"));

            Assert.That(Describe(NameAffixSuggester.Suggest(fitted, new[] { red, other, blue }, "")),
                Is.EqualTo(new[] { "Outfit+6/3", "Karin+2/2" }));
        }

        [Test]
        public void Suggest_AWordJoinedWithoutASeparator()
        {
            var fitted = CreateOutfit("Fitted", "Hat", "Ribbon");
            var setups = ColorVariantMatch.Scan(CreateOutfit("Red", "HatOutfit", "RibbonOutfit"));

            Assert.That(Describe(NameAffixSuggester.Suggest(fitted, new[] { setups }, "")), Is.EqualTo(new[] { "Outfit+2/2" }));
        }

        [Test]
        public void Suggest_AWordOfTheBaseSide()
        {
            var fitted = CreateOutfit("Fitted", "Karin_Hat", "Karin_Tops");
            var setups = ColorVariantMatch.Scan(CreateOutfit("Red", "Hat", "Tops"));

            Assert.That(Describe(NameAffixSuggester.Suggest(fitted, new[] { setups }, "")), Is.EqualTo(new[] { "Karin+2/2" }));
        }

        [Test]
        public void Suggest_NothingWhenTheNamesAgree()
        {
            var fitted = CreateOutfit("Fitted", "Hat_Outfit", "Tops_Outfit");
            var setups = ColorVariantMatch.Scan(CreateOutfit("Red", "Hat_Outfit", "Tops_Outfit (1)"));

            Assert.That(ColorVariantMatch.Compute(fitted, setups).NameMatchedRendererCount, Is.EqualTo(2),
                "Unity's duplicate suffix does not make a name differ");
            Assert.That(NameAffixSuggester.Suggest(fitted, new[] { setups }, ""), Is.Empty);
        }

        [Test]
        public void FindCandidates_NeedsHalfTheNamesOfASet_AndAtLeastTwo()
        {
            var candidates = NameAffixSuggester.FindCandidates(new[]
            {
                new[] { "Hat_Outfit", "Tops_Outfit", "Skirt_Outfit", "Shoes" },
                new[] { "Lonely_Word" },
            }, null);

            Assert.That(candidates, Has.Member("Outfit"));
            Assert.That(candidates, Has.No.Member("Hat"), "Found in one name only");
            Assert.That(candidates, Has.No.Member("Lonely"), "A single name tells nothing");
            Assert.That(candidates, Has.No.Member("Word"));
        }

        private GameObject CreateOutfit(string rootName, params string[] objectNames)
        {
            var root = CreateGameObject(rootName);
            foreach (var name in objectNames)
            {
                AddRenderer(root, name, CreateMaterial(rootName + "_" + name));
            }
            return root;
        }

        private static IEnumerable<string> Describe(IEnumerable<NameAffixSuggestion> suggestions)
        {
            foreach (var suggestion in suggestions) yield return $"{suggestion.Word}+{suggestion.Gain}/{suggestion.GainPerColor}";
        }

        private Renderer AddRenderer(GameObject parent, string name, Material material)
        {
            var go = CreateGameObject(name, parent);
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { material };
            return renderer;
        }
    }
}
