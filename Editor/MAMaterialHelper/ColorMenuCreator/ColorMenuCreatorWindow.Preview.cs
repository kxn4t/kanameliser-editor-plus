using System.Collections.Generic;
using System.Linq;
using Kanameliser.EditorPlus;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    internal partial class ColorMenuCreatorWindow
    {
        // ────────────────────────────────────────────────
        // Preview row (below the color list, always visible)
        //
        //   Preview  [Red (2/3) ▼] [◀] [▶]
        //
        // Choices are the rows in list order, the base row included (it shows the scene as is). The
        // previewed row is highlighted; clicking a row also selects it.
        // ────────────────────────────────────────────────

        /// <summary>Row chosen for the preview; see <see cref="GetPreviewSelection"/>.</summary>
        private ColorEntry _previewEntry;

        private VisualElement _previewDropdownSlot;
        private Button _previewPrevButton;
        private Button _previewNextButton;
        private Label _previewHint;

        private void CreatePreviewRow(VisualElement container)
        {
            var row = new VisualElement();
            row.AddToClassList("preview-row");

            var label = new Label(Localization.S("colorMenuCreator.preview"));
            label.AddToClassList("preview-label");
            row.Add(label);

            _previewDropdownSlot = new VisualElement();
            _previewDropdownSlot.AddToClassList("preview-dropdown-slot");
            row.Add(_previewDropdownSlot);

            // Both arrows sit right of the dropdown, so stepping back and forth needs no pointer travel
            _previewPrevButton = new Button(() => StepPreview(-1)) { tooltip = Localization.S("colorMenuCreator.preview.prev.tooltip") };
            _previewPrevButton.AddToClassList("preview-step-button");
            _previewPrevButton.AddToClassList("preview-step-button--prev");
            row.Add(_previewPrevButton);

            _previewNextButton = new Button(() => StepPreview(1)) { tooltip = Localization.S("colorMenuCreator.preview.next.tooltip") };
            _previewNextButton.AddToClassList("preview-step-button");
            _previewNextButton.AddToClassList("preview-step-button--next");
            row.Add(_previewNextButton);

            container.Add(row);

            _previewHint = new Label();
            _previewHint.AddToClassList("hint-label");
            _previewHint.AddToClassList("preview-hint");
            container.Add(_previewHint);
        }

        private List<ColorEntry> GetPreviewChoices() => _entries.Where(e => e.prefab != null).ToList();

        /// <summary>
        /// The row to preview. Until the user picks one, the first color is shown so adding colors shows
        /// a change right away; a removed row also falls back to it.
        /// </summary>
        private ColorEntry GetPreviewSelection(List<ColorEntry> choices)
        {
            if (_previewEntry != null && choices.Contains(_previewEntry)) return _previewEntry;
            return choices.FirstOrDefault(e => !IsBaseEntry(e)) ?? choices.FirstOrDefault();
        }

        private void SelectPreview(ColorEntry entry)
        {
            _previewEntry = entry;
            RefreshPreview();
        }

        private void StepPreview(int delta)
        {
            var choices = GetPreviewChoices();
            if (choices.Count == 0) return;
            int current = choices.IndexOf(GetPreviewSelection(choices));
            int next = ((current + delta) % choices.Count + choices.Count) % choices.Count;
            SelectPreview(choices[next]);
        }

        /// <summary>Publishes the previewed color, rebuilds the dropdown and highlights the row.</summary>
        private void RefreshPreview()
        {
            var choices = GetPreviewChoices();
            var selection = GetPreviewSelection(choices);

            bool active = ColorMenuPreview.IsAvailable && HasValidBase && selection != null && !IsBaseEntry(selection) && selection.match != null;
            if (active) ColorMenuPreview.Show(selection.match.PreviewMaterials);
            else ColorMenuPreview.Clear();

            if (_previewDropdownSlot == null) return;

            bool usable = ColorMenuPreview.IsAvailable && HasValidBase && choices.Count > 0;
            string hint = !ColorMenuPreview.IsAvailable ? Localization.S("colorMenuCreator.preview.unavailable")
                : !HasValidBase ? Localization.S("colorMenuCreator.preview.needBase")
                : choices.Count(e => !IsBaseEntry(e)) == 0 ? Localization.S("colorMenuCreator.preview.needColor")
                : "";
            _previewHint.text = hint;
            _previewHint.style.display = string.IsNullOrEmpty(hint) ? DisplayStyle.None : DisplayStyle.Flex;

            // Rebuilt every time: the choices follow the list
            _previewDropdownSlot.Clear();
            if (choices.Count == 0)
            {
                // An empty, disabled dropdown keeps the row and the hint below it in place
                var placeholder = new PopupField<int>(new List<int> { 0 }, 0, _ => "", _ => "");
                placeholder.AddToClassList("preview-dropdown");
                placeholder.SetEnabled(false);
                _previewDropdownSlot.Add(placeholder);
            }
            else
            {
                var indices = Enumerable.Range(0, choices.Count).ToList();
                int current = selection != null ? choices.IndexOf(selection) : 0;
                // With T = int the choice-index overload is picked; values equal indices here, so it agrees
                var dropdown = new PopupField<int>(indices, current,
                    i => FormatPreviewChoice(choices, i, withPosition: true),
                    i => FormatPreviewChoice(choices, i, withPosition: false));
                dropdown.AddToClassList("preview-dropdown");
                dropdown.RegisterValueChangedCallback(evt => SelectPreview(choices[evt.newValue]));
                dropdown.SetEnabled(usable);
                _previewDropdownSlot.Add(dropdown);
            }

            _previewPrevButton.SetEnabled(usable && choices.Count > 1);
            _previewNextButton.SetEnabled(usable && choices.Count > 1);

            if (_listContainer == null) return;
            foreach (var row in _listContainer.Children())
            {
                row.EnableInClassList("color-row--previewing", usable && row.userData == selection);
            }
        }

        private string FormatPreviewChoice(List<ColorEntry> choices, int index, bool withPosition)
        {
            if (index < 0 || index >= choices.Count) return "";
            var entry = choices[index];
            // '/' would turn into a submenu in the dropdown's menu
            string name = (string.IsNullOrEmpty(entry.EffectiveName) ? entry.prefab.name : entry.EffectiveName).Replace('/', '∕');
            if (IsBaseEntry(entry)) name = Localization.S("colorMenuCreator.preview.baseChoice", name);
            return withPosition ? Localization.S("colorMenuCreator.preview.position", name, index + 1, choices.Count) : name;
        }
    }
}
