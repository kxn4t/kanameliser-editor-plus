using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Kanameliser.Editor.MAMaterialHelper.Common;
using Kanameliser.EditorPlus;
#if MODULAR_AVATAR_INSTALLED
using nadena.dev.modular_avatar.core;
#endif

namespace Kanameliser.Editor.MAMaterialHelper.MaterialSwap
{
    /// <summary>
    /// Handles generation of Material Swap components
    /// </summary>
    public static class MaterialSwapGenerator
    {
        private const string COLOR_PREFIX = "Color";
        public const string MENU_ITEM_PARAMETER = "KEP/MaterialSwap";

        private delegate string SuccessMessageFactory(bool isNewMenu, int groupCount, int startingColorNumber);

        /// <summary>
        /// Creates material swap setup on the target GameObject
        /// </summary>
        public static GenerationResult CreateMaterialSwap(GameObject targetRoot, CopiedMaterialData copiedData)
        {
            if (!MAMaterialHelperUtils.ValidateGenerationParameters(targetRoot, copiedData, out var validationResult))
                return validationResult;

            try
            {
                return CreateMaterialSwapCore(
                    targetRoot,
                    "Create Material Swap",
                    perObject: false,
                    (isNewMenu, groupCount, startingColorNumber) => isNewMenu
                        ? $"Created Color Menu with {groupCount} color variations (Color{startingColorNumber}-Color{startingColorNumber + groupCount - 1})"
                        : $"Added {groupCount} color variations (Color{startingColorNumber}-Color{startingColorNumber + groupCount - 1})");
            }
            catch (Exception e)
            {
                return new GenerationResult
                {
                    success = false,
                    message = Localization.S("maMaterialHelper.createSwapFailed", e.Message)
                };
            }
        }

        /// <summary>
        /// Creates material swap setup with individual components per object
        /// </summary>
        public static GenerationResult CreateMaterialSwapPerObject(GameObject targetRoot, CopiedMaterialData copiedData)
        {
            if (!MAMaterialHelperUtils.ValidateGenerationParameters(targetRoot, copiedData, out var validationResult))
                return validationResult;

            try
            {
                return CreateMaterialSwapCore(
                    targetRoot,
                    "Create Material Swap Per Object",
                    perObject: true,
                    (isNewMenu, groupCount, _) => isNewMenu
                        ? $"Created Color Menu with {groupCount} color variations (per-object components)"
                        : $"Added {groupCount} color variations with per-object components");
            }
            catch (Exception e)
            {
                return new GenerationResult
                {
                    success = false,
                    message = Localization.S("maMaterialHelper.createSwapPerObjectFailed", e.Message)
                };
            }
        }

        /// <summary>
        /// Creates one color item under <paramref name="colorMenu"/> with the Material Swaps that apply
        /// <paramref name="group"/> to <paramref name="targetRoot"/>. Shared by the Create Material Swap
        /// commands and Color Menu Creator.
        /// </summary>
        /// <param name="perObject">True for one Material Swap per object (Create Material Swap (Per Object)).</param>
        /// <param name="matchCount">Number of materials swapped; 0 when nothing in the group matched.</param>
        /// <param name="limitationError">
        /// Set when the group needs a swap Material Swap cannot express (one source material swapped to
        /// different materials within an object); null otherwise.
        /// </param>
        /// <param name="nameTrimmer">Words to ignore in object names when matching (Color Menu Creator); null for none.</param>
        internal static GameObject CreateColorVariation(Transform colorMenu, string colorName, int colorNumber,
            GameObject targetRoot, string parameterName, List<MaterialSetupData> group, bool perObject,
            out int matchCount, out string limitationError, NameAffixTrimmer nameTrimmer = null)
        {
            var colorVariation = perObject
                ? CreateMenuToggleVariation(colorMenu, colorName, colorNumber, targetRoot.name, parameterName)
                : CreateMaterialSwapVariation(colorMenu, colorName, colorNumber, targetRoot.name, parameterName);
            matchCount = perObject
                ? SetupMaterialSwapsPerObjectForGroup(colorVariation, targetRoot, group, nameTrimmer, out limitationError)
                : SetupMaterialSwapsForGroup(colorVariation, targetRoot, group, nameTrimmer, out limitationError);
            return colorVariation;
        }

        #region Private Classes

