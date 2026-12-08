using System;
using System.Collections.Generic;
using System.Linq;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.EditorPlus;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
#if NDMF_INSTALLED
using nadena.dev.ndmf.runtime;
#endif

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// One color of the menu: a color Prefab and its menu item name. The base Prefab is one of them.
    /// </summary>
    [Serializable]
    internal sealed class ColorEntry
    {
        /// <summary>
        /// Source of the colors: a Prefab asset, or an object in the scene (read with its instance
        /// overrides, as the right-click Copy Color Variants does).
        /// </summary>
        public GameObject prefab;

        /// <summary>Whether the color becomes a menu item; unchecked rows are only previewed.</summary>
        public bool included = true;

        /// <summary>Name derived from the Prefab names (see <see cref="ColorNameDeriver"/>).</summary>
        public string autoName;

        /// <summary>Name typed by the user; null or empty to use <see cref="autoName"/>.</summary>
        public string customName;

        // Recomputed after a domain reload
        [NonSerialized] public GameObject scannedPrefab;
        [NonSerialized] public List<MaterialSetupData> scanned;
        [NonSerialized] public ColorVariantMatch match;

        /// <summary>A scene object rather than an asset; its colors can change while the window is open.</summary>
        public bool IsSceneObject => prefab != null && !EditorUtility.IsPersistent(prefab);

        public string EffectiveName
        {
            get
            {
                if (!string.IsNullOrEmpty(customName)) return customName;
                if (!string.IsNullOrEmpty(autoName)) return autoName;
                return prefab != null ? prefab.name : "";
            }
        }
    }

    /// <summary>
    /// Color Menu Creator: builds a color menu from color Prefabs dropped into a list, previewing each
    /// color on the base outfit instance in the scene (NDMF) and swapping the instance to a color.
    /// <para>
    /// Partial class split by section: this file holds the lifecycle, the base section and the create
    /// action; <c>.ColorList.cs</c> the color list, <c>.Preview.cs</c> the preview row and
    /// <c>.MenuSettings.cs</c> the menu settings.
    /// </para>
    /// </summary>
    internal partial class ColorMenuCreatorWindow : EditorWindow
    {
        private const string StyleSheetPath =
            "Packages/net.kanameliser.editor-plus/Editor/MAMaterialHelper/ColorMenuCreator/ColorMenuCreatorWindow.uss";

        [SerializeField] private GameObject _base;
        [SerializeField] private List<ColorEntry> _entries = new List<ColorEntry>();

        /// <summary>Prefab asset of <see cref="_base"/>; refreshed by <see cref="RefreshAll"/>.</summary>
        private GameObject _baseAsset;

        /// <summary>Detects changes of the base that need a refresh, see <see cref="OnHierarchyChanged"/>.</summary>
        private string _baseSignature;

        /// <summary>Message of the base alert; kept so it survives a rebuild or a window not built yet.</summary>
        private string _baseAlertKey;

        private ObjectField _baseField;
        private Label _baseHint;
        private Label _baseAlert;
        private Label _baseNote;
        private Button _createButton;
        private Label _createHint;

        // ────────────────────────────────────────────────
        // Opening
        // ────────────────────────────────────────────────

        /// <summary>Opens the window without a base (Tools menu).</summary>
        public static void ShowWindow()
        {
            GetOrCreateWindow();
        }

        /// <summary>
        /// Opens the window with <paramref name="selected"/> (or the Prefab instance containing it) as the
        /// base. A different base than the open one starts a new list.
        /// </summary>
        public static void Open(GameObject selected)
        {
            var window = GetOrCreateWindow();
            var root = NormalizeBase(selected);
            if (root == null || !IsValidBase(root, out _))
            {
                window.SetBaseFieldAlert(root == null ? "colorMenuCreator.base.notPrefabInstance" : "colorMenuCreator.base.notInAvatar");
                return;
            }

            window.SetBase(root, startNewList: root != window._base);
        }

        /// <summary>Sets a valid base; <paramref name="startNewList"/> clears the colors of the previous base.</summary>
        internal void SetBase(GameObject root, bool startNewList)
        {
            if (startNewList)
            {
                _entries.Clear();
                _previewEntry = null;
                _ignoredNameWords = "";
                _ignoredWordsField?.SetValueWithoutNotify("");
            }
            _base = root;
            SetBaseFieldAlert(null);
            RefreshAll();
        }

        private static ColorMenuCreatorWindow GetOrCreateWindow()
        {
            var window = GetWindow<ColorMenuCreatorWindow>();
            window.titleContent = new GUIContent("Color Menu Creator");
            window.minSize = new Vector2(520, 420);
            return window;
        }

        // ────────────────────────────────────────────────
        // Lifecycle
        // ────────────────────────────────────────────────

        private void OnEnable()
        {
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
            Undo.undoRedoPerformed += OnUndoRedo;
        }

        private void OnDisable()
        {
            EditorApplication.hierarchyChanged -= OnHierarchyChanged;
            Undo.undoRedoPerformed -= OnUndoRedo;

            // Closing the window (or a domain reload) must not leave a preview behind
            ColorMenuPreview.Clear();
        }

        public void CreateGUI()
        {
            BuildUI();
        }

        /// <summary>
        /// Builds the whole UI from the current state. Also called on language change: every text is
        /// set from <see cref="Localization.S(string)"/> while building, so rebuilding relocalizes it.
        /// </summary>
        private void BuildUI()
        {
            var root = rootVisualElement;
            root.Clear();

            // Never clear root.styleSheets: it also holds the editor's default styles (fonts, icon sizes)
            var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>(StyleSheetPath);
            if (styleSheet != null && !root.styleSheets.Contains(styleSheet)) root.styleSheets.Add(styleSheet);

            var scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("main-container");
            root.Add(scroll);

            var langSwitcher = new IMGUIContainer(Localization.ShowLanguageUI);
            langSwitcher.AddToClassList("language-switcher");
            scroll.Add(langSwitcher);

            CreateBaseSection(scroll);
            CreateColorListSection(scroll);
            CreateMenuSettingsSection(scroll);
            CreateActionSection(scroll);

            // Texts are set already, but NDMF also applies the font bundled for the language here;
            // without it, CJK text falls back to mixed system fonts
            Localization.LocalizeUIElements(root);

            // The handle is the scroll view: a rebuild drops it, and the guard skips callbacks
            // registered by earlier builds that have not been collected yet
            Localization.RegisterLanguageChangeCallback(scroll, s =>
            {
                if (s.panel != null) BuildUI();
            });

            RefreshAll();
        }

        private void OnHierarchyChanged()
        {
            // Hierarchy changes are frequent (NDMF preview proxies included); refresh only when the base
            // itself changed: deleted, swapped (e.g. by Undo), restructured, or its Color Menu changed
            string signature = ComputeBaseSignature();
            if (signature == _baseSignature) return;
            RefreshAll();
        }

        private void OnUndoRedo()
        {
            RefreshAll();
        }

        private string ComputeBaseSignature()
        {
            if (_base == null) return "";
            return string.Join("|",
                _base.GetInstanceID(),
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(_base),
                _base.GetComponentsInChildren<Renderer>(true).Length,
                ColorMenuBuilder.FindExistingMenu(_base) != null,
                // A deleted scene source turns its row empty
                _entries.Count(e => e.IsSceneObject));
        }

        /// <summary>Recomputes everything derived from the state and refreshes every section.</summary>
        private void RefreshAll()
        {
            if (_base == null) _base = null; // Drop a destroyed object so field and checks agree
            _baseAsset = GetBaseAsset();
            _baseSignature = ComputeBaseSignature();

            EnsureBaseEntry();
            RecomputeMatches();

            if (_baseField == null) return; // UI not built yet

            RefreshBaseSection();
            RebuildRows();
            RefreshPreview();
            RefreshIgnoredWordSuggestions();
            RefreshMenuSettings();
            RefreshCreateButton();
        }

        // ────────────────────────────────────────────────
        // Section: Base
        // ────────────────────────────────────────────────

        private void CreateBaseSection(VisualElement container)
        {
            var section = new VisualElement();
            section.AddToClassList("section-container");

            var label = new Label(Localization.S("colorMenuCreator.base"));
            label.AddToClassList("section-label");
            section.Add(label);

            _baseField = new ObjectField
            {
                objectType = typeof(GameObject),
                allowSceneObjects = true,
                tooltip = Localization.S("colorMenuCreator.base.tooltip"),
            };
            _baseField.SetValueWithoutNotify(_base);
            _baseField.RegisterValueChangedCallback(evt => OnBaseFieldChanged(evt.newValue as GameObject, evt.previousValue as GameObject));
            section.Add(_baseField);

            _baseHint = new Label(Localization.S("colorMenuCreator.base.hint"));
            _baseHint.AddToClassList("hint-label");
            section.Add(_baseHint);

            _baseAlert = CreateWarningBox();
            section.Add(_baseAlert);
            SetBaseFieldAlert(_baseAlertKey);

            _baseNote = new Label();
            _baseNote.AddToClassList("info-box");
            section.Add(_baseNote);

            container.Add(section);
        }

        private void OnBaseFieldChanged(GameObject selected, GameObject previous)
        {
            if (selected == null)
            {
                _base = null;
                SetBaseFieldAlert(null);
                RefreshAll();
                return;
            }

            var root = NormalizeBase(selected);
            string messageKey = "colorMenuCreator.base.notPrefabInstance";
            if (root == null || !IsValidBase(root, out messageKey))
            {
                _baseField.SetValueWithoutNotify(previous);
                SetBaseFieldAlert(messageKey ?? "colorMenuCreator.base.notPrefabInstance");
                return;
            }

            // A child (e.g. a mesh) stands for the Prefab instance containing it. The list is kept: the
            // new base may be another color of the same outfit
            _base = root;
            SetBaseFieldAlert(null);
            RefreshAll();
        }

        private void SetBaseFieldAlert(string messageKey)
        {
            _baseAlertKey = messageKey;
            if (_baseAlert == null) return;
            if (messageKey == null) HideWarningBox(_baseAlert);
            else ShowWarningBox(_baseAlert, messageKey);
        }

        private void RefreshBaseSection()
        {
            _baseField.SetValueWithoutNotify(_base);
            _baseHint.style.display = _base == null ? DisplayStyle.Flex : DisplayStyle.None;

            bool nested = _base != null && !PrefabSwapper.CanSwap(_base);
            _baseNote.text = nested ? Localization.S("colorMenuCreator.base.nested") : "";
            _baseNote.style.display = nested ? DisplayStyle.Flex : DisplayStyle.None;
        }

        /// <summary>The Prefab instance root for <paramref name="selected"/>, or null when it is not in one.</summary>
        private static GameObject NormalizeBase(GameObject selected)
        {
            if (selected == null || EditorUtility.IsPersistent(selected)) return null;
            return PrefabUtility.GetNearestPrefabInstanceRoot(selected);
        }

        /// <summary>
        /// The avatar <paramref name="transform"/> sits in, or null. NDMF decides when it is installed. Without it
        /// (a world project, for one) the window cannot be opened, as its menu items need Modular Avatar, but the
        /// code still has to compile, so the VRChat avatar descriptor alone tells there.
        /// </summary>
        private static Transform FindAvatarInParents(Transform transform)
        {
#if NDMF_INSTALLED
            return RuntimeUtil.FindAvatarInParents(transform);
#else
            return Kanameliser.EditorPlus.ComponentCopier.AvatarRoots.Find(transform);
#endif
        }

        /// <summary>A base must be in an avatar, where Modular Avatar can build its menu.</summary>
        private static bool IsValidBase(GameObject root, out string messageKey)
        {
            messageKey = null;
            if (root == null || EditorUtility.IsPersistent(root)) return false;
            if (FindAvatarInParents(root.transform) == null)
            {
                messageKey = "colorMenuCreator.base.notInAvatar";
                return false;
            }
            return true;
        }

        private bool HasValidBase => _base != null && IsValidBase(_base, out _);

        private GameObject GetBaseAsset()
        {
            if (_base == null) return null;
            string path = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(_base);
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private bool IsBaseEntry(ColorEntry entry)
        {
            return entry != null && entry.prefab != null && entry.prefab == _baseAsset;
        }

        /// <summary>Adds the base Prefab to the top of the list when it is not listed yet.</summary>
        private void EnsureBaseEntry()
        {
            if (_baseAsset == null || _entries.Any(e => e.prefab == _baseAsset)) return;
            _entries.Insert(0, new ColorEntry { prefab = _baseAsset });
            RecomputeNames();
        }

        // ────────────────────────────────────────────────
        // Section: Create
        // ────────────────────────────────────────────────

        private void CreateActionSection(VisualElement container)
        {
            var section = new VisualElement();
            section.AddToClassList("action-section");

            _createHint = new Label();
            _createHint.AddToClassList("hint-label");
            _createHint.AddToClassList("create-hint");
            section.Add(_createHint);

            _createButton = new Button(OnCreateClicked) { text = Localization.S("colorMenuCreator.create") };
            _createButton.AddToClassList("create-button");
            section.Add(_createButton);

            container.Add(section);
        }

        private void RefreshCreateButton()
        {
            bool hasColor = _entries.Any(e => e.prefab != null && e.included && !IsBaseEntry(e));
            _createButton.SetEnabled(HasValidBase && hasColor);

            string hint = !HasValidBase ? Localization.S("colorMenuCreator.create.needBase")
                : !hasColor ? Localization.S("colorMenuCreator.create.needColor")
                : ColorMenuBuilder.FindExistingMenu(_base) != null ? Localization.S("colorMenuCreator.create.willReplace")
                : "";
            _createHint.text = hint;
            _createHint.style.display = string.IsNullOrEmpty(hint) ? DisplayStyle.None : DisplayStyle.Flex;
        }

        internal void OnCreateClicked()
        {
            if (!HasValidBase) return;

            // Scene sources are read again, so the menu gets their colors as they are now
            RecomputeMatches();

            var items = new List<ColorMenuItemSpec>();
            foreach (var entry in _entries)
            {
                if (entry.prefab == null || !entry.included) continue;
                bool isBase = IsBaseEntry(entry);
                items.Add(new ColorMenuItemSpec
                {
                    Name = entry.EffectiveName,
                    Colors = isBase ? null : entry.scanned,
                });
            }
            if (items.All(i => i.Colors == null)) return;

            if (ColorMenuBuilder.FindExistingMenu(_base) != null &&
                !EditorUtility.DisplayDialog(
                    Localization.S("colorMenuCreator.create.replaceTitle"),
                    Localization.S("colorMenuCreator.create.replaceMessage", _base.name),
                    Localization.S("colorMenuCreator.create.replaceOk"),
                    Localization.S("common.cancel")))
            {
                return;
            }

            ColorMenuBuildResult result;
            try
            {
                result = ColorMenuBuilder.Build(_base, items, Method, EffectiveBitWidth, NameTrimmer);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                MAMaterialHelperUtils.ShowErrorDialog(Localization.S("colorMenuCreator.create.failed", e.Message));
                RefreshAll();
                return;
            }

            if (!result.Success)
            {
                MAMaterialHelperUtils.ShowErrorDialog(Localization.S("maMaterialHelper.noMatchingObjects"));
                RefreshAll();
                return;
            }

            if (result.Warnings.Count > 0)
            {
                MAMaterialHelperUtils.ShowInfoDialog(string.Join("\n\n", result.Warnings));
            }

            Selection.activeGameObject = result.ColorMenu;
            EditorGUIUtility.PingObject(result.ColorMenu);
            RefreshAll();
        }

        // ────────────────────────────────────────────────
        // Helpers
        // ────────────────────────────────────────────────

        private static Label CreateWarningBox()
        {
            var box = new Label();
            box.AddToClassList("warning-box");
            box.style.display = DisplayStyle.None;
            return box;
        }

        private static void ShowWarningBox(Label box, string messageKey, params object[] args)
        {
            if (box == null) return;
            box.text = args.Length > 0 ? Localization.S(messageKey, args) : Localization.S(messageKey);
            box.style.display = DisplayStyle.Flex;
        }

        private static void HideWarningBox(Label box)
        {
            if (box == null) return;
            box.style.display = DisplayStyle.None;
        }
    }
}
