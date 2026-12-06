#if KEP_NDMF_PREVIEW
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Kanameliser.EditorPlus;
using nadena.dev.ndmf;
using nadena.dev.ndmf.preview;
using UnityEngine;

[assembly: ExportsPlugin(typeof(Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator.ColorMenuPreviewPlugin))]

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// Registers Color Menu Creator's preview with NDMF. NDMF only accepts preview filters attached to a
    /// build pass, so the pass itself does nothing.
    /// </summary>
    internal class ColorMenuPreviewPlugin : Plugin<ColorMenuPreviewPlugin>
    {
        public override string QualifiedName => "net.kanameliser.editor-plus.color-menu-creator-preview";
        public override string DisplayName => "Kanameliser Editor Plus - Color Menu Creator Preview";

        protected override void Configure()
        {
            // Resolving comes before Transforming and Optimizing, where Modular Avatar, TexTransTool and
            // Avatar Optimizer register their previews, so they see the previewed color as the starting
            // point, the same as when the color Prefab is actually placed.
            // A fresh filter instance per Configure: NDMF before 1.13 does not reject duplicates.
            InPhase(BuildPhase.Resolving)
                .Run("Color Menu Creator preview (no build-time effect)", _ => { })
                .PreviewingWith(new ColorMenuPreviewFilter());
        }
    }

    /// <summary>
    /// NDMF preview filter that shows a color on the base instance chosen in Color Menu Creator. It
    /// replaces the material slots of the preview proxies of the Renderers in the published request.
    /// </summary>
    /// <remarks>
    /// Same approach as Color Variant Prefab Generator's Batch Generator preview:
    /// <list type="bullet">
    /// <item>Materials are applied in OnFrame, after NDMF copies the original Renderer to the proxy each
    /// frame, as Modular Avatar's Material Setter preview does. No Material is created and the original
    /// Renderer is never written.</item>
    /// <item>The swap is not registered in NDMF's ObjectRegistry: the previewed materials are not a
    /// build-time replacement of the base materials.</item>
    /// <item>WhatChanged is 0 when nothing changed, so downstream filters are not recomputed needlessly.</item>
    /// <item>Only MeshRenderer / SkinnedMeshRenderer are returned and each Renderer at most once; NDMF
    /// drops all groups of a filter that violates either rule.</item>
    /// </list>
    /// Only APIs available in NDMF 1.11 are used.
    /// </remarks>
    internal sealed class ColorMenuPreviewFilter : IRenderFilter
    {
        // Static: NDMF creates fresh plugin and filter instances each time it resolves plugins, and the
        // preview settings window toggles the node it finds on its own instances
        private static readonly TogglablePreviewNode EnableNode = TogglablePreviewNode.Create(
            () => Localization.S("colorMenuCreator.preview.nodeName"),
            qualifiedName: "net.kanameliser.editor-plus/ColorMenuCreatorPreview",
            initialState: true);

        private static readonly PublishedValue<ColorMenuPreviewRequest> Request =
            new PublishedValue<ColorMenuPreviewRequest>(null, "ColorMenuCreatorPreview");

        /// <summary>Publishes a new request; null clears the preview.</summary>
        internal static void Publish(ColorMenuPreviewRequest request)
        {
            Request.Value = request;
        }

        public IEnumerable<TogglablePreviewNode> GetPreviewControlNodes()
        {
            yield return EnableNode;
        }

        public bool IsEnabled(ComputeContext context)
        {
            return context.Observe(EnableNode.IsEnabled);
        }

        public ImmutableList<RenderGroup> GetTargetGroups(ComputeContext context)
        {
            try
            {
                var request = context.Observe(Request);
                if (request == null) return ImmutableList<RenderGroup>.Empty;

                var targets = new List<Renderer>();
                foreach (var kv in request.MaterialsByRenderer)
                {
                    var renderer = kv.Key;
                    if (renderer == null || !(renderer is MeshRenderer || renderer is SkinnedMeshRenderer)) continue;

                    // Skip Renderers that already look like the color, so no proxy is created for them
                    var current = context.Observe(renderer, r => r.sharedMaterials, (a, b) => a.SequenceEqual(b));
                    if (!DiffersFrom(current, kv.Value)) continue;

                    targets.Add(renderer);
                }

                return targets.Select(RenderGroup.For).ToImmutableList();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[MA Material Helper] Color Menu Creator preview failed to collect target Renderers: {ex}");
                return ImmutableList<RenderGroup>.Empty;
            }
        }

        public Task<IRenderFilterNode> Instantiate(
            RenderGroup group,
            IEnumerable<(Renderer, Renderer)> proxyPairs,
            ComputeContext context)
        {
            var node = new Node(proxyPairs.First().Item1);
            return node.Refresh(Enumerable.Empty<(Renderer, Renderer)>(), context, 0);
        }

        private static bool DiffersFrom(Material[] current, Material[] desired)
        {
            int count = Math.Min(current.Length, desired.Length);
            for (int i = 0; i < count; i++)
            {
                if (current[i] != desired[i]) return true;
            }
            return false;
        }

        private sealed class Node : IRenderFilterNode
        {
            private readonly Renderer _original;
            private Material[] _materials = Array.Empty<Material>();

            public RenderAspects WhatChanged { get; private set; } = RenderAspects.Material;

            public Node(Renderer original)
            {
                _original = original;
            }

            public Task<IRenderFilterNode> Refresh(
                IEnumerable<(Renderer, Renderer)> proxyPairs,
                ComputeContext context,
                RenderAspects updatedAspects)
            {
                var request = context.Observe(Request);
                Material[] materials = null;
                if (request != null) request.MaterialsByRenderer.TryGetValue(_original, out materials);
                materials ??= Array.Empty<Material>();

                if (materials.SequenceEqual(_materials))
                {
                    WhatChanged = 0;
                }
                else
                {
                    _materials = materials;
                    WhatChanged = RenderAspects.Material;
                }

                return Task.FromResult<IRenderFilterNode>(this);
            }

            public void OnFrame(Renderer original, Renderer proxy)
            {
                if (original == null || proxy == null || _materials.Length == 0) return;

                var materials = proxy.sharedMaterials;
                int count = Math.Min(materials.Length, _materials.Length);
                for (int i = 0; i < count; i++)
                {
                    materials[i] = _materials[i];
                }
                proxy.sharedMaterials = materials;
            }
        }
    }
}
#endif
