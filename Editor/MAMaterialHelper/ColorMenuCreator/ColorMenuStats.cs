using System;
using System.Collections.Generic;
using Kanameliser.EditorPlus;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Profiling;

namespace Kanameliser.Editor.MAMaterialHelper.ColorMenuCreator
{
    /// <summary>
    /// Performance figures of the outfit as VRChat ranks them. Every color a menu can show is included
    /// in the build, so texture memory grows with each color; material slots do not, since a color menu
    /// only replaces the materials in them.
    /// </summary>
    internal readonly struct ColorMenuStats
    {
        public ColorMenuStats(int materialSlots, int changedSlots, long textureBytes)
        {
            MaterialSlots = materialSlots;
            ChangedSlots = changedSlots;
            TextureBytes = textureBytes;
        }

        /// <summary>
        /// Material slots of the outfit, counted as Mesh Info Display does for VRChat's Material Slots:
        /// mesh renderers plus particle systems and Trail / Line renderers.
        /// </summary>
        public int MaterialSlots { get; }

        /// <summary>
        /// Slots of the Renderers whose materials an included color changes. AAO: Avatar Optimizer's
        /// Trace and Optimize does not merge meshes with material animations, so these slots remain after
        /// the build unless the meshes are merged by hand (Merge Skinned Mesh (Color Menu Safe)).
        /// </summary>
        public int ChangedSlots { get; }

        /// <summary>
        /// Memory of the distinct textures, estimated from their size, mipmaps and the format imported for
        /// the active build target (as VRChat's texture memory statistic does).
        /// </summary>
        public long TextureBytes { get; }

        /// <summary>
        /// Figures of the base instance with the materials each included color applies to it (as matched
        /// for the preview).
        /// </summary>
        public static ColorMenuStats Compute(GameObject baseRoot, IEnumerable<ColorVariantMatch> includedColors)
        {
            var materials = new HashSet<Material>();
            if (baseRoot != null)
            {
                foreach (var renderer in baseRoot.GetComponentsInChildren<Renderer>(true))
                {
                    AddMaterials(materials, renderer.sharedMaterials);
                }
            }

            var changedRenderers = new HashSet<Renderer>();
            if (includedColors != null)
            {
                foreach (var match in includedColors)
                {
                    if (match == null) continue;
                    foreach (var kv in match.PreviewMaterials)
                    {
                        AddMaterials(materials, kv.Value);
                        if (kv.Key != null && Differs(kv.Key.sharedMaterials, kv.Value)) changedRenderers.Add(kv.Key);
                    }
                }
            }

            var textures = new HashSet<Texture>();
            foreach (var material in materials)
            {
                foreach (var property in material.GetTexturePropertyNames())
                {
                    var texture = material.GetTexture(property);
                    if (texture != null) textures.Add(texture);
                }
            }

            long bytes = 0;
            foreach (var texture in textures)
            {
                bytes += EstimateTextureBytes(texture);
            }

            int slots = 0;
            if (baseRoot != null)
            {
                var info = new MeshInfoCalculator().CalculateMeshInfo(new[] { baseRoot });
                slots = info.MaterialSlots + info.ParticleMaterialSlots + info.TrailLineMaterialSlots;
            }

            int changedSlots = 0;
            foreach (var renderer in changedRenderers)
            {
                changedSlots += renderer.sharedMaterials.Length;
            }

            return new ColorMenuStats(slots, changedSlots, bytes);
        }

        private static bool Differs(Material[] current, Material[] applied)
        {
            int count = Math.Min(current.Length, applied.Length);
            for (int i = 0; i < count; i++)
            {
                if (current[i] != applied[i]) return true;
            }
            return false;
        }

        private static void AddMaterials(HashSet<Material> set, Material[] materials)
        {
            if (materials == null) return;
            foreach (var material in materials)
            {
                if (material != null) set.Add(material);
            }
        }

        /// <summary>GPU memory of a texture: every mip level of every layer in its imported format.</summary>
        internal static long EstimateTextureBytes(Texture texture)
        {
            switch (texture)
            {
                case Texture2D t:
                    return MipChainBytes(t.width, t.height, t.graphicsFormat, t.mipmapCount);
                case Cubemap t:
                    return 6 * MipChainBytes(t.width, t.height, t.graphicsFormat, t.mipmapCount);
                case Texture2DArray t:
                    return t.depth * MipChainBytes(t.width, t.height, t.graphicsFormat, t.mipmapCount);
                case Texture3D t:
                    return t.depth * MipChainBytes(t.width, t.height, t.graphicsFormat, t.mipmapCount);
                default:
                    // Render textures and the like: fall back to what Unity reports
                    return Profiler.GetRuntimeMemorySizeLong(texture);
            }
        }

        private static long MipChainBytes(int width, int height, GraphicsFormat format, int mipCount)
        {
            long bytes = 0;
            for (int mip = 0; mip < Math.Max(1, mipCount); mip++)
            {
                bytes += GraphicsFormatUtility.ComputeMipmapSize(Math.Max(1, width >> mip), Math.Max(1, height >> mip), format);
            }
            return bytes;
        }

        /// <summary>"12.3 MB" style text, in MiB as VRChat shows texture memory.</summary>
        public static string FormatBytes(long bytes)
        {
            return $"{bytes / (1024.0 * 1024.0):0.0} MB";
        }
    }
}