        /// <summary>
        /// Manages material swap information for conflict detection and resolution
        /// </summary>
        private class MaterialSwapInfo
        {
            private class SlotMapping
            {
                public GameObject Object { get; set; }
                public int SlotIndex { get; set; }
            }

            private readonly Dictionary<Material, List<SlotMapping>> _targetMappings = new();

            public void AddMapping(Material targetMaterial, GameObject sourceObject, int slotIndex)
            {
                if (!_targetMappings.ContainsKey(targetMaterial))
                {
                    _targetMappings[targetMaterial] = new List<SlotMapping>();
                }
                _targetMappings[targetMaterial].Add(new SlotMapping
                {
                    Object = sourceObject,
                    SlotIndex = slotIndex
                });
            }

            public bool HasConflicts => _targetMappings.Count > 1;

            public IEnumerable<Material> TargetMaterials => _targetMappings.Keys;

            public HashSet<GameObject> GetObjectsForTarget(Material targetMaterial)
            {
                if (_targetMappings.TryGetValue(targetMaterial, out var mappings))
                {
                    return new HashSet<GameObject>(mappings.Select(m => m.Object));
                }
                return new HashSet<GameObject>();
            }

            public Material GetMostCommonTarget()
            {
                return _targetMappings.OrderByDescending(kvp => kvp.Value.Count).First().Key;
            }

            /// <summary>
            /// Checks if the same object has multiple slots with different target materials
            /// This indicates a Material Swap limitation where the same source material
            /// needs to be swapped to different materials in different slots
            /// </summary>
            public bool HasSameObjectMultipleTargets(out List<string> conflictDetails)
            {
                conflictDetails = new List<string>();

                // Group mappings by object
                var objectMappings = new Dictionary<GameObject, List<(Material targetMaterial, int slotIndex)>>();

                foreach (var kvp in _targetMappings)
                {
                    var targetMaterial = kvp.Key;
                    foreach (var mapping in kvp.Value)
                    {
                        if (!objectMappings.ContainsKey(mapping.Object))
                        {
                            objectMappings[mapping.Object] = new List<(Material, int)>();
                        }
                        objectMappings[mapping.Object].Add((targetMaterial, mapping.SlotIndex));
                    }
                }

                bool hasConflict = false;
                foreach (var kvp in objectMappings)
                {
                    var obj = kvp.Key;
                    var targets = kvp.Value;

                    // Check if this object has multiple different target materials
                    var uniqueTargets = targets.Select(t => t.targetMaterial).Distinct().ToList();
                    if (uniqueTargets.Count > 1)
                    {
                        hasConflict = true;
                        var slotInfo = string.Join(", ", targets
                            .OrderBy(t => t.slotIndex)
                            .Select(t => $"Slot{t.slotIndex}→{t.targetMaterial.name}"));
                        conflictDetails.Add($"  - '{obj.name}': {slotInfo}");
                    }
                }

                return hasConflict;
            }
        }

        #endregion

        #region Private Methods

