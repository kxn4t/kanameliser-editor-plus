using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.EditorPlus;
#if MODULAR_AVATAR_INSTALLED
using nadena.dev.modular_avatar.core;
#endif

namespace Kanameliser.Editor.MAMaterialHelper.MaterialSetter
{
    /// <summary>
    /// Handles generation of Material Setter components
    /// </summary>
    public static class MaterialSetterGenerator
    {
        private const string COLOR_PREFIX = "Color";
        public const string MENU_ITEM_PARAMETER = "KEP/MaterialSetter";

        /// <summary>
        /// Creates material setter setup on the target GameObject
        /// </summary>
        /// <param name="skipUnchanged">If true, only creates setters for materials that differ from current materials</param>
        public static GenerationResult CreateMaterialSetter(GameObject targetRoot, CopiedMaterialData copiedData, bool skipUnchanged = true)
        {
            if (!MAMaterialHelperUtils.ValidateGenerationParameters(targetRoot, copiedData, out var validationResult))
                return validationResult;

            try
            {
                // Set up Undo group for this operation
                Undo.SetCurrentGroupName("Create Material Setter");
                int undoGroup = Undo.GetCurrentGroup();

                var (colorMenu, isNewMenu) = MAMaterialHelperUtils.EnsureColorMenu(targetRoot);
                var groups = MAMaterialHelperSession.GetCopiedDataGroups();

                if (groups.Count == 0)
                {
                    return new GenerationResult
                    {
                        success = false,
                        message = Localization.S("maMaterialHelper.noSetupGroups")
                    };
                }

                var createdVariations = new List<GameObject>();
                int totalSuccessfulMatches = 0;
                int startingColorNumber = MAMaterialHelperUtils.DetermineNextColorNumber(colorMenu, COLOR_PREFIX);
                string uniqueParameterName = ModularAvatarIntegration.DetermineParameterNameForColorMenu(colorMenu, targetRoot, MENU_ITEM_PARAMETER);

                // Create color variations for each group
                for (int groupIndex = 0; groupIndex < groups.Count; groupIndex++)
                {
                    var group = groups[groupIndex];
                    int colorNumber = startingColorNumber + groupIndex;
                    string colorName = $"{COLOR_PREFIX}{colorNumber}";

                    var colorVariation = CreateColorVariation(colorMenu, colorName, colorNumber, targetRoot, uniqueParameterName, group, skipUnchanged, out int groupMatches);
                    createdVariations.Add(colorVariation);
                    totalSuccessfulMatches += groupMatches;

                    if (groupMatches == 0)
                    {
                        Debug.LogWarning($"[MA Material Helper] No matching objects found for group {groupIndex + 1}");
                    }
                }

                if (totalSuccessfulMatches == 0)
                {
                    // Clean up all created variations
                    foreach (var variation in createdVariations)
                    {
                        Undo.DestroyObjectImmediate(variation);
                    }

                    if (isNewMenu)
                    {
                        Undo.DestroyObjectImmediate(colorMenu.gameObject);
                    }

                    Undo.CollapseUndoOperations(undoGroup);

                    return new GenerationResult
                    {
                        success = false,
                        message = Localization.S("maMaterialHelper.noMatchingObjects")
                    };
                }

                // Colors appended to a menu whose parameter bit width was reduced may no longer fit
                ModularAvatarIntegration.EnsureParameterBitWidthFits(colorMenu, uniqueParameterName);

                EditorUtility.SetDirty(targetRoot);

                // Collapse all Undo operations into a single operation
                Undo.CollapseUndoOperations(undoGroup);

                string resultMessage = isNewMenu
                    ? $"Created Color Menu with {groups.Count} material setter variations (Color{startingColorNumber}-Color{startingColorNumber + groups.Count - 1})"
                    : $"Added {groups.Count} material setter variations (Color{startingColorNumber}-Color{startingColorNumber + groups.Count - 1})";

                return new GenerationResult
                {
                    success = true,
                    message = resultMessage,
                    createdObject = createdVariations.Count > 0 ? createdVariations[0] : null
                };
            }
            catch (Exception e)
            {
                return new GenerationResult
                {
                    success = false,
                    message = Localization.S("maMaterialHelper.createSetterFailed", e.Message)
                };
            }
        }

