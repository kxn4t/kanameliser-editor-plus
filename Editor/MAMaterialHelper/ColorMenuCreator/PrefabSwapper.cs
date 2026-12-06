using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// Replaces the Prefab asset of the base instance in the scene with another color Prefab.
    /// <para>
    /// Built on <see cref="PrefabUtility.ReplacePrefabAssetOfPrefabInstance(GameObject, GameObject, PrefabReplacingSettings, InteractionMode)"/>,
    /// which keeps the instance's GameObjects and Components (so references to them, e.g. from Modular
    /// Avatar components, stay valid) along with its added objects and property overrides. Verified for
    /// Variants of the same base and for unrelated Prefabs with the same hierarchy.
    /// </para>
    /// </summary>
    internal static class PrefabSwapper
    {
        private const string MaterialsProperty = "m_Materials";

        /// <summary>
        /// True when the instance can be swapped. Unity only replaces the asset of an outermost Prefab
        /// instance; an outfit nested in an avatar Prefab instance throws.
        /// </summary>
        public static bool CanSwap(GameObject instanceRoot)
        {
            return instanceRoot != null
                   && !EditorUtility.IsPersistent(instanceRoot)
                   && PrefabUtility.IsOutermostPrefabInstanceRoot(instanceRoot);
        }

        /// <summary>
        /// Renderers under the instance whose material slots are overridden on the instance. Such
        /// overrides survive a swap and hide the new Prefab's materials.
        /// </summary>
        public static List<Renderer> FindMaterialOverrides(GameObject instanceRoot)
        {
            var result = new List<Renderer>();
            if (instanceRoot == null) return result;

            foreach (var renderer in instanceRoot.GetComponentsInChildren<Renderer>(true))
            {
                // Renderers added on the instance have nothing to revert to
                if (!PrefabUtility.IsPartOfPrefabInstance(renderer) || PrefabUtility.IsAddedComponentOverride(renderer)) continue;

                var property = new SerializedObject(renderer).FindProperty(MaterialsProperty);
                if (property != null && property.prefabOverride) result.Add(renderer);
            }

            return result;
        }

        /// <summary>
        /// Swaps the instance to <paramref name="newPrefab"/> as one Undo step. The root is renamed to the
        /// new Prefab's name, so the instance reads as an instance of that Prefab. When
        /// <paramref name="revertMaterialOverrides"/> is set, material overrides on the instance are
        /// reverted so the new colors show; every other override is kept.
        /// </summary>
        public static void Swap(GameObject instanceRoot, GameObject newPrefab, bool revertMaterialOverrides)
        {
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Swap Color Prefab");
            int undoGroup = Undo.GetCurrentGroup();

            var settings = new PrefabReplacingSettings
            {
                objectMatchMode = ObjectMatchMode.ByHierarchy,
                prefabOverridesOptions = PrefabOverridesOptions.KeepAllPossibleOverrides,
                changeRootNameToAssetName = true,
            };
            PrefabUtility.ReplacePrefabAssetOfPrefabInstance(instanceRoot, newPrefab, settings, InteractionMode.UserAction);

            if (revertMaterialOverrides)
            {
                foreach (var renderer in FindMaterialOverrides(instanceRoot))
                {
                    var property = new SerializedObject(renderer).FindProperty(MaterialsProperty);
                    PrefabUtility.RevertPropertyOverride(property, InteractionMode.UserAction);
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
        }
    }
}
