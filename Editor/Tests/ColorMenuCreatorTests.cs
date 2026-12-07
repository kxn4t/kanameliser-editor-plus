using System.Collections.Generic;
using System.Linq;
using Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator;
using Kanameliser.Editor.MAMaterialHelper.Common;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
#if MODULAR_AVATAR_INSTALLED
using nadena.dev.modular_avatar.core;
using nadena.dev.ndmf.runtime.components;
#endif

namespace Kanameliser.EditorPlus.Tests
{
    public class ColorNameDeriverTests
    {
        private static List<string> Derive(params (string name, string parent)[] prefabs)
        {
            return ColorNameDeriver.DeriveNames(prefabs.Select(p => (p.name, p.parent)).ToList());
        }

        [Test]
        public void SharedAffixes_AreStripped_BaseIncluded()
        {
            var names = Derive(("Knit_Airi_Base", null), ("Knit_Airi_Black", "Knit_Airi_Base"), ("Knit_Airi_White", "Knit_Airi_Base"));
            Assert.That(names, Is.EqualTo(new[] { "Base", "Black", "White" }));
        }

        [Test]
        public void StandalonePrefabs_SharedAffixes_AreStripped()
        {
            var names = Derive(("Airi_Knit_White", null), ("Airi_Knit_Black", null));
            Assert.That(names, Is.EqualTo(new[] { "White", "Black" }));
        }

        [Test]
        public void VariantsOfShortBase_DropTheBaseName()
        {
            // Nothing is shared by all three names, so each Variant drops its parent's name
            var names = Derive(("Knit", null), ("Knit_Red", "Knit"), ("Knit_Blue", "Knit"));
            Assert.That(names, Is.EqualTo(new[] { "Knit", "Red", "Blue" }));
        }

        [Test]
        public void SinglePrefab_KeepsItsNameOrDropsItsParent()
        {
            Assert.That(Derive(("Outfit", null)), Is.EqualTo(new[] { "Outfit" }));
            Assert.That(Derive(("Outfit_Red", "Outfit")), Is.EqualTo(new[] { "Red" }));
        }
    }

    public class ParameterBitWidthTests
    {
        [TestCase(3, 2)]
        [TestCase(4, 2)]
        [TestCase(5, 3)]
        [TestCase(8, 3)]
        [TestCase(9, 4)]
        [TestCase(16, 4)]
        [TestCase(17, 5)]
        [TestCase(256, 8)]
        public void RequiredIntBits(int values, int bits)
        {
            Assert.That(ParameterBitWidth.RequiredIntBits(values), Is.EqualTo(bits));
        }

        [Test]
        public void TwoValuesFitInBool()
        {
            Assert.That(ParameterBitWidth.FitsInBool(2), Is.True);
            Assert.That(ParameterBitWidth.FitsInBool(3), Is.False);
        }

        [Test]
        public void ValueZeroIsTheBaseColor()
        {
            // With a base item it takes value 0; without one, 0 means "no color selected"
            Assert.That(ParameterBitWidth.ValueCount(3, hasBaseItem: true), Is.EqualTo(3));
            Assert.That(ParameterBitWidth.ValueCount(3, hasBaseItem: false), Is.EqualTo(4));
            Assert.That(ParameterBitWidth.Capacity(3), Is.EqualTo(8));
        }
    }

