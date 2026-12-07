using System.Collections.Generic;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.Editor.MAMaterialHelper.MaterialSetter;
using Kanameliser.Editor.MAMaterialHelper.MaterialSwap;
using UnityEditor;
using UnityEngine;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>How the color items change materials; mirrors the right-click Create commands.</summary>
    internal enum ColorMenuMethod
    {
        /// <summary>Material Setter for the slots that differ from the base (Create Color Menu).</summary>
        MaterialSetter,

        /// <summary>Material Setter for every slot (Advanced/Create Material Setter (All Slots)).</summary>
        MaterialSetterAllSlots,

        /// <summary>Material Swap (Advanced/Create Material Swap).</summary>
        MaterialSwap,

        /// <summary>One Material Swap per object (Advanced/Create Material Swap (Per Object)).</summary>
        MaterialSwapPerObject,
    }

    /// <summary>One item of the menu to build, in menu order.</summary>
    internal sealed class ColorMenuItemSpec
    {
        /// <summary>GameObject name of the item, which Modular Avatar shows as its label.</summary>
        public string Name;

        /// <summary>Scanned materials of the color Prefab; null for the base item, which changes nothing.</summary>
        public List<MaterialSetupData> Colors;
    }

    /// <summary>Result of <see cref="ColorMenuBuilder.Build"/>.</summary>
    internal sealed class ColorMenuBuildResult
    {
        public bool Success;
        public GameObject ColorMenu;
        public string ParameterName;

        /// <summary>Material Swap limitations to show the user (the menu is still created).</summary>
        public List<string> Warnings = new List<string>();
    }

    /// <summary>
    /// Builds the "Color Menu" of Color Menu Creator under the base instance: one item per color in the
    /// given order, optionally a default item for the base color, and optionally a reduced parameter bit
    /// width. An existing "Color Menu" is replaced. The whole build is one Undo step.
    /// </summary>
    internal static class ColorMenuBuilder
    {
        /// <summary>The menu the right-click commands also add to, if the base has one.</summary>
        public static Transform FindExistingMenu(GameObject baseRoot)
        {
            return baseRoot != null ? baseRoot.transform.Find(MAMaterialHelperUtils.ColorMenuName) : null;
        }

        /// <param name="bitWidth">Int bit width to declare, or null to leave the type to Modular Avatar.</param>
        /// <param name="nameTrimmer">Words to ignore in object names when matching; null for none.</param>
        public static ColorMenuBuildResult Build(GameObject baseRoot, IReadOnlyList<ColorMenuItemSpec> items,
            ColorMenuMethod method, int? bitWidth, NameAffixTrimmer nameTrimmer = null)
        {
            var result = new ColorMenuBuildResult();

            // A group of its own, so reverting a failed build never reaches earlier operations
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Create Color Menu");
            int undoGroup = Undo.GetCurrentGroup();

            // Removed first, so its parameter name is free again and the new menu keeps it
            var existing = FindExistingMenu(baseRoot);
            if (existing != null) Undo.DestroyObjectImmediate(existing.gameObject);

            var colorMenu = ModularAvatarIntegration.CreateColorMenu(baseRoot, MAMaterialHelperUtils.ColorMenuName).transform;
            bool isSwap = method == ColorMenuMethod.MaterialSwap || method == ColorMenuMethod.MaterialSwapPerObject;
            string parameterName = ModularAvatarIntegration.DetermineParameterNameForColorMenu(colorMenu, baseRoot,
                isSwap ? MaterialSwapGenerator.MENU_ITEM_PARAMETER : MaterialSetterGenerator.MENU_ITEM_PARAMETER);

            int colorNumber = 0;
            int totalMatches = 0;
            foreach (var item in items)
            {
                if (item.Colors == null)
                {
                    var baseItem = ModularAvatarIntegration.CreateMenuToggleVariation(colorMenu, item.Name, 0, baseRoot.name, parameterName);
                    ModularAvatarIntegration.MarkAsDefaultItem(baseItem);
                    continue;
                }

                colorNumber++;
                int matches;
                switch (method)
                {
                    case ColorMenuMethod.MaterialSwap:
                    case ColorMenuMethod.MaterialSwapPerObject:
                        MaterialSwapGenerator.CreateColorVariation(colorMenu, item.Name, colorNumber, baseRoot, parameterName,
                            item.Colors, method == ColorMenuMethod.MaterialSwapPerObject, out matches, out string limitation, nameTrimmer);
                        if (!string.IsNullOrEmpty(limitation)) result.Warnings.Add(limitation);
                        break;
                    default:
                        MaterialSetterGenerator.CreateColorVariation(colorMenu, item.Name, colorNumber, baseRoot, parameterName,
                            item.Colors, skipUnchanged: method == ColorMenuMethod.MaterialSetter, out matches, nameTrimmer);
                        break;
                }

                if (matches == 0) Debug.LogWarning($"[MA Material Helper] '{item.Name}' changes no material of '{baseRoot.name}'");
                totalMatches += matches;
            }

            if (totalMatches == 0)
            {
                // Nothing would change color; restore the previous menu as well
                Undo.CollapseUndoOperations(undoGroup);
                Undo.RevertAllDownToGroup(undoGroup);
                return result;
            }

            if (bitWidth.HasValue)
            {
                ModularAvatarIntegration.DeclareParameterBitWidth(colorMenu.gameObject, parameterName, bitWidth.Value);
            }

            EditorUtility.SetDirty(baseRoot);
            Undo.CollapseUndoOperations(undoGroup);

            result.Success = true;
            result.ColorMenu = colorMenu.gameObject;
            result.ParameterName = parameterName;
            MAMaterialHelperUtils.LogSuccess($"Created Color Menu on '{baseRoot.name}' with {items.Count} items ({method}, parameter '{parameterName}'{(bitWidth.HasValue ? $", {bitWidth.Value} bits" : "")})");
            return result;
        }
    }
}
