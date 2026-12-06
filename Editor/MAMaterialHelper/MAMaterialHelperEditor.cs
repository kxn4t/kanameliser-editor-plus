using UnityEditor;
using UnityEngine;
using Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.Editor.MAMaterialHelper.MaterialSwap;
using Kanameliser.Editor.MAMaterialHelper.MaterialSetter;
using Kanameliser.EditorPlus;
using Kanameliser.EditorPlus.Runtime;

namespace Kanameliser.Editor.MAMaterialHelper
{
    /// <summary>
    /// Unity Editor menu commands for MA Material Helper functionality
    /// </summary>
    public static class MAMaterialHelperEditor
    {
        private const string MENU_PATH_HOW_TO = "GameObject/Kanameliser Editor Plus/[How to Create Color Menu]";
        private const string MENU_PATH_OPEN_CREATOR = "GameObject/Kanameliser Editor Plus/Open Color Menu Creator...";
        private const string MENU_PATH_TOOLS_CREATOR = "Tools/Kanameliser Editor Plus/Color Menu Creator";
        private const string MENU_PATH_COPY = "GameObject/Kanameliser Editor Plus/Copy Color Variants";
        private const string MENU_PATH_CREATE_SETTER = "GameObject/Kanameliser Editor Plus/Create Color Menu";
        private const string MENU_PATH_CREATE_SETTER_ALL_SLOTS = "GameObject/Kanameliser Editor Plus/Advanced/Create Material Setter (All Slots)";
        private const string MENU_PATH_CREATE_SWAP = "GameObject/Kanameliser Editor Plus/Advanced/Create Material Swap";
        private const string MENU_PATH_CREATE_SWAP_PER_OBJECT = "GameObject/Kanameliser Editor Plus/Advanced/Create Material Swap (Per Object)";
        private const string MENU_PATH_ADD_REMAPPING = "GameObject/Kanameliser Editor Plus/Add Material Slot Remapping";
        private const int MENU_PRIORITY = 100;

#if MODULAR_AVATAR_INSTALLED
        // +20 leaves a gap (>= 11) after the Create items so Unity draws a separator above this item.
        // GameObject/ menu handlers run once per selected object; MenuCommand.context
        // identifies the object of the current invocation.
        [MenuItem(MENU_PATH_ADD_REMAPPING, false, MENU_PRIORITY + 20)]
        public static void AddMaterialSlotRemapping(MenuCommand command)
        {
            var selected = command.context as GameObject;
            if (selected == null) selected = Selection.activeGameObject;
            if (selected == null) return;

            if (selected.GetComponent<MaterialSlotRemapping>() != null)
            {
                // A modal dialog per already-configured object would stack up on multi-selection
                if (Selection.gameObjects.Length > 1)
                    Debug.Log($"'{selected.name}' already has Material Slot Remapping; skipped");
                else
                    MAMaterialHelperUtils.ShowInfoDialog(Localization.S("maMaterialHelper.alreadyHasRemapping"));
                return;
            }

            Undo.AddComponent<MaterialSlotRemapping>(selected);
            MAMaterialHelperUtils.LogSuccess($"Added Material Slot Remapping to '{selected.name}'");
        }

        [MenuItem(MENU_PATH_ADD_REMAPPING, true)]
        public static bool ValidateAddMaterialSlotRemapping()
        {
            return Selection.activeGameObject != null;
        }

        // -1 places the main entry point above Copy Color Variants, at the top of the color menu group
        [MenuItem(MENU_PATH_OPEN_CREATOR, false, MENU_PRIORITY - 1)]
        public static void OpenColorMenuCreator(MenuCommand command)
        {
            // GameObject/ menu handlers run once per selected object; open the window only once
            var selected = command.context as GameObject;
            if (selected != null && Selection.gameObjects.Length > 1 && selected != Selection.activeGameObject) return;
            ColorMenuCreatorWindow.Open(selected != null ? selected : Selection.activeGameObject);
        }

        [MenuItem(MENU_PATH_OPEN_CREATOR, true)]
        public static bool ValidateOpenColorMenuCreator()
        {
            return Selection.activeGameObject != null;
        }

        [MenuItem(MENU_PATH_TOOLS_CREATOR)]
        public static void ShowColorMenuCreator()
        {
            ColorMenuCreatorWindow.ShowWindow();
        }

        // +5 places this below the Advanced/ submenu, at the end of the color menu group
        [MenuItem(MENU_PATH_HOW_TO, false, MENU_PRIORITY + 5)]
        public static void OpenColorMenuGuide()
        {
            ColorMenuGuideWindow.ShowWindow();
        }

        [MenuItem(MENU_PATH_COPY, false, MENU_PRIORITY)]
        public static void CopyMaterialSetup()
        {
            var selectedObjects = Selection.gameObjects;
            if (selectedObjects == null || selectedObjects.Length == 0) return;

            MAMaterialHelperUtils.TryExecute(() =>
            {
                CopiedMaterialData copiedData;

                if (selectedObjects.Length == 1)
                {
                    // Single object - use existing method
                    copiedData = MaterialSetupCopier.CopyMaterialSetup(selectedObjects[0]);
                }
                else
                {
                    // Multiple objects - use new method
                    copiedData = MaterialSetupCopier.CopyMaterialSetupFromMultiple(selectedObjects);
                }

                MAMaterialHelperSession.StoreCopiedData(copiedData);

                string objectNames = selectedObjects.Length == 1
                    ? selectedObjects[0].name
                    : $"{selectedObjects.Length} objects";
                MAMaterialHelperUtils.LogSuccess($"Copied color variants from {objectNames} ({copiedData.materialSetups.Count} material setups)");
            }, "copy color variants");
        }