    public class ColorMenuStatsTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (var o in _created)
            {
                if (o != null) Object.DestroyImmediate(o);
            }
            _created.Clear();
        }

        [Test]
        public void TextureBytes_CountEveryMipLevel()
        {
            var noMips = Track(new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false));
            var mips = Track(new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: true));

            Assert.That(ColorMenuStats.EstimateTextureBytes(noMips), Is.EqualTo(64 * 64 * 4));
            // 64² + 32² + ... + 1² pixels
            Assert.That(ColorMenuStats.EstimateTextureBytes(mips), Is.EqualTo(4 * (4096 + 1024 + 256 + 64 + 16 + 4 + 1)));
        }

        [Test]
        public void Stats_CountDistinctTexturesOfTheIncludedColors_AndTheOutfitsSlots()
        {
            var shared = Track(new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false));
            var red = Track(new Texture2D(32, 32, TextureFormat.RGBA32, mipChain: false));
            var baseMaterial = CreateMaterial("Base", shared);
            var redMaterial = CreateMaterial("Red", red);
            var sharedOnly = CreateMaterial("SharedOnly", shared);

            var baseRoot = CreateOutfit("Outfit", baseMaterial, baseMaterial);
            var redColor = CreateOutfit("Outfit_Red", redMaterial, sharedOnly);
            var match = ColorVariantMatch.Compute(baseRoot, ColorVariantMatch.Scan(redColor));

            var baseOnly = ColorMenuStats.Compute(baseRoot, null);
            Assert.That(baseOnly.MaterialSlots, Is.EqualTo(2));
            Assert.That(baseOnly.ChangedSlots, Is.EqualTo(0));
            Assert.That(baseOnly.TextureBytes, Is.EqualTo(64 * 64 * 4));

            // The shared texture is counted once; a color menu does not add slots
            var withRed = ColorMenuStats.Compute(baseRoot, new[] { match });
            Assert.That(withRed.MaterialSlots, Is.EqualTo(2));
            Assert.That(withRed.ChangedSlots, Is.EqualTo(2), "Both meshes get other materials");

            // A color that leaves the accessory as is changes only the body's slot
            var bodyOnly = ColorVariantMatch.Compute(baseRoot, ColorVariantMatch.Scan(CreateOutfit("Outfit_RedBody", redMaterial, baseMaterial)));
            Assert.That(ColorMenuStats.Compute(baseRoot, new[] { bodyOnly }).ChangedSlots, Is.EqualTo(1));
            Assert.That(withRed.TextureBytes, Is.EqualTo(64 * 64 * 4 + 32 * 32 * 4));
        }

        private T Track<T>(T obj) where T : Object
        {
            _created.Add(obj);
            return obj;
        }

        private Material CreateMaterial(string name, Texture texture)
        {
            var shader = Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
            Assert.That(shader, Is.Not.Null);
            var material = Track(new Material(shader) { name = name, mainTexture = texture });
            return material;
        }

        private GameObject CreateOutfit(string name, Material body, Material accessory)
        {
            var root = Track(new GameObject(name));
            foreach (var (child, material) in new[] { ("Body", body), ("Accessory", accessory) })
            {
                var go = new GameObject(child);
                go.transform.SetParent(root.transform, false);
                // Mesh Info counts the slots of Renderers that have a mesh
                go.AddComponent<MeshFilter>().sharedMesh = Track(new Mesh());
                go.AddComponent<MeshRenderer>().sharedMaterial = material;
            }
            return root;
        }
    }