        /// <summary>
        /// Creates one color item under <paramref name="colorMenu"/> with the Material Setters that apply
        /// <paramref name="group"/> to <paramref name="targetRoot"/>. Shared by the Create Color Menu
        /// command and Color Menu Creator.
        /// </summary>
        /// <param name="matchCount">Number of material slots set; 0 when nothing in the group matched.</param>
        /// <param name="nameTrimmer">Words to ignore in object names when matching (Color Menu Creator); null for none.</param>
        internal static GameObject CreateColorVariation(Transform colorMenu, string colorName, int colorNumber,
            GameObject targetRoot, string parameterName, List<MaterialSetupData> group, bool skipUnchanged, out int matchCount,
            NameAffixTrimmer nameTrimmer = null)
        {
            var colorVariation = ModularAvatarIntegration.CreateMenuToggleVariation(colorMenu, colorName, colorNumber, targetRoot.name, parameterName);
            matchCount = SetupMaterialSettersForGroup(colorVariation, targetRoot, group, skipUnchanged, nameTrimmer);
            return colorVariation;
        }

        #region Private Methods

        /// <summary>
        /// Sets up material setters for a specific group
        /// </summary>
        private static int SetupMaterialSettersForGroup(GameObject colorVariation, GameObject targetRoot, List<MaterialSetupData> group, bool skipUnchanged,
            NameAffixTrimmer nameTrimmer)
        {
            int totalMatchCount = 0;
            var matchedTargets = new HashSet<Transform>();

            // Process each material setup in the group
            foreach (var sourceSetup in group)
            {
                // Try to find matching object in target
                var matchedTransform = ObjectMatcher.FindMatchingObject(targetRoot.transform, sourceSetup.objectName, sourceSetup.relativePath, sourceSetup.hierarchyDepth, sourceSetup.rootObjectName, matchedTargets, sourceSetup.rendererType, nameTrimmer);
                if (matchedTransform == null)
                {
                    Debug.LogWarning($"[MA Material Helper] Could not find match for '{sourceSetup.objectName}'");
                    continue;
                }

                // Get renderer from matched object
                var renderer = matchedTransform.GetComponent<Renderer>();
                if (renderer == null || renderer.sharedMaterials == null)
                {
                    continue;
                }

                // Create material setter for this object
                var materials = new List<(Material material, int slotIndex)>();
                var currentMaterials = renderer.sharedMaterials;
                // Slot remapping (if present) maps each host slot back to its reference-order source slot.
                var slotMap = MaterialSlotRemapUtil.ResolveSlotMap(matchedTransform);

                for (int hostSlot = 0; hostSlot < currentMaterials.Length; hostSlot++)
                {
                    int sourceSlot = slotMap != null ? slotMap[hostSlot] : hostSlot;
                    if (sourceSlot < 0 || sourceSlot >= sourceSetup.materials.Length)
                    {
                        continue;
                    }

                    // Add the material from the source setup (skip null materials)
                    var sourceMaterial = sourceSetup.materials[sourceSlot];
                    if (sourceMaterial == null)
                    {
                        continue;
                    }

                    // Skip if skipUnchanged is enabled and the material is the same as current
                    if (skipUnchanged && sourceMaterial == currentMaterials[hostSlot])
                    {
                        continue;
                    }

                    materials.Add((sourceMaterial, hostSlot));
                }

                // Only create component if there are valid materials
                if (materials.Count > 0)
                {
                    AddMaterialSetterComponent(colorVariation, matchedTransform.gameObject, materials);
                    totalMatchCount += materials.Count;
                }
            }

            return totalMatchCount;
        }

        /// <summary>
        /// Adds a Material Setter component to the color variation
        /// </summary>
        private static void AddMaterialSetterComponent(GameObject colorVariation, GameObject targetObject, List<(Material material, int slotIndex)> materials)
        {
#if MODULAR_AVATAR_INSTALLED
            var materialSetter = Undo.AddComponent<ModularAvatarMaterialSetter>(colorVariation);

            // Create AvatarObjectReference for target object using Set() method
            var objectRef = new AvatarObjectReference();
            objectRef.Set(targetObject);

            // Add material switch objects
            materialSetter.Objects.Clear();
            for (int i = 0; i < materials.Count; i++)
            {
                var switchObject = new MaterialSwitchObject
                {
                    Object = objectRef.Clone(),
                    Material = materials[i].material,
                    MaterialIndex = materials[i].slotIndex
                };
                materialSetter.Objects.Add(switchObject);
            }
#endif
        }

        #endregion
    }
}