        /// <summary>
        /// Returns true when copied data exists; otherwise shows a dialog guiding the user to copy first
        /// </summary>
        private static bool EnsureCopiedDataOrGuide()
        {
            if (MAMaterialHelperSession.HasCopiedData) return true;

            MAMaterialHelperUtils.ShowInfoDialog(Localization.S("maMaterialHelper.noCopiedSetup"));
            return false;
        }

        [MenuItem(MENU_PATH_CREATE_SETTER, false, MENU_PRIORITY + 1)]
        public static void CreateMaterialSetter()
        {
            var selected = Selection.activeGameObject;
            if (selected == null) return;
            if (!EnsureCopiedDataOrGuide()) return;

            MAMaterialHelperUtils.TryExecute(() =>
            {
                var result = MaterialSetterGenerator.CreateMaterialSetter(selected, MAMaterialHelperSession.CopiedData, skipUnchanged: true);

                if (result.success)
                {
                    MAMaterialHelperUtils.LogSuccess(result.message);
                }
                else
                {
                    MAMaterialHelperUtils.ShowWarningDialog(result.message);
                }
            }, "create material setter");
        }

        [MenuItem(MENU_PATH_CREATE_SETTER_ALL_SLOTS, false, MENU_PRIORITY + 2)]
        public static void CreateMaterialSetterAllSlots()
        {
            var selected = Selection.activeGameObject;
            if (selected == null) return;
            if (!EnsureCopiedDataOrGuide()) return;

            MAMaterialHelperUtils.TryExecute(() =>
            {
                var result = MaterialSetterGenerator.CreateMaterialSetter(selected, MAMaterialHelperSession.CopiedData, skipUnchanged: false);

                if (result.success)
                {
                    MAMaterialHelperUtils.LogSuccess(result.message);
                }
                else
                {
                    MAMaterialHelperUtils.ShowWarningDialog(result.message);
                }
            }, "create material setter (all slots)");
        }

        [MenuItem(MENU_PATH_CREATE_SWAP, false, MENU_PRIORITY + 3)]
        public static void CreateMaterialSwap()
        {
            var selected = Selection.activeGameObject;
            if (selected == null) return;
            if (!EnsureCopiedDataOrGuide()) return;

            MAMaterialHelperUtils.TryExecute(() =>
            {
                var result = MaterialSwapGenerator.CreateMaterialSwap(selected, MAMaterialHelperSession.CopiedData);

                if (result.success)
                {
                    MAMaterialHelperUtils.LogSuccess(result.message);
                }
                else
                {
                    if (!MAMaterialHelperUtils.ShowWarningDialog(result.message))
                    {
                        // User clicked Cancel - undo the creation
                        Undo.PerformUndo();
                    }
                }
            }, "create material swap");
        }

        [MenuItem(MENU_PATH_CREATE_SWAP_PER_OBJECT, false, MENU_PRIORITY + 4)]
        public static void CreateMaterialSwapPerObject()
        {
            var selected = Selection.activeGameObject;
            if (selected == null) return;
            if (!EnsureCopiedDataOrGuide()) return;

            MAMaterialHelperUtils.TryExecute(() =>
            {
                var result = MaterialSwapGenerator.CreateMaterialSwapPerObject(selected, MAMaterialHelperSession.CopiedData);

                if (result.success)
                {
                    MAMaterialHelperUtils.LogSuccess(result.message);
                }
                else
                {
                    if (!MAMaterialHelperUtils.ShowWarningDialog(result.message))
                    {
                        // User clicked Cancel - undo the creation
                        Undo.PerformUndo();
                    }
                }
            }, "create material swap per object");
        }

        // Validation methods
        [MenuItem(MENU_PATH_COPY, true)]
        public static bool ValidateCopyMaterialSetup()
        {
            return Selection.gameObjects != null && Selection.gameObjects.Length > 0;
        }

        [MenuItem(MENU_PATH_CREATE_SETTER, true)]
        public static bool ValidateCreateMaterialSetter()
        {
            return Selection.activeGameObject != null && MAMaterialHelperSession.HasCopiedData;
        }

        [MenuItem(MENU_PATH_CREATE_SETTER_ALL_SLOTS, true)]
        public static bool ValidateCreateMaterialSetterAllSlots()
        {
            return Selection.activeGameObject != null && MAMaterialHelperSession.HasCopiedData;
        }

        [MenuItem(MENU_PATH_CREATE_SWAP, true)]
        public static bool ValidateCreateMaterialSwap()
        {
            return Selection.activeGameObject != null && MAMaterialHelperSession.HasCopiedData;
        }

        [MenuItem(MENU_PATH_CREATE_SWAP_PER_OBJECT, true)]
        public static bool ValidateCreateMaterialSwapPerObject()
        {
            return Selection.activeGameObject != null && MAMaterialHelperSession.HasCopiedData;
        }
#else
        // When Modular Avatar is not available, we don't show the menu items at all
        // This prevents any compilation errors and keeps the menus clean
#endif
    }
}