#if MODULAR_AVATAR_INSTALLED
    public class ColorMenuCreatorIntegrationTests
    {
        private const string TempFolderName = "__ColorMenuCreatorTests";
        private const string TempFolder = "Assets/" + TempFolderName;

        private Material _baseBody, _baseAcc, _redBody, _redAcc, _blueBody, _blueAcc, _greenBody, _greenAcc, _override;
        private GameObject _base, _red, _blue, _green, _avatarWithOutfit;
        private readonly List<GameObject> _sceneObjects = new List<GameObject>();
        private bool _originalVerboseLogs;

        [OneTimeSetUp]
        public void CreateAssets()
        {
            if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
            AssetDatabase.CreateFolder("Assets", TempFolderName);

            _baseBody = CreateMaterialAsset("BaseBody");
            _baseAcc = CreateMaterialAsset("BaseAcc");
            _redBody = CreateMaterialAsset("RedBody");
            _redAcc = CreateMaterialAsset("RedAcc");
            _blueBody = CreateMaterialAsset("BlueBody");
            _blueAcc = CreateMaterialAsset("BlueAcc");
            _greenBody = CreateMaterialAsset("GreenBody");
            _greenAcc = CreateMaterialAsset("GreenAcc");
            _override = CreateMaterialAsset("UserOverride");

            _base = SaveOutfit("Outfit_Base", _baseBody, _baseAcc);
            _red = SaveVariant("Outfit_Red", _redBody, _redAcc);
            _blue = SaveVariant("Outfit_Blue", _blueBody, _blueAcc);
            _green = SaveOutfit("Outfit_Green", _greenBody, _greenAcc); // Not a Variant of the base

            var avatar = new GameObject("AvatarWithOutfit");
            avatar.AddComponent<NDMFAvatarRoot>();
            PrefabUtility.InstantiatePrefab(_base, avatar.transform);
            _avatarWithOutfit = PrefabUtility.SaveAsPrefabAsset(avatar, $"{TempFolder}/AvatarWithOutfit.prefab");
            Object.DestroyImmediate(avatar);
        }

        [OneTimeTearDown]
        public void DeleteAssets()
        {
            if (AssetDatabase.IsValidFolder(TempFolder)) AssetDatabase.DeleteAsset(TempFolder);
        }

        [SetUp]
        public void SetUp()
        {
            _originalVerboseLogs = MAMaterialHelperDebug.VerboseMatchingLogs;
            MAMaterialHelperDebug.VerboseMatchingLogs = false;
        }

        [TearDown]
        public void TearDown()
        {
            MAMaterialHelperDebug.VerboseMatchingLogs = _originalVerboseLogs;
            foreach (var go in _sceneObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            _sceneObjects.Clear();
        }

        // ── Matching (preview and Match column) ──

        [Test]
        public void Match_Variant_MapsItsMaterialsOntoTheBaseRenderers()
        {
            var instance = PlaceOnAvatar(_base);
            var match = ColorVariantMatch.Compute(instance, ColorVariantMatch.Scan(_red));

            Assert.That(match.SourceRendererCount, Is.EqualTo(2));
            Assert.That(match.MatchedRendererCount, Is.EqualTo(2));
            Assert.That(match.ChangedSlotCount, Is.EqualTo(2));
            var body = instance.transform.Find("Body").GetComponent<Renderer>();
            Assert.That(match.PreviewMaterials[body], Is.EqualTo(new[] { _redBody }));
            // The scene is not touched
            Assert.That(body.sharedMaterials, Is.EqualTo(new[] { _baseBody }));
        }

        [Test]
        public void Match_BaseItself_ChangesNothing()
        {
            var instance = PlaceOnAvatar(_base);
            var match = ColorVariantMatch.Compute(instance, ColorVariantMatch.Scan(_base));

            Assert.That(match.MatchedRendererCount, Is.EqualTo(2));
            Assert.That(match.ChangedSlotCount, Is.EqualTo(0));
        }

        // ── Swap ──

        [Test]
        public void Swap_KeepsObjectsAndOverrides_RevertsOnlyMaterialOverrides()
        {
            var instance = PlaceOnAvatar(_base);
            var body = instance.transform.Find("Body");
            var acc = instance.transform.Find("Accessory");

            var addedChild = new GameObject("Color Menu");
            addedChild.transform.SetParent(instance.transform, false);
            body.gameObject.AddComponent<BoxCollider>();
            acc.localPosition = new Vector3(0, 1, 0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(acc);
            var bodyRenderer = body.GetComponent<MeshRenderer>();
            bodyRenderer.sharedMaterials = new[] { _override };
            PrefabUtility.RecordPrefabInstancePropertyModifications(bodyRenderer);

            Assert.That(PrefabSwapper.CanSwap(instance), Is.True);
            Assert.That(PrefabSwapper.FindMaterialOverrides(instance), Is.EqualTo(new Renderer[] { bodyRenderer }));

            PrefabSwapper.Swap(instance, _red, revertMaterialOverrides: true);

            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance), Is.EqualTo(AssetDatabase.GetAssetPath(_red)));
            Assert.That(instance.name, Is.EqualTo("Outfit_Red"));
            Assert.That(instance.transform.Find("Body"), Is.SameAs(body), "GameObjects are kept, so references stay valid");
            Assert.That(bodyRenderer.sharedMaterials, Is.EqualTo(new[] { _redBody }));
            Assert.That(acc.GetComponent<Renderer>().sharedMaterials, Is.EqualTo(new[] { _redAcc }));
            Assert.That(acc.localPosition, Is.EqualTo(new Vector3(0, 1, 0)));
            Assert.That(body.GetComponent<BoxCollider>(), Is.Not.Null);
            Assert.That(addedChild != null && addedChild.transform.parent == instance.transform, Is.True);
            Assert.That(PrefabSwapper.FindMaterialOverrides(instance), Is.Empty);
        }

        [Test]
        public void Swap_ToUnrelatedPrefabWithTheSameHierarchy()
        {
            var instance = PlaceOnAvatar(_base);
            var body = instance.transform.Find("Body");

            PrefabSwapper.Swap(instance, _green, revertMaterialOverrides: true);

            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance), Is.EqualTo(AssetDatabase.GetAssetPath(_green)));
            Assert.That(instance.transform.Find("Body"), Is.SameAs(body));
            Assert.That(body.GetComponent<Renderer>().sharedMaterials, Is.EqualTo(new[] { _greenBody }));
        }

        [Test]
        public void Swap_CanBeUndone()
        {
            var instance = PlaceOnAvatar(_base);
            Undo.IncrementCurrentGroup();

            PrefabSwapper.Swap(instance, _red, revertMaterialOverrides: true);
            Undo.PerformUndo();

            Assert.That(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(instance), Is.EqualTo(AssetDatabase.GetAssetPath(_base)));
            Assert.That(instance.transform.Find("Body").GetComponent<Renderer>().sharedMaterials, Is.EqualTo(new[] { _baseBody }));
        }

        [Test]
        public void Swap_IsNotAvailableForAnOutfitNestedInAnAvatarPrefab()
        {
            var avatar = (GameObject)PrefabUtility.InstantiatePrefab(_avatarWithOutfit);
            _sceneObjects.Add(avatar);
            var outfit = avatar.transform.Find("Outfit_Base").gameObject;

            Assert.That(PrefabUtility.GetNearestPrefabInstanceRoot(outfit), Is.SameAs(outfit));
            Assert.That(PrefabSwapper.CanSwap(outfit), Is.False);
        }

        // ── Building the menu ──

        [Test]
        public void Build_CreatesItemsInOrder_WithTheBaseAsDefaultItem()
        {
            var instance = PlaceOnAvatar(_base);
            var result = ColorMenuBuilder.Build(instance, new[]
            {
                new ColorMenuItemSpec { Name = "Blue", Colors = ColorVariantMatch.Scan(_blue) },
                new ColorMenuItemSpec { Name = "Base", Colors = null },
                new ColorMenuItemSpec { Name = "Red", Colors = ColorVariantMatch.Scan(_red) },
            }, ColorMenuMethod.MaterialSetter, bitWidth: null);

            Assert.That(result.Success, Is.True);
            var items = result.ColorMenu.transform.Cast<Transform>().ToList();
            Assert.That(items.Select(t => t.name), Is.EqualTo(new[] { "Blue", "Base", "Red" }));

            var baseItem = items[1];
            Assert.That(baseItem.GetComponent<ModularAvatarMenuItem>().isDefault, Is.True);
            Assert.That(baseItem.GetComponent<ModularAvatarMaterialSetter>(), Is.Null);

            Assert.That(items[0].GetComponent<ModularAvatarMenuItem>().isDefault, Is.False);
            Assert.That(items[0].GetComponent<ModularAvatarMaterialSetter>(), Is.Not.Null);
            Assert.That(items.Select(t => t.GetComponent<ModularAvatarMenuItem>().PortableControl.Parameter).Distinct().Count(), Is.EqualTo(1));
            Assert.That(result.ColorMenu.GetComponent<ModularAvatarParameters>(), Is.Null);
        }

        [Test]
        public void Build_ReplacesTheExistingMenu_AndKeepsItsParameterName()
        {
            var instance = PlaceOnAvatar(_base);
            var items = new[] { new ColorMenuItemSpec { Name = "Red", Colors = ColorVariantMatch.Scan(_red) } };

            var first = ColorMenuBuilder.Build(instance, items, ColorMenuMethod.MaterialSetter, null);
            var second = ColorMenuBuilder.Build(instance, items, ColorMenuMethod.MaterialSetter, null);

            Assert.That(instance.transform.Cast<Transform>().Count(t => t.name == MAMaterialHelperUtils.ColorMenuName), Is.EqualTo(1));
            Assert.That(second.ParameterName, Is.EqualTo(first.ParameterName));
        }

        [Test]
        public void Build_WhenNothingChanges_KeepsThePreviousMenu()
        {
            var instance = PlaceOnAvatar(_base);
            var previous = ColorMenuBuilder.Build(instance,
                new[] { new ColorMenuItemSpec { Name = "Red", Colors = ColorVariantMatch.Scan(_red) } },
                ColorMenuMethod.MaterialSetter, null);
            Assert.That(previous.Success, Is.True);

            var result = ColorMenuBuilder.Build(instance,
                new[] { new ColorMenuItemSpec { Name = "Empty", Colors = new List<MaterialSetupData>() } },
                ColorMenuMethod.MaterialSetter, null);

            Assert.That(result.Success, Is.False);
            var menu = ColorMenuBuilder.FindExistingMenu(instance);
            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.Cast<Transform>().Select(t => t.name), Is.EqualTo(new[] { "Red" }));
        }

