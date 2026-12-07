using System;
using System.Collections.Generic;
using System.Linq;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.EditorPlus;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    internal partial class ColorMenuCreatorWindow
    {
        // ────────────────────────────────────────────────
        // Section: Menu
        //
        //   Texture memory  45.3 MB (base only 30.1 MB)
        //   Material slots  12 (8 changed by the menu)
        //                   [note: AAO does not merge the changed meshes; merge them by hand]
        //   ▼ Advanced
        //   Method    [Material Setter ▼]
        //   Bits      ☐ Reduce the parameter bit count  [3 bits ▼]
        //             4 colors need 2 bits. / 3 bits: up to 8 colors (4 more)
        //   Match exclusions  [Outfit             ]   (see the colors section)
        //
        // Rows share one label column (as the Batch Generator's output settings), also inside the
        // foldout, whose indent is removed in the USS.
        // ────────────────────────────────────────────────

        private const string PrefsPrefix = "Kanameliser.EditorPlus.ColorMenuCreator.";
        private const string MethodKey = PrefsPrefix + "Method";
        private const string ReduceBitsKey = PrefsPrefix + "ReduceBits";
        private const string AdvancedOpenKey = PrefsPrefix + "AdvancedOpen";

        /// <summary>Bit width chosen in the popup; 0 or out of range means the smallest that fits.</summary>
        [SerializeField] private int _bitWidth;

        private Toggle _reduceBitsToggle;
        private VisualElement _bitWidthSlot;
        private Label _bitInfo;
        private Label _bitNote;
        private Label _textureMemoryLabel;
        private Label _materialSlotsLabel;
        private Label _mergeNote;

        private static ColorMenuMethod Method
        {
            get
            {
                int value = EditorPrefs.GetInt(MethodKey, (int)ColorMenuMethod.MaterialSetter);
                return Enum.IsDefined(typeof(ColorMenuMethod), value) ? (ColorMenuMethod)value : ColorMenuMethod.MaterialSetter;
            }
            set => EditorPrefs.SetInt(MethodKey, (int)value);
        }

        private static bool ReduceBits
        {
            get => EditorPrefs.GetBool(ReduceBitsKey, false);
            set => EditorPrefs.SetBool(ReduceBitsKey, value);
        }

        /// <summary>
        /// Values the menu parameter uses: one per checked color, plus 0 for the base color, which the
        /// menu shows whether or not the base row is checked (as its item or as "nothing selected").
        /// </summary>
        private int ColorCount => _entries.Count(e => e.prefab != null && e.included && !IsBaseEntry(e)) + 1;

        private bool HasIncludedColor => _entries.Any(e => e.prefab != null && e.included && !IsBaseEntry(e));

        private bool CanReduceBits => ModularAvatarIntegration.SupportsParameterBitWidth
                                      && !ParameterBitWidth.FitsInBool(ColorCount)
                                      && ParameterBitWidth.RequiredIntBits(ColorCount) <= ParameterBitWidth.MaxIntBits;

        /// <summary>Bit width to declare, or null to leave the parameter to Modular Avatar (8-bit Int or Bool).</summary>
        private int? EffectiveBitWidth => ReduceBits && CanReduceBits ? ClampBitWidth(_bitWidth) : (int?)null;

        private int ClampBitWidth(int bits)
        {
            int required = ParameterBitWidth.RequiredIntBits(ColorCount);
            return bits < required || bits > ParameterBitWidth.MaxIntBits ? required : bits;
        }

        private void CreateMenuSettingsSection(VisualElement container)
        {
            var section = new VisualElement();
            section.AddToClassList("section-container");

            var label = new Label(Localization.S("colorMenuCreator.menu"));
            label.AddToClassList("section-label");
            section.Add(label);

            var textureRow = CreateSettingsRow(Localization.S("colorMenuCreator.stats.textureMemory"), out var textureArea);
            textureRow.tooltip = Localization.S("colorMenuCreator.stats.textureMemory.tooltip");
            _textureMemoryLabel = new Label();
            _textureMemoryLabel.AddToClassList("stats-value");
            textureArea.Add(_textureMemoryLabel);
            section.Add(textureRow);

            var slotsRow = CreateSettingsRow(Localization.S("colorMenuCreator.stats.materialSlots"), out var slotsArea);
            slotsRow.tooltip = Localization.S("colorMenuCreator.stats.materialSlots.tooltip");
            _materialSlotsLabel = new Label();
            _materialSlotsLabel.AddToClassList("stats-value");
            slotsArea.Add(_materialSlotsLabel);
            section.Add(slotsRow);

            _mergeNote = new Label();
            _mergeNote.AddToClassList("info-box");
            _mergeNote.AddToClassList("settings-sub");
            section.Add(_mergeNote);

            var advanced = new Foldout
            {
                text = Localization.S("colorMenuCreator.menu.advanced"),
                value = EditorPrefs.GetBool(AdvancedOpenKey, false),
            };
            advanced.AddToClassList("advanced-foldout");
            advanced.RegisterValueChangedCallback(evt =>
            {
                // Nested toggles bubble ChangeEvent<bool> up here, so only react to our own
                if (evt.target == advanced) EditorPrefs.SetBool(AdvancedOpenKey, evt.newValue);
            });

            var methods = Enum.GetValues(typeof(ColorMenuMethod)).Cast<ColorMenuMethod>().ToList();
            advanced.Add(CreateSettingsRow(Localization.S("colorMenuCreator.menu.method"), out var methodArea));
            var methodField = new PopupField<ColorMenuMethod>(methods, Method, FormatMethod, FormatMethod)
            {
                tooltip = Localization.S("colorMenuCreator.menu.method.tooltip"),
            };
            methodField.AddToClassList("settings-field");
            methodField.RegisterValueChangedCallback(evt => Method = evt.newValue);
            methodArea.Add(methodField);

            advanced.Add(CreateSettingsRow(Localization.S("colorMenuCreator.bits.width"), out var bitsArea));
            _reduceBitsToggle = new Toggle
            {
                text = Localization.S("colorMenuCreator.bits.reduce"),
                value = ReduceBits,
                tooltip = Localization.S("colorMenuCreator.bits.reduce.tooltip"),
            };
            _reduceBitsToggle.AddToClassList("settings-toggle");
            _reduceBitsToggle.RegisterValueChangedCallback(evt =>
            {
                ReduceBits = evt.newValue;
                RefreshMenuSettings();
            });
            bitsArea.Add(_reduceBitsToggle);

            _bitWidthSlot = new VisualElement();
            _bitWidthSlot.AddToClassList("bit-width-slot");
            bitsArea.Add(_bitWidthSlot);

            _bitInfo = new Label();
            _bitInfo.AddToClassList("hint-label");
            _bitInfo.AddToClassList("settings-sub");
            advanced.Add(_bitInfo);

            _bitNote = new Label();
            _bitNote.AddToClassList("info-box");
            _bitNote.AddToClassList("settings-sub");
            advanced.Add(_bitNote);

            CreateIgnoredWordsRow(advanced);

            section.Add(advanced);
            container.Add(section);
        }

        /// <summary>A row with a label in the shared label column and an area for its controls.</summary>
        private static VisualElement CreateSettingsRow(string labelText, out VisualElement fieldArea)
        {
            var row = new VisualElement();
            row.AddToClassList("settings-row");

            var label = new Label(labelText);
            label.AddToClassList("settings-label");
            row.Add(label);

            fieldArea = new VisualElement();
            fieldArea.AddToClassList("settings-field-area");
            row.Add(fieldArea);
            return row;
        }

        private static string FormatMethod(ColorMenuMethod method)
        {
            switch (method)
            {
                case ColorMenuMethod.MaterialSetterAllSlots: return Localization.S("colorMenuCreator.method.setterAllSlots");
                case ColorMenuMethod.MaterialSwap: return Localization.S("colorMenuCreator.method.swap");
                case ColorMenuMethod.MaterialSwapPerObject: return Localization.S("colorMenuCreator.method.swapPerObject");
                default: return Localization.S("colorMenuCreator.method.setter");
            }
        }

        private void RefreshMenuSettings()
        {
            if (_reduceBitsToggle == null) return;

            RefreshStats();

            int colors = ColorCount;
            bool supported = ModularAvatarIntegration.SupportsParameterBitWidth;
            bool canReduce = CanReduceBits;

            _reduceBitsToggle.SetValueWithoutNotify(ReduceBits);
            _reduceBitsToggle.SetEnabled(canReduce);

            string note = !supported ? Localization.S("colorMenuCreator.bits.requiresMA")
                : HasIncludedColor && ParameterBitWidth.FitsInBool(colors) ? Localization.S("colorMenuCreator.bits.fitsInBool")
                : "";
            _bitNote.text = note;
            _bitNote.style.display = string.IsNullOrEmpty(note) ? DisplayStyle.None : DisplayStyle.Flex;

            _bitWidthSlot.Clear();
            bool showBits = canReduce;
            if (showBits)
            {
                int required = ParameterBitWidth.RequiredIntBits(colors);
                _bitWidth = ClampBitWidth(_bitWidth);

                var choices = Enumerable.Range(required, ParameterBitWidth.MaxIntBits - required + 1).ToList();
                // With T = int the choice-index overload is picked, so pass the index of the value
                var bitsField = new PopupField<int>(choices, choices.IndexOf(_bitWidth), FormatBits, FormatBits);
                bitsField.AddToClassList("bit-width-field");
                bitsField.SetEnabled(ReduceBits);
                bitsField.RegisterValueChangedCallback(evt =>
                {
                    _bitWidth = evt.newValue;
                    RefreshBitInfo();
                });
                _bitWidthSlot.Add(bitsField);
            }

            RefreshBitInfo();
        }

        private void RefreshBitInfo()
        {
            int colors = ColorCount;
            if (!CanReduceBits)
            {
                _bitInfo.style.display = DisplayStyle.None;
                return;
            }

            int required = ParameterBitWidth.RequiredIntBits(colors);
            var lines = new List<string> { Localization.S("colorMenuCreator.bits.required", colors, required) };
            if (ReduceBits)
            {
                int bits = ClampBitWidth(_bitWidth);
                int capacity = ParameterBitWidth.Capacity(bits);
                lines.Add(Localization.S("colorMenuCreator.bits.capacity", bits, capacity, capacity - colors));
            }
            else
            {
                lines.Add(Localization.S("colorMenuCreator.bits.default"));
            }

            _bitInfo.text = string.Join("\n", lines);
            _bitInfo.style.display = DisplayStyle.Flex;
        }

        /// <summary>
        /// Texture memory with the checked colors next to the base alone, so the cost of each color shows;
        /// material slots, which colors do not change.
        /// </summary>
        private void RefreshStats()
        {
            if (!HasValidBase)
            {
                _textureMemoryLabel.text = "-";
                _materialSlotsLabel.text = "-";
                _mergeNote.style.display = DisplayStyle.None;
                return;
            }

            var included = _entries.Where(e => e.prefab != null && e.included && !IsBaseEntry(e)).Select(e => e.match);
            var withColors = ColorMenuStats.Compute(_base, included);
            var baseOnly = ColorMenuStats.Compute(_base, null);

            _textureMemoryLabel.text = Localization.S("colorMenuCreator.stats.value",
                ColorMenuStats.FormatBytes(withColors.TextureBytes), ColorMenuStats.FormatBytes(baseOnly.TextureBytes));
            _materialSlotsLabel.text = withColors.ChangedSlots > 0
                ? Localization.S("colorMenuCreator.stats.slotsValue", withColors.MaterialSlots, withColors.ChangedSlots)
                : withColors.MaterialSlots.ToString();

            // The meshes a color menu changes are left out of AAO's automatic merging; point to the
            // merge command that keeps the menu working, as the guide's performance note does
#if AVATAR_OPTIMIZER_INSTALLED
            _mergeNote.text = Localization.S("colorMenuCreator.stats.mergeNote");
#else
            _mergeNote.text = Localization.S("colorMenuCreator.stats.mergeNoteNoAao");
#endif
            _mergeNote.style.display = withColors.ChangedSlots > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private static string FormatBits(int bits) => Localization.S("colorMenuCreator.bits.option", bits);
    }
}