        private static GenerationResult CreateMaterialSwapCore(
            GameObject targetRoot,
            string undoGroupName,
            bool perObject,
            SuccessMessageFactory createSuccessMessage)
        {
            // Set up Undo group for this operation
            Undo.SetCurrentGroupName(undoGroupName);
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
            var limitationErrors = new List<string>();

            // Create color variations for each group
            for (int groupIndex = 0; groupIndex < groups.Count; groupIndex++)
            {
                var group = groups[groupIndex];
                int colorNumber = startingColorNumber + groupIndex;
                string colorName = $"{COLOR_PREFIX}{colorNumber}";

                var colorVariation = CreateColorVariation(colorMenu, colorName, colorNumber, targetRoot, uniqueParameterName,
                    group, perObject, out int groupMatches, out string limitationError);
                createdVariations.Add(colorVariation);
                if (!string.IsNullOrEmpty(limitationError))
                {
                    limitationErrors.Add(limitationError);
                }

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

            string resultMessage = createSuccessMessage(isNewMenu, groups.Count, startingColorNumber);

            // If there were limitation errors, return them as warning
            if (limitationErrors.Count > 0)
            {
                return new GenerationResult
                {
                    success = false,
                    message = string.Join("\n\n", limitationErrors),
                    createdObject = createdVariations.Count > 0 ? createdVariations[0] : null
                };
            }

            return new GenerationResult
            {
                success = true,
                message = resultMessage,
                createdObject = createdVariations.Count > 0 ? createdVariations[0] : null
            };
        }

        private static GameObject CreateMaterialSwapVariation(Transform colorMenu, string colorName, int colorNumber, string gameObjectName, string parameterName)
        {
            var colorVariation = ModularAvatarIntegration.CreateMenuToggleVariation(colorMenu, colorName, colorNumber, gameObjectName, parameterName);
#if MODULAR_AVATAR_INSTALLED
            Undo.AddComponent<ModularAvatarMaterialSwap>(colorVariation);
#endif
            return colorVariation;
        }

        private static GameObject CreateMenuToggleVariation(Transform colorMenu, string colorName, int colorNumber, string gameObjectName, string parameterName)
        {
            return ModularAvatarIntegration.CreateMenuToggleVariation(colorMenu, colorName, colorNumber, gameObjectName, parameterName);
        }

        /// <summary>
        /// Builds error message for Material Swap limitation
        /// </summary>
        private static string BuildLimitationErrorMessage(List<string> conflictDetails)
        {
            return Localization.S("maMaterialHelper.swapLimitation", string.Join("\n", conflictDetails));
        }

        /// <summary>
        /// Sets up material swaps for a specific group
        /// Returns the number of successful matches (errorMessage will be set if limitation was detected)
        /// </summary>
        private static int SetupMaterialSwapsForGroup(GameObject colorVariation, GameObject targetRoot, List<MaterialSetupData> group,
            NameAffixTrimmer nameTrimmer, out string errorMessage)
        {
            errorMessage = null;
            var materialSwapData = new Dictionary<Material, MaterialSwapInfo>();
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

                // Create material swaps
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

                    if (currentMaterials[hostSlot] != null && sourceSetup.materials[sourceSlot] != null)
                    {
                        var fromMaterial = currentMaterials[hostSlot];
                        var toMaterial = sourceSetup.materials[sourceSlot];

                        // Group material swaps by source material
                        if (!materialSwapData.ContainsKey(fromMaterial))
                        {
                            materialSwapData[fromMaterial] = new MaterialSwapInfo();
                        }

                        materialSwapData[fromMaterial].AddMapping(toMaterial, matchedTransform.gameObject, hostSlot);
                        totalMatchCount++;
                    }
                }
            }

            // Process grouped material swaps and handle conflicts
            ProcessMaterialSwapGroups(colorVariation, targetRoot, materialSwapData, out errorMessage);

            return totalMatchCount;
        }

        /// <summary>
        /// Processes grouped material swaps and handles conflicts
        /// Returns error message if Material Swap limitation was detected, null otherwise
        /// </summary>
        private static void ProcessMaterialSwapGroups(GameObject colorVariation, GameObject targetRoot, Dictionary<Material, MaterialSwapInfo> materialSwapData, out string errorMessage)
        {
            errorMessage = null;

            // First, check for Material Swap limitations
            var limitationErrors = new List<string>();
            foreach (var kvp in materialSwapData)
            {
                var fromMaterial = kvp.Key;
                var swapInfo = kvp.Value;

                if (swapInfo.HasSameObjectMultipleTargets(out var conflictDetails))
                {
                    limitationErrors.Add("\n" + Localization.S("maMaterialHelper.swapLimitation.conflictHeader", fromMaterial.name));
                    limitationErrors.AddRange(conflictDetails);
                }
            }

            // If limitations detected, build error message but continue processing
            if (limitationErrors.Count > 0)
            {
                errorMessage = BuildLimitationErrorMessage(limitationErrors);
                Debug.LogWarning($"[MA Material Helper] {errorMessage}");
            }

            var mainSwaps = new List<(Material from, Material to)>();

            foreach (var kvp in materialSwapData)
            {
                var fromMaterial = kvp.Key;
                var swapInfo = kvp.Value;

                if (!swapInfo.HasConflicts)
                {
                    // No conflicts - add to main component
                    var targetMaterial = swapInfo.TargetMaterials.First();
                    mainSwaps.Add((fromMaterial, targetMaterial));
                }
                else
                {
                    // Handle conflicts by creating separate components
                    var mostCommonTarget = swapInfo.GetMostCommonTarget();
                    mainSwaps.Add((fromMaterial, mostCommonTarget));

                    // Create separate components for conflicting mappings
                    foreach (var targetMaterial in swapInfo.TargetMaterials)
                    {
                        if (targetMaterial != mostCommonTarget)
                        {
                            var affectedObjects = swapInfo.GetObjectsForTarget(targetMaterial);
                            CreateConflictResolutionComponent(colorVariation, fromMaterial, targetMaterial, affectedObjects);
                        }
                    }
                }
            }

            // Apply main swaps to the primary component
            if (mainSwaps.Count > 0)
            {
                ModularAvatarIntegration.SetupMaterialSwap(colorVariation, targetRoot, mainSwaps);
            }
        }

