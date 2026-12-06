using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// Entry point for Color Menu Creator's NDMF preview. Wraps every NDMF call so the window does not
    /// use <c>#if KEP_NDMF_PREVIEW</c> directly; without NDMF 1.11+ the preview is unavailable and all
    /// calls are no-ops.
    /// </summary>
    internal static class ColorMenuPreview
    {
#if KEP_NDMF_PREVIEW
        public static bool IsAvailable => true;
#else
        public static bool IsAvailable => false;
#endif

        // Last published materials; unchanged content is not republished, so refreshing the window does
        // not invalidate the preview pipeline needlessly
        private static Dictionary<Renderer, Material[]> _lastShown;

        /// <summary>
        /// Shows the given full material arrays on the scene Renderers that are its keys. Null or empty
        /// clears the preview.
        /// </summary>
        public static void Show(Dictionary<Renderer, Material[]> materialsByRenderer)
        {
            if (materialsByRenderer == null || materialsByRenderer.Count == 0)
            {
                Clear();
                return;
            }
            if (SameContent(_lastShown, materialsByRenderer)) return;

            _lastShown = new Dictionary<Renderer, Material[]>();
            foreach (var kv in materialsByRenderer)
            {
                _lastShown[kv.Key] = (Material[])kv.Value.Clone();
            }

#if KEP_NDMF_PREVIEW
            ColorMenuPreviewFilter.Publish(new ColorMenuPreviewRequest(_lastShown));
#endif
        }

        public static void Clear()
        {
            if (_lastShown == null) return;
            _lastShown = null;

#if KEP_NDMF_PREVIEW
            ColorMenuPreviewFilter.Publish(null);
#endif
        }

        private static bool SameContent(Dictionary<Renderer, Material[]> a, Dictionary<Renderer, Material[]> b)
        {
            if (a == null || b == null || a.Count != b.Count) return false;
            foreach (var kv in b)
            {
                if (!a.TryGetValue(kv.Key, out var materials) || materials.Length != kv.Value.Length) return false;
                for (int i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != kv.Value[i]) return false;
                }
            }
            return true;
        }
    }

    /// <summary>
    /// Immutable snapshot of what the preview shows: the full material array of each scene Renderer.
    /// A new instance is published for every change, so equality is by reference.
    /// </summary>
    internal sealed class ColorMenuPreviewRequest : IEquatable<ColorMenuPreviewRequest>
    {
        public ColorMenuPreviewRequest(Dictionary<Renderer, Material[]> materialsByRenderer)
        {
            MaterialsByRenderer = materialsByRenderer;
        }

        public IReadOnlyDictionary<Renderer, Material[]> MaterialsByRenderer { get; }

        public bool Equals(ColorMenuPreviewRequest other) => ReferenceEquals(this, other);

        public override bool Equals(object obj) => ReferenceEquals(this, obj);

        public override int GetHashCode() => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(this);
    }
}