#if KEP_MA_PARAMETER_BIT_WIDTH
        [Test]
        public void Build_WithBitWidth_DeclaresTheParameter()
        {
            var instance = PlaceOnAvatar(_base);
            var result = ColorMenuBuilder.Build(instance, new[]
            {
                new ColorMenuItemSpec { Name = "Base", Colors = null },
                new ColorMenuItemSpec { Name = "Red", Colors = ColorVariantMatch.Scan(_red) },
                new ColorMenuItemSpec { Name = "Blue", Colors = ColorVariantMatch.Scan(_blue) },
            }, ColorMenuMethod.MaterialSetter, bitWidth: 2);

            var parameters = result.ColorMenu.GetComponent<ModularAvatarParameters>();
            Assert.That(parameters, Is.Not.Null);
            var config = parameters.parameters.Single();
            Assert.That(config.nameOrPrefix, Is.EqualTo(result.ParameterName));
            Assert.That(config.syncType, Is.EqualTo(ParameterSyncType.Int));
            Assert.That(config.bitWidth, Is.EqualTo(2));
            Assert.That(config.saved, Is.True);
        }

        [Test]
        public void AppendingColors_RaisesTheDeclaredBitWidth()
        {
            var instance = PlaceOnAvatar(_base);
            var result = ColorMenuBuilder.Build(instance, new[]
            {
                new ColorMenuItemSpec { Name = "Base", Colors = null },
                new ColorMenuItemSpec { Name = "Red", Colors = ColorVariantMatch.Scan(_red) },
                new ColorMenuItemSpec { Name = "Blue", Colors = ColorVariantMatch.Scan(_blue) },
                new ColorMenuItemSpec { Name = "Green", Colors = ColorVariantMatch.Scan(_green) },
            }, ColorMenuMethod.MaterialSetter, bitWidth: 2);
            var menu = result.ColorMenu.transform;

            // 4 values fit in 2 bits
            ModularAvatarIntegration.EnsureParameterBitWidthFits(menu, result.ParameterName);
            Assert.That(menu.GetComponent<ModularAvatarParameters>().parameters.Single().bitWidth, Is.EqualTo(2));

            // A fifth value needs 3 bits
            ModularAvatarIntegration.CreateMenuToggleVariation(menu, "Color5", 5, instance.name, result.ParameterName);
            ModularAvatarIntegration.EnsureParameterBitWidthFits(menu, result.ParameterName);
            Assert.That(menu.GetComponent<ModularAvatarParameters>().parameters.Single().bitWidth, Is.EqualTo(3));
        }
