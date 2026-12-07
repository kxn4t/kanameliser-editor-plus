using System;
using System.Collections.Generic;
using System.Linq;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.EditorPlus;
using nadena.dev.ndmf.runtime;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    internal partial class ColorMenuCreatorWindow
    {
        // ────────────────────────────────────────────────
        // Section: Colors
        //
        //   Colors                                     [+ Add]
        //   ≡ ☑ ★ Black  ✎ [Outfit_Black  ⊙]  Base
        //   ≡ ☑   Red    ✎ [Outfit_Red    ⊙]  12/12  [Swap] [×]
        //   ≡ ☐   Blue   ✎ [Outfit_Blue   ⊙]  12/12  [Swap] [×]   ← previewed only, not in the menu
        //   Preview  [Red (2/3) ▼] [◀] [▶]
        //            Match exclusions: Outfit                                 ← only with words given
        //            [Object names may carry an extra word... [+ Karin]]      ← only with suggestions
        //
        // Rows are in menu order and rebuilt from _entries on every refresh. Dragging the ≡ handle
        // reorders them; Prefabs (or scene objects) dropped anywhere on the section are added.
        //
        // The words to ignore in object names are rarely needed, so their field sits in the menu
        // section's Advanced foldout; this section only shows the words in effect and the suggestions.
        // ────────────────────────────────────────────────

        private const string HandleGlyph = "≡";
        private const string BaseGlyph = "★";
        private const string PencilGlyph = "✎";
        private const string CrossGlyph = "×";

        /// <summary>
        /// Comma-separated words removed from the start and end of object names before matching (see
        /// <see cref="NameAffixTrimmer"/>). They belong to the outfit, so a new list starts without them.
        /// </summary>
        [SerializeField] private string _ignoredNameWords = "";

        private VisualElement _listSection;
        private VisualElement _listContainer;
        private Label _listPlaceholder;
        private Label _listAlert;
        private Label _sceneSourceNote;
        private TextField _ignoredWordsField;
        private Label _ignoredWordsInEffect;
        private VisualElement _suggestionBox;
        private VisualElement _suggestionButtons;

        /// <summary>Trimmer for <see cref="_ignoredNameWords"/>; null when no word is given.</summary>
        private NameAffixTrimmer NameTrimmer => NameAffixTrimmer.Parse(_ignoredNameWords);

        /// <summary>Row being reordered by its handle, or null.</summary>
        private VisualElement _draggingRow;

        private void CreateColorListSection(VisualElement container)
        {
            _listSection = new VisualElement();
            _listSection.AddToClassList("section-container");
            _listSection.AddToClassList("color-list-section");

            var header = new VisualElement();
            header.AddToClassList("color-list-header");

            var label = new Label(Localization.S("colorMenuCreator.colors"));
            label.AddToClassList("section-label");
            header.Add(label);

            var addButton = new Button(OnAddClicked) { text = Localization.S("colorMenuCreator.colors.add") };
            addButton.AddToClassList("add-color-button");
            header.Add(addButton);
            _listSection.Add(header);

            var wrapper = new VisualElement();
            wrapper.AddToClassList("color-list-container");

            _listPlaceholder = new Label(Localization.S("colorMenuCreator.colors.placeholder"));
            _listPlaceholder.AddToClassList("color-list-placeholder");
            wrapper.Add(_listPlaceholder);

            _listContainer = new VisualElement();
            wrapper.Add(_listContainer);
            _listSection.Add(wrapper);

            _listAlert = CreateWarningBox();
            _listSection.Add(_listAlert);

            _sceneSourceNote = CreateWarningBox();
            _sceneSourceNote.AddToClassList("scene-source-note");
            _listSection.Add(_sceneSourceNote);

            CreatePreviewRow(_listSection);
            CreateIgnoredWordsNotes(_listSection);

            RegisterPrefabDrop();
            container.Add(_listSection);
        }

        /// <summary>
        /// Field for the words to ignore in object names, for colors whose objects carry an extra word the
        /// base lacks (e.g. the outfit name added to every name). Placed in the Advanced foldout by
        /// <see cref="CreateMenuSettingsSection"/>. Applied when Enter is pressed or the field is left.
        /// </summary>
        private void CreateIgnoredWordsRow(VisualElement container)
        {
            var row = CreateSettingsRow(Localization.S("colorMenuCreator.colors.ignoredWords"), out var fieldArea);
            row.AddToClassList("ignored-words-row");
            row.tooltip = Localization.S("colorMenuCreator.colors.ignoredWords.tooltip");

            _ignoredWordsField = new TextField { isDelayed = true };
            _ignoredWordsField.AddToClassList("settings-field");
            _ignoredWordsField.SetValueWithoutNotify(_ignoredNameWords);
            _ignoredWordsField.RegisterValueChangedCallback(evt => SetIgnoredNameWords(evt.newValue));
            fieldArea.Add(_ignoredWordsField);

            container.Add(row);
        }

        /// <summary>
        /// Below the preview: the words in effect (their field may be folded away) and the suggested words.
        /// </summary>
        private void CreateIgnoredWordsNotes(VisualElement container)
        {
            _ignoredWordsInEffect = new Label
            {
                tooltip = Localization.S("colorMenuCreator.colors.ignoredWords.inEffect.tooltip"),
            };
            _ignoredWordsInEffect.AddToClassList("hint-label");
            _ignoredWordsInEffect.AddToClassList("settings-sub");
            _ignoredWordsInEffect.AddToClassList("ignored-words-in-effect");
            _ignoredWordsInEffect.style.display = DisplayStyle.None;
            container.Add(_ignoredWordsInEffect);

            // Words that would let more objects match by name, one button each
            _suggestionBox = new VisualElement();
            _suggestionBox.AddToClassList("info-box");
            _suggestionBox.AddToClassList("settings-sub");
            _suggestionBox.AddToClassList("ignored-words-suggestion");
            var suggestionText = new Label(Localization.S("colorMenuCreator.colors.ignoredWords.suggestion"));
            suggestionText.AddToClassList("ignored-words-suggestion-text");
            _suggestionBox.Add(suggestionText);
            _suggestionButtons = new VisualElement();
            _suggestionButtons.AddToClassList("ignored-words-suggestion-buttons");
            _suggestionBox.Add(_suggestionButtons);
            _suggestionBox.style.display = DisplayStyle.None;
            container.Add(_suggestionBox);
        }

        internal void SetIgnoredNameWords(string words)
        {
            _ignoredNameWords = words?.Trim() ?? "";
            _ignoredWordsField?.SetValueWithoutNotify(_ignoredNameWords);
            RefreshAll();
        }

        internal void AddIgnoredWord(string word)
        {
            SetIgnoredNameWords(string.IsNullOrWhiteSpace(_ignoredNameWords) ? word : _ignoredNameWords + ", " + word);
        }

        /// <summary>
        /// Shows the words in effect and offers the words <see cref="NameAffixSuggester"/> finds for the
        /// listed colors.
        /// </summary>
        private void RefreshIgnoredWordSuggestions()
        {
            if (_suggestionBox == null) return;

            var trimmer = NameTrimmer;
            _ignoredWordsInEffect.text = trimmer != null
                ? Localization.S("colorMenuCreator.colors.ignoredWords.inEffect", string.Join(", ", trimmer.Words))
                : "";
            _ignoredWordsInEffect.style.display = trimmer != null ? DisplayStyle.Flex : DisplayStyle.None;

            var colors = _entries
                .Where(e => e.prefab != null && e.scanned != null && !IsBaseEntry(e))
                .Select(e => e.scanned)
                .ToList();
            var suggestions = HasValidBase
                ? NameAffixSuggester.Suggest(_base, colors, _ignoredNameWords)
                : new List<NameAffixSuggestion>();

            _suggestionButtons.Clear();
            foreach (var suggestion in suggestions)
            {
                string word = suggestion.Word;
                var button = new Button(() => AddIgnoredWord(word))
                {
                    text = "+ " + word,
                    tooltip = Localization.S("colorMenuCreator.colors.ignoredWords.suggestion.tooltip", suggestion.GainPerColor),
                };
                button.AddToClassList("ignored-words-suggestion-button");
                _suggestionButtons.Add(button);
            }
            _suggestionBox.style.display = suggestions.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void OnAddClicked()
        {
            _entries.Add(new ColorEntry());
            RefreshAll();
        }

        // ── Dropping Prefabs from the Project window ──

        private void RegisterPrefabDrop()
        {
            // Drags over the row ObjectFields are left to them
            _listSection.RegisterCallback<DragEnterEvent>(evt =>
            {
                if (!IsOverObjectField(evt.target) && GetDraggedSources().Count > 0)
                    _listSection.AddToClassList("color-list-section--drag-hover");
            });
            _listSection.RegisterCallback<DragLeaveEvent>(evt =>
            {
                if (!IsOverObjectField(evt.target))
                    _listSection.RemoveFromClassList("color-list-section--drag-hover");
            });
            _listSection.RegisterCallback<DragExitedEvent>(_ =>
                _listSection.RemoveFromClassList("color-list-section--drag-hover"));
            _listSection.RegisterCallback<DragUpdatedEvent>(evt =>
            {
                if (!IsOverObjectField(evt.target) && GetDraggedSources().Count > 0)
                    DragAndDrop.visualMode = DragAndDropVisualMode.Link;
            });
            _listSection.RegisterCallback<DragPerformEvent>(evt =>
            {
                _listSection.RemoveFromClassList("color-list-section--drag-hover");
                if (IsOverObjectField(evt.target)) return;

                var sources = GetDraggedSources();
                if (sources.Count == 0) return;
                DragAndDrop.AcceptDrag();
                AddSources(sources);
            });
        }

        private bool IsOverObjectField(IEventHandler target)
        {
            var element = target as VisualElement;
            while (element != null && element != _listSection)
            {
                if (element is ObjectField) return true;
                element = element.parent;
            }
            return false;
        }

        private static List<GameObject> GetDraggedSources()
        {
            return DragAndDrop.objectReferences
                .OfType<GameObject>()
                .Select(NormalizeSource)
                .Where(go => go != null)
                .Distinct()
                .ToList();
        }

        /// <summary>
        /// The object a color is read from: the root of a Prefab asset, or for a scene object the Prefab
        /// instance containing it (the object itself when it is not in one). Null for other assets.
        /// </summary>
        private static GameObject NormalizeSource(GameObject go)
        {
            if (go == null) return null;
            if (EditorUtility.IsPersistent(go))
            {
                return PrefabUtility.IsPartOfPrefabAsset(go) ? go.transform.root.gameObject : null;
            }
            return PrefabUtility.GetNearestPrefabInstanceRoot(go) ?? go;
        }

        /// <summary>
        /// A color source needs materials, and a scene object must not be the base, inside it, or
        /// contain it (an avatar, for instance).
        /// </summary>
        private bool IsValidSource(GameObject source)
        {
            if (source == null) return false;
            if (!EditorUtility.IsPersistent(source) && _base != null &&
                (source.transform.IsChildOf(_base.transform) || _base.transform.IsChildOf(source.transform)))
                return false;
            return MaterialSetupCopier.HasMaterials(source);
        }

        /// <summary>Adds Prefab assets or scene objects as colors.</summary>
        internal void AddSources(List<GameObject> sources)
        {
            int duplicates = 0;
            int invalid = 0;
            foreach (var candidate in sources)
            {
                var source = NormalizeSource(candidate);
                if (source != null && _entries.Any(e => e.prefab == source))
                {
                    duplicates++;
                    continue;
                }
                if (!IsValidSource(source))
                {
                    invalid++;
                    continue;
                }
                _entries.Add(new ColorEntry { prefab = source });
            }

            if (invalid > 0) ShowWarningBox(_listAlert, "colorMenuCreator.colors.invalid", invalid);
            else if (duplicates > 0) ShowWarningBox(_listAlert, "colorMenuCreator.colors.duplicate", duplicates);
            else HideWarningBox(_listAlert);

            RecomputeNames();
            RefreshAll();
        }

        // ── Rows ──

        private void RebuildRows()
        {
            _listContainer.Clear();
            foreach (var entry in _entries)
            {
                _listContainer.Add(CreateRow(entry));
            }

            _listPlaceholder.style.display = _entries.Count == 0 ? DisplayStyle.Flex : DisplayStyle.None;
            UpdateRowBorders();
            RefreshSceneSourceNote();
        }

        /// <summary>
        /// Warns about scene sources inside an avatar: they would be built into it along with the menu,
        /// unless they are moved out or deleted once the menu is created.
        /// </summary>
        private void RefreshSceneSourceNote()
        {
            var inAvatar = _entries
                .Where(e => e.IsSceneObject && RuntimeUtil.FindAvatarInParents(e.prefab.transform) != null)
                .Select(e => e.prefab.name)
                .ToList();
            if (inAvatar.Count > 0) ShowWarningBox(_sceneSourceNote, "colorMenuCreator.colors.sceneInAvatar", string.Join(", ", inAvatar));
            else HideWarningBox(_sceneSourceNote);
        }

        private VisualElement CreateRow(ColorEntry entry)
        {
            bool isBase = IsBaseEntry(entry);

            var row = new VisualElement { userData = entry };
            row.AddToClassList("color-row");
            row.EnableInClassList("color-row--base", isBase);

            // Checked rows become menu items; the base row's check adds the item selecting the base color
            var include = new Toggle
            {
                value = entry.included,
                tooltip = Localization.S("colorMenuCreator.row.include.tooltip"),
            };
            include.AddToClassList("color-row-include");
            include.SetEnabled(entry.prefab != null);
            include.RegisterValueChangedCallback(evt => SetIncluded(entry, evt.newValue));
            row.EnableInClassList("color-row--excluded", !entry.included);

            var handle = new Label(HandleGlyph) { tooltip = Localization.S("colorMenuCreator.row.handle.tooltip") };
            handle.AddToClassList("color-row-handle");
            RegisterReorder(handle, row);
            row.Add(handle);
            row.Add(include);

            var marker = new Label(isBase ? BaseGlyph : "");
            marker.AddToClassList("color-row-base-marker");
            if (isBase) marker.tooltip = Localization.S("colorMenuCreator.row.base.tooltip");
            row.Add(marker);

            AddNameElements(row, entry);

            var field = new ObjectField
            {
                objectType = typeof(GameObject),
                allowSceneObjects = true,
                tooltip = Localization.S(isBase ? "colorMenuCreator.row.baseField.tooltip" : "colorMenuCreator.row.field.tooltip"),
            };
            field.AddToClassList("color-row-field");
            field.SetValueWithoutNotify(entry.prefab);
            // The base row follows the scene instance; it changes through the base field or Swap
            field.SetEnabled(!isBase);
            field.RegisterValueChangedCallback(evt =>
                OnRowPrefabChanged(entry, field, evt.newValue as GameObject, evt.previousValue as GameObject));
            row.Add(field);

            var matchLabel = new Label();
            matchLabel.AddToClassList("color-row-match");
            FillMatchLabel(matchLabel, entry, isBase);
            row.Add(matchLabel);

            var swapButton = new Button(() => OnSwapClicked(entry)) { text = Localization.S("colorMenuCreator.row.swap") };
            swapButton.AddToClassList("color-row-swap");
            if (isBase || entry.prefab == null)
            {
                swapButton.style.visibility = Visibility.Hidden;
            }
            else if (entry.IsSceneObject)
            {
                // Swap replaces the Prefab asset; another instance's overrides cannot come along
                swapButton.SetEnabled(false);
                swapButton.tooltip = Localization.S("colorMenuCreator.row.swap.sceneObject");
            }
            else
            {
                bool canSwap = HasValidBase && PrefabSwapper.CanSwap(_base);
                swapButton.SetEnabled(canSwap);
                swapButton.tooltip = Localization.S(canSwap ? "colorMenuCreator.row.swap.tooltip" : "colorMenuCreator.base.nested");
            }
            row.Add(swapButton);

            var removeButton = new Button(() => RemoveEntry(entry))
            {
                text = CrossGlyph,
                tooltip = Localization.S("colorMenuCreator.row.remove.tooltip"),
            };
            removeButton.AddToClassList("color-row-remove");
            if (isBase) removeButton.style.visibility = Visibility.Hidden;
            row.Add(removeButton);

            // Clicking a row (outside its controls) previews it
            row.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0 || IsOverControl(evt.target, row)) return;
                SelectPreview(entry);
            });

            return row;
        }

        /// <summary>Includes the row's color in the menu or leaves it out (it stays previewable).</summary>
        internal void SetIncluded(ColorEntry entry, bool included)
        {
            entry.included = included;
            foreach (var row in _listContainer.Children())
            {
                if (row.userData != entry) continue;
                row.EnableInClassList("color-row--excluded", !included);
                row.Q<Toggle>(className: "color-row-include")?.SetValueWithoutNotify(included);
            }

            RefreshMenuSettings();
            RefreshCreateButton();
        }

        private static bool IsOverControl(IEventHandler target, VisualElement row)
        {
            var element = target as VisualElement;
            while (element != null && element != row)
            {
                if (element is Button || element is ObjectField || element is TextField || element is Toggle ||
                    element.ClassListContains("color-row-handle"))
                    return true;
                element = element.parent;
            }
            return false;
        }

        /// <summary>
        /// Inline-editable name, as in the Batch Generator: a label with an edit button that swaps to a
        /// text field. Leaving the field (or Enter) commits; an empty name falls back to the derived one.
        /// </summary>
        private void AddNameElements(VisualElement row, ColorEntry entry)
        {
            var nameLabel = new Label(entry.prefab != null ? entry.EffectiveName : "")
            {
                tooltip = Localization.S("colorMenuCreator.row.name.tooltip"),
            };
            nameLabel.AddToClassList("color-row-name");

            var nameField = new TextField();
            nameField.AddToClassList("color-row-name-field");
            nameField.style.display = DisplayStyle.None;

            var editButton = new Button
            {
                text = PencilGlyph,
                tooltip = Localization.S("colorMenuCreator.row.edit.tooltip"),
            };
            editButton.AddToClassList("color-row-edit");
            editButton.SetEnabled(entry.prefab != null);

            editButton.clicked += () =>
            {
                nameField.SetValueWithoutNotify(entry.EffectiveName);
                nameLabel.style.display = DisplayStyle.None;
                editButton.style.display = DisplayStyle.None;
                nameField.style.display = DisplayStyle.Flex;
                nameField.Focus();
            };

            nameField.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter) nameField.Blur();
            });

            nameField.RegisterCallback<FocusOutEvent>(_ =>
            {
                string previous = entry.EffectiveName;
                string value = nameField.value?.Trim();
                entry.customName = string.IsNullOrEmpty(value) || value == entry.autoName ? null : value;

                nameLabel.text = entry.EffectiveName;
                nameField.style.display = DisplayStyle.None;
                nameLabel.style.display = DisplayStyle.Flex;
                editButton.style.display = DisplayStyle.Flex;

                // The preview dropdown shows the names; rebuild it only on an actual rename, since focus
                // also leaves on a click elsewhere and rebuilding under that click would swallow it
                if (entry.EffectiveName != previous) RefreshPreview();
            });

            row.Add(nameLabel);
            row.Add(nameField);
            row.Add(editButton);
        }

        private void FillMatchLabel(Label label, ColorEntry entry, bool isBase)
        {
            if (isBase)
            {
                label.text = Localization.S("colorMenuCreator.row.base");
                label.AddToClassList("color-row-match--base");
                return;
            }

            var match = entry.match;
            if (entry.prefab == null || match == null)
            {
                label.text = entry.prefab != null && !HasValidBase ? "-" : "";
                return;
            }

            if (match.MatchedRendererCount == 0 || match.ChangedSlotCount == 0)
            {
                label.text = "⚠ " + Localization.S("colorMenuCreator.row.noChange");
                label.tooltip = Localization.S("colorMenuCreator.row.noChange.tooltip");
                label.AddToClassList("color-row-match--warning");
                return;
            }

            label.text = $"{match.MatchedRendererCount}/{match.SourceRendererCount}";
            if (match.HasUnmatched)
            {
                label.text = "⚠ " + label.text;
                label.tooltip = Localization.S("colorMenuCreator.row.unmatched.tooltip",
                    string.Join("\n", match.UnmatchedRenderers.Take(10)));
                label.AddToClassList("color-row-match--warning");
            }
            else
            {
                label.tooltip = Localization.S("colorMenuCreator.row.match.tooltip",
                    match.MatchedRendererCount, match.SourceRendererCount, match.ChangedSlotCount);
            }
        }

        private void OnRowPrefabChanged(ColorEntry entry, ObjectField field, GameObject prefab, GameObject previous)
        {
            if (prefab != null)
            {
                prefab = NormalizeSource(prefab);
                if (prefab != null && _entries.Any(e => e != entry && e.prefab == prefab))
                {
                    field.SetValueWithoutNotify(previous);
                    ShowWarningBox(_listAlert, "colorMenuCreator.colors.duplicate", 1);
                    return;
                }
                if (!IsValidSource(prefab))
                {
                    field.SetValueWithoutNotify(previous);
                    ShowWarningBox(_listAlert, "colorMenuCreator.colors.invalid", 1);
                    return;
                }
            }

            HideWarningBox(_listAlert);
            entry.prefab = prefab;
            entry.customName = null; // A name typed for the previous Prefab no longer applies
            RecomputeNames();
            RefreshAll();
        }

        private void RemoveEntry(ColorEntry entry)
        {
            _entries.Remove(entry);
            if (_previewEntry == entry) _previewEntry = null;
            HideWarningBox(_listAlert);
            RecomputeNames();
            RefreshAll();
        }

        private void UpdateRowBorders()
        {
            for (int i = 0; i < _listContainer.childCount; i++)
            {
                _listContainer[i].style.borderBottomWidth = i == _listContainer.childCount - 1 ? 0 : 1;
            }
        }

        // ── Reordering by the handle ──

        /// <summary>
        /// Drags the row by its handle with pointer capture. This never starts an editor drag-and-drop,
        /// so it does not interfere with Prefabs dropped from the Project window. Neighbors are moved
        /// around the dragged row instead of moving the row itself, which keeps its pointer capture.
        /// </summary>
        private void RegisterReorder(VisualElement handle, VisualElement row)
        {
            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                _draggingRow = row;
                row.AddToClassList("color-row--dragging");
                handle.CapturePointer(evt.pointerId);
                evt.StopPropagation();
            });

            handle.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (_draggingRow != row || !handle.HasPointerCapture(evt.pointerId)) return;
                MoveDraggedRow(row, _listContainer.WorldToLocal(evt.position).y);
            });

            handle.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (handle.HasPointerCapture(evt.pointerId)) handle.ReleasePointer(evt.pointerId);
            });

            handle.RegisterCallback<PointerCaptureOutEvent>(_ => EndRowDrag(row));
        }

        private void MoveDraggedRow(VisualElement row, float y)
        {
            int index = _listContainer.IndexOf(row);
            if (index < 0) return;

            while (index > 0)
            {
                var previous = _listContainer[index - 1];
                if (y >= previous.layout.center.y) break;
                previous.PlaceInFront(row); // previous now follows the dragged row
                index--;
            }

            while (index < _listContainer.childCount - 1)
            {
                var next = _listContainer[index + 1];
                if (y <= next.layout.center.y) break;
                next.PlaceBehind(row); // next now precedes the dragged row
                index++;
            }
        }

        private void EndRowDrag(VisualElement row)
        {
            if (_draggingRow != row) return;
            _draggingRow = null;
            row.RemoveFromClassList("color-row--dragging");

            var ordered = _listContainer.Children().Select(r => r.userData as ColorEntry).ToList();
            if (ordered.Count == _entries.Count && ordered.All(e => e != null))
            {
                _entries = ordered;
            }

            UpdateRowBorders();
            RefreshPreview();
        }

        // ── Swap ──

        private void OnSwapClicked(ColorEntry entry)
        {
            if (!HasValidBase || entry.prefab == null || IsBaseEntry(entry) || entry.IsSceneObject) return;
            if (!PrefabSwapper.CanSwap(_base))
            {
                ShowWarningBox(_listAlert, "colorMenuCreator.base.nested");
                return;
            }

            // One confirmation for everything the swap affects beyond the Prefab itself
            var notes = new List<string>();
            int overrides = PrefabSwapper.FindMaterialOverrides(_base).Count;
            if (overrides > 0) notes.Add(Localization.S("colorMenuCreator.swap.materialOverrides", overrides));
            if (ColorMenuBuilder.FindExistingMenu(_base) != null) notes.Add(Localization.S("colorMenuCreator.swap.existingMenu"));
            if (notes.Count > 0 && !EditorUtility.DisplayDialog(
                    Localization.S("colorMenuCreator.swap.confirmTitle"),
                    Localization.S("colorMenuCreator.swap.confirmMessage", _base.name, entry.prefab.name) + "\n\n" + string.Join("\n\n", notes),
                    Localization.S("colorMenuCreator.swap.confirmOk"),
                    Localization.S("common.cancel")))
            {
                return;
            }

            string previousName = _base.name;
            try
            {
                PrefabSwapper.Swap(_base, entry.prefab, revertMaterialOverrides: true);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                MAMaterialHelperUtils.ShowErrorDialog(Localization.S("colorMenuCreator.swap.failed", e.Message));
                RefreshAll();
                return;
            }

            MAMaterialHelperUtils.LogSuccess($"Swapped '{previousName}' to '{entry.prefab.name}'");
            HideWarningBox(_listAlert);
            RefreshAll();
        }

        // ── Derived data ──

        /// <summary>Recomputes the derived name of every row from all the Prefab names.</summary>
        private void RecomputeNames()
        {
            var named = _entries.Where(e => e.prefab != null).ToList();
            var names = ColorNameDeriver.DeriveNames(named.Select(e => e.prefab).ToList());
            for (int i = 0; i < named.Count; i++)
            {
                named[i].autoName = names[i];
            }
            foreach (var entry in _entries.Where(e => e.prefab == null))
            {
                entry.autoName = null;
            }
        }

        /// <summary>
        /// Scans changed Prefabs and matches every color against the base. Scans are cached per Prefab;
        /// matching is cheap and depends on the scene, so it is redone on every refresh.
        /// </summary>
        private void RecomputeMatches()
        {
            bool namesStale = false;
            var nameTrimmer = NameTrimmer;
            foreach (var entry in _entries)
            {
                if (entry.prefab == null)
                {
                    entry.scannedPrefab = null;
                    entry.scanned = null;
                    entry.match = null;
                    continue;
                }

                // Scene objects are read every time: their materials may have been edited in the meantime
                if (entry.scannedPrefab != entry.prefab || entry.scanned == null || entry.IsSceneObject)
                {
                    entry.scanned = ColorVariantMatch.Scan(entry.prefab);
                    entry.scannedPrefab = entry.prefab;
                    namesStale |= entry.autoName == null;
                }

                entry.match = HasValidBase && !IsBaseEntry(entry)
                    ? ColorVariantMatch.Compute(_base, entry.scanned, nameTrimmer)
                    : null;
            }

            // Names are serialized with the window; recompute only when one is missing (e.g. old state)
            if (namesStale) RecomputeNames();
        }
    }
}
