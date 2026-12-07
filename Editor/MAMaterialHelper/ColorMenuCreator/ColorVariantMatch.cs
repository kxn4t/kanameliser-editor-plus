using System.Collections.Generic;
using Kanameliser.Editor.MAMaterialHelper.Common;
using UnityEngine;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// How one color Prefab maps onto the base instance in the scene, computed with the same rules the
    /// menu generation uses (<see cref="ObjectMatcher"/> and Material Slot Remapping), so the preview and
    /// the Match column show what the generated menu will do.
    /// </summary>
    internal sealed class ColorVariantMatch
    {
        /// <summary>Renderers with materials in the color Prefab.</summary>
        public int SourceRendererCount { get; private set; }

        /// <summary>Of those, the ones matched to a Renderer of the base instance.</summary>
        public int MatchedRendererCount { get; private set; }

        /// <summary>
        /// Of the matched ones, those whose names agree (see <see cref="NamesAgree"/>). The rest were paired
        /// by a similar name only, which may be the wrong object.
        /// </summary>
        public int NameMatchedRendererCount { get; private set; }

        /// <summary>Material slots whose material differs from the base instance's current one.</summary>
        public int ChangedSlotCount { get; private set; }

        /// <summary>Relative paths (or names) of the color Prefab's Renderers that found no match.</summary>
        public List<string> UnmatchedRenderers { get; } = new List<string>();

        /// <summary>
        /// Full material array each matched base Renderer would show with this color: the Renderer's
        /// current materials with the color's materials applied. Keys are scene Renderers.
        /// </summary>
        public Dictionary<Renderer, Material[]> PreviewMaterials { get; } = new Dictionary<Renderer, Material[]>();

        public bool HasUnmatched => MatchedRendererCount < SourceRendererCount;

        /// <summary>Scans the materials of a color Prefab (an asset; it does not need to be in the scene).</summary>
        public static List<MaterialSetupData> Scan(GameObject colorPrefab)
        {
            return MaterialSetupCopier.CopyMaterialSetup(colorPrefab).materialSetups;
        }

        /// <summary>Matches the scanned materials of a color Prefab against the base instance.</summary>
        /// <param name="nameTrimmer">Words to ignore in object names when matching; null for none.</param>
        public static ColorVariantMatch Compute(GameObject baseRoot, List<MaterialSetupData> colorSetups,
            NameAffixTrimmer nameTrimmer = null)
        {
            var result = new ColorVariantMatch();
            if (baseRoot == null || colorSetups == null) return result;

            var matchedTargets = new HashSet<Transform>();
            foreach (var setup in colorSetups)
            {
                result.SourceRendererCount++;

                var matched = ObjectMatcher.FindMatchingObject(baseRoot.transform, setup.objectName,
                    setup.relativePath, setup.hierarchyDepth, setup.rootObjectName, matchedTargets, setup.rendererType, nameTrimmer);
                var renderer = matched != null ? matched.GetComponent<Renderer>() : null;
                if (renderer == null || renderer.sharedMaterials == null)
                {
                    result.UnmatchedRenderers.Add(string.IsNullOrEmpty(setup.relativePath) ? setup.objectName : setup.relativePath);
                    continue;
                }

                result.MatchedRendererCount++;
                if (NamesAgree(setup.objectName, matched.name, nameTrimmer)) result.NameMatchedRendererCount++;

                var current = renderer.sharedMaterials;
                if (!result.PreviewMaterials.TryGetValue(renderer, out var materials))
                {
                    materials = (Material[])current.Clone();
                    result.PreviewMaterials[renderer] = materials;
                }

                // Same slot resolution as MaterialSetterGenerator: remapping maps each host slot to its source slot
                var slotMap = MaterialSlotRemapUtil.ResolveSlotMap(matched);
                for (int hostSlot = 0; hostSlot < current.Length; hostSlot++)
                {
                    int sourceSlot = slotMap != null ? slotMap[hostSlot] : hostSlot;
                    if (sourceSlot < 0 || sourceSlot >= setup.materials.Length) continue;

                    var material = setup.materials[sourceSlot];
                    if (material == null) continue;

                    if (material != current[hostSlot]) result.ChangedSlotCount++;
                    materials[hostSlot] = material;
                }
            }

            return result;
        }

        /// <summary>
        /// Whether two object names are the same apart from case, the ignored words and the suffixes
        /// Unity or Blender add to duplicates ("Hat (1)", "Hat.001").
        /// </summary>
        internal static bool NamesAgree(string sourceName, string targetName, NameAffixTrimmer nameTrimmer)
        {
            if (nameTrimmer != null)
            {
                sourceName = nameTrimmer.Trim(sourceName);
                targetName = nameTrimmer.Trim(targetName);
            }
            return string.Equals(ObjectMatcher.NormalizeName(sourceName), ObjectMatcher.NormalizeName(targetName),
                System.StringComparison.OrdinalIgnoreCase);
        }
    }
}