#endif

        // ── Window ──

        [Test]
        public void Window_ListsTheBaseAndColors_AndCreatesTheMenuFromCheckedRows()
        {
            var instance = PlaceOnAvatar(_base);
            var window = ScriptableObject.CreateInstance<ColorMenuCreatorWindow>();
            try
            {
                window.CreateGUI();
                window.SetBase(instance, startNewList: true);
                window.AddSources(new List<GameObject> { _red, _blue, _red });

                var rows = window.rootVisualElement.Query(className: "color-row").ToList();
                Assert.That(rows.Count, Is.EqualTo(3), "The base is listed first and duplicates are skipped");
                Assert.That(rows[0].ClassListContains("color-row--base"), Is.True);
                var names = window.rootVisualElement.Query<Label>(className: "color-row-name").ToList().Select(l => l.text);
                Assert.That(names, Is.EqualTo(new[] { "Base", "Red", "Blue" }));

                // Every row starts checked; unchecking Blue leaves it out of the menu
                var checks = window.rootVisualElement.Query<Toggle>(className: "color-row-include").ToList();
                Assert.That(checks.Select(c => c.value), Is.EqualTo(new[] { true, true, true }));
                window.SetIncluded((ColorEntry)rows[2].userData, false);
                Assert.That(rows[2].ClassListContains("color-row--excluded"), Is.True);
                Assert.That(checks[2].value, Is.False);

                window.OnCreateClicked();

                var menu = ColorMenuBuilder.FindExistingMenu(instance);
                Assert.That(menu, Is.Not.Null);
                Assert.That(menu.Cast<Transform>().Select(t => t.name), Is.EqualTo(new[] { "Base", "Red" }));
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }

        [Test]
        public void Window_TakesSceneObjectsWithTheirOverrides_ButNotTheBase()
        {
            var instance = PlaceOnAvatar(_base);
            var avatar = instance.transform.parent.gameObject;

            // A Red instance with a material changed on the instance, outside the avatar
            var tweaked = (GameObject)PrefabUtility.InstantiatePrefab(_red);
            _sceneObjects.Add(tweaked);
            tweaked.name = "Outfit_Custom";
            var tweakedBody = tweaked.transform.Find("Body").GetComponent<Renderer>();
            tweakedBody.sharedMaterials = new[] { _override };
            PrefabUtility.RecordPrefabInstancePropertyModifications(tweakedBody);

            var window = ScriptableObject.CreateInstance<ColorMenuCreatorWindow>();
            try
            {
                window.CreateGUI();
                window.SetBase(instance, startNewList: true);
                // The base, a mesh inside it (standing for the base) and the avatar around it are refused
                window.AddSources(new List<GameObject> { tweaked, instance, instance.transform.Find("Body").gameObject, avatar });

                var rows = window.rootVisualElement.Query(className: "color-row").ToList();
                Assert.That(rows.Count, Is.EqualTo(2));
                var entry = (ColorEntry)rows[1].userData;
                Assert.That(entry.prefab, Is.SameAs(tweaked));
                Assert.That(entry.EffectiveName, Is.EqualTo("Custom"));
                Assert.That(rows[1].Q<Button>(className: "color-row-swap").enabledSelf, Is.False, "Swap cannot take instance overrides along");

                var note = window.rootVisualElement.Q<Label>(className: "scene-source-note");
                Assert.That(note.style.display.value, Is.EqualTo(DisplayStyle.None));

                window.OnCreateClicked();

                var item = ColorMenuBuilder.FindExistingMenu(instance).Find("Custom");
                Assert.That(item, Is.Not.Null);
                var setMaterials = item.GetComponents<ModularAvatarMaterialSetter>()
                    .SelectMany(s => s.Objects).Select(o => o.Material).ToList();
                Assert.That(setMaterials, Has.Member(_override), "The instance override is what the menu sets");
                Assert.That(setMaterials, Has.No.Member(_redBody));

                // A source left inside the avatar would be built with it
                var inAvatar = (GameObject)PrefabUtility.InstantiatePrefab(_blue, avatar.transform);
                window.AddSources(new List<GameObject> { inAvatar });
                Assert.That(note.style.display.value, Is.EqualTo(DisplayStyle.Flex));
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }

        [Test]
        public void Window_IgnoredWords_MatchObjectsWhoseNamesCarryAnExtraWord()
        {
            var instance = PlaceOnAvatar(_base);

            // A color whose objects all carry the outfit name, which the base's objects lack
            var prefixed = new GameObject("Outfit_Prefixed");
            _sceneObjects.Add(prefixed);
            AddRenderer(prefixed.transform, "Outfit_Body", _redBody);
            AddRenderer(prefixed.transform, "Outfit_Accessory", _redAcc);

            var window = ScriptableObject.CreateInstance<ColorMenuCreatorWindow>();
            try
            {
                window.CreateGUI();
                window.SetBase(instance, startNewList: true);
                window.AddSources(new List<GameObject> { prefixed });

                var entry = (ColorEntry)window.rootVisualElement.Query(className: "color-row").ToList()[1].userData;
                Assert.That(entry.match.MatchedRendererCount, Is.EqualTo(0));

                // The shared word is offered
                var suggestionBox = window.rootVisualElement.Q(className: "ignored-words-suggestion");
                Assert.That(suggestionBox.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(suggestionBox.Query<Button>().ToList().Select(b => b.text), Is.EqualTo(new[] { "+ Outfit" }));

                var inEffect = window.rootVisualElement.Q<Label>(className: "ignored-words-in-effect");
                Assert.That(inEffect.style.display.value, Is.EqualTo(DisplayStyle.None));

                window.AddIgnoredWord("Outfit");
                // The field is in the Advanced foldout; the colors section shows the words in effect
                var field = window.rootVisualElement.Q<Foldout>(className: "advanced-foldout")
                    .Q(className: "ignored-words-row").Q<TextField>();
                Assert.That(field.value, Is.EqualTo("Outfit"));
                Assert.That(inEffect.style.display.value, Is.EqualTo(DisplayStyle.Flex));
                Assert.That(inEffect.text, Does.EndWith("Outfit"));
                Assert.That(entry.match.MatchedRendererCount, Is.EqualTo(2));
                Assert.That(suggestionBox.style.display.value, Is.EqualTo(DisplayStyle.None), "Nothing left to suggest");

                window.AddIgnoredWord("Karin");
                Assert.That(field.value, Is.EqualTo("Outfit, Karin"));
                window.SetIgnoredNameWords(" outfit ");
                Assert.That(field.value, Is.EqualTo("outfit"));
                Assert.That(entry.match.MatchedRendererCount, Is.EqualTo(2));
                Assert.That(entry.match.PreviewMaterials[instance.transform.Find("Body").GetComponent<Renderer>()],
                    Is.EqualTo(new[] { _redBody }));

                window.OnCreateClicked();

                var item = ColorMenuBuilder.FindExistingMenu(instance).Find(entry.EffectiveName);
                Assert.That(item, Is.Not.Null);
                var setObjects = item.GetComponents<ModularAvatarMaterialSetter>().SelectMany(s => s.Objects).ToList();
                Assert.That(setObjects.Select(o => (o.Object.Get(item).name, o.Material)), Is.EquivalentTo(new[]
                {
                    ("Body", _redBody),
                    ("Accessory", _redAcc),
                }));

                // The words belong to the outfit: a new list starts without them
                window.SetBase(PlaceOnAvatar(_green), startNewList: true);
                Assert.That(field.value, Is.Empty);
                Assert.That(inEffect.style.display.value, Is.EqualTo(DisplayStyle.None));
            }
            finally
            {
                Object.DestroyImmediate(window);
            }
        }

        // ── Helpers ──

        private GameObject PlaceOnAvatar(GameObject prefab)
        {
            var avatar = new GameObject("Avatar");
            avatar.AddComponent<NDMFAvatarRoot>();
            _sceneObjects.Add(avatar);
            return (GameObject)PrefabUtility.InstantiatePrefab(prefab, avatar.transform);
        }

        private static Material CreateMaterialAsset(string name)
        {
            var material = new Material(Shader.Find("Hidden/InternalErrorShader")) { name = name };
            AssetDatabase.CreateAsset(material, $"{TempFolder}/{name}.mat");
            return material;
        }

        private static GameObject SaveOutfit(string name, Material body, Material acc)
        {
            var root = new GameObject(name);
            AddRenderer(root.transform, "Body", body);
            AddRenderer(root.transform, "Accessory", acc);
            var asset = PrefabUtility.SaveAsPrefabAsset(root, $"{TempFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return asset;
        }

        private GameObject SaveVariant(string name, Material body, Material acc)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(_base);
            instance.transform.Find("Body").GetComponent<Renderer>().sharedMaterials = new[] { body };
            instance.transform.Find("Accessory").GetComponent<Renderer>().sharedMaterials = new[] { acc };
            var asset = PrefabUtility.SaveAsPrefabAsset(instance, $"{TempFolder}/{name}.prefab");
            Object.DestroyImmediate(instance);
            return asset;
        }

        private static void AddRenderer(Transform parent, string name, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { material };
        }
    }
#endif
}