        /// <summary>
        /// Creates a separate MaterialSwap component for conflict resolution
        /// </summary>
        private static void CreateConflictResolutionComponent(GameObject colorVariation, Material fromMaterial, Material toMaterial, HashSet<GameObject> targetObjects)
        {
            var swaps = new List<(Material from, Material to)> { (fromMaterial, toMaterial) };

            // Create a separate MaterialSwap component for each conflicting target object
            foreach (var targetObject in targetObjects)
            {
                ModularAvatarIntegration.AddMaterialSwapComponentToObject(colorVariation, targetObject, swaps);
            }
        }

        /// <summary>
        /// Sets up material swaps with individual components per object for a specific group
        /// Returns the number of successful matches (errorMessage will be set if limitation was detected)
        /// </summary>
        private static int SetupMaterialSwapsPerObjectForGroup(GameObject colorVariation, GameObject targetRoot, List<MaterialSetupData> group,
            NameAffixTrimmer nameTrimmer, out string errorMessage)
        {
            errorMessage = null;
            int totalMatchCount = 0;
            var limitationErrors = new List<string>();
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

                // Create material swaps for this specific object
                var objectSwaps = new List<(Material from, Material to)>();
                var currentMaterials = renderer.sharedMaterials;
                // Slot remapping (if present) maps each host slot back to its reference-order source slot.
                var slotMap = MaterialSlotRemapUtil.ResolveSlotMap(matchedTransform);

                // Track material mappings for this object to detect conflicts
                var materialMappings = new Dictionary<Material, List<(int slotIndex, Material targetMaterial)>>();

                for (int hostSlot = 0; hostSlot < currentMaterials.Length; hostSlot++)
                {
                    int sourceSlot = slotMap != null ? slotMap[hostSlot] : hostSlot;
                    if (sourceSlot < 0 || sourceSlot >= sourceSetup.materials.Length)
                    {
                        continue;
                    }

                    if (currentMaterials[hostSlot] != null && sourceSetup.materials[sourceSlot] != null)
                    {
                        var fromMaterial = currentMaterials[hostSlot];
                        var toMaterial = sourceSetup.materials[sourceSlot];

                        objectSwaps.Add((fromMaterial, toMaterial));

                        // Track this mapping
                        if (!materialMappings.ContainsKey(fromMaterial))
                        {
                            materialMappings[fromMaterial] = new List<(int, Material)>();
                        }
                        materialMappings[fromMaterial].Add((hostSlot, toMaterial));
                    }
                }

                // Check for Material Swap limitations in this object
                foreach (var kvp in materialMappings)
                {
                    var fromMaterial = kvp.Key;
                    var mappings = kvp.Value;

                    // Check if same material maps to different targets
                    var uniqueTargets = mappings.Select(m => m.targetMaterial).Distinct().ToList();
                    if (uniqueTargets.Count > 1)
                    {
                        var slotInfo = string.Join(", ", mappings.Select(m => $"Slot{m.slotIndex}→{m.targetMaterial.name}"));
                        limitationErrors.Add($"  - '{matchedTransform.name}': Material '{fromMaterial.name}' → {slotInfo}");
                    }
                }

                // Create component if there are valid swaps
                if (objectSwaps.Count > 0)
                {
                    ModularAvatarIntegration.AddMaterialSwapComponentToObject(
                        colorVariation,
                        matchedTransform.gameObject,
                        objectSwaps
                    );
                    totalMatchCount += objectSwaps.Count;
                }
            }

            // If limitations detected, build error message but continue
            if (limitationErrors.Count > 0)
            {
                errorMessage = BuildLimitationErrorMessage(limitationErrors);
                Debug.LogWarning($"[MA Material Helper] {errorMessage}");
            }

            return totalMatchCount;
        }

        #endregion
    }
}
