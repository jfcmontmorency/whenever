using System.Collections.Generic;
using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Shared temporary-material apply/restore, used by both Material Action's Restore Original mode and
    /// Condition's Hint Material. Sharing one cache means the two features never disagree about what "the
    /// original" was if they happen to touch the same Renderer.
    /// </summary>
    internal static class RendererMaterialOverride
    {
        private static readonly Dictionary<Renderer, Material[]> s_Originals = new Dictionary<Renderer, Material[]>();

#if UNITY_EDITOR
        // Renderers are recreated (or destroyed) between Play sessions, so cached entries from a
        // previous session are never valid to restore from - clear regardless of Fast Enter Play Mode /
        // domain reload settings.
        [UnityEditor.InitializeOnEnterPlayMode]
        private static void ResetCache()
        {
            s_Originals.Clear();
        }
#endif

        public static void Apply(Renderer renderer, Material material)
        {
            if (renderer == null || material == null) return;

            Material[] original = RememberOriginal(renderer);

            Material[] materials = new Material[original.Length];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.materials = materials;
            UpdateOutlineNormals(renderer, material);
        }

        /// <summary>
        /// Keeps every material the Renderer already has and puts one more on top of them - the typical use
        /// is an outline material, which only makes sense next to the object's own look. Always built from
        /// the remembered original, so adding twice (or after an Apply) never stacks up extra slots.
        /// </summary>
        public static void Add(Renderer renderer, Material material)
        {
            if (renderer == null || material == null) return;

            Material[] original = RememberOriginal(renderer);

            Material[] materials = new Material[original.Length + 1];
            for (int i = 0; i < original.Length; i++) materials[i] = original[i];
            materials[original.Length] = material;
            renderer.materials = materials;
            UpdateOutlineNormals(renderer, material);
        }

        // An outline material (Whenever's Hint Effect) gets gap-free directions to push the mesh along;
        // anything else gets the Renderer's own vertex streams back.
        private static void UpdateOutlineNormals(Renderer renderer, Material material)
        {
            if (SmoothOutlineNormals.Wants(material)) SmoothOutlineNormals.Attach(renderer);
            else SmoothOutlineNormals.Detach(renderer);
        }

        // Only remember the first Apply/Add - a second one before a Restore (e.g. re-entering before the
        // exit fired) must not overwrite the real original with whatever's currently showing.
        private static Material[] RememberOriginal(Renderer renderer)
        {
            if (!s_Originals.TryGetValue(renderer, out Material[] original))
            {
                original = renderer.sharedMaterials;
                s_Originals[renderer] = original;
            }

            return original;
        }

        public static void Restore(Renderer renderer)
        {
            if (renderer == null) return;

            if (s_Originals.TryGetValue(renderer, out Material[] original))
            {
                renderer.materials = original;
                s_Originals.Remove(renderer);
            }

            SmoothOutlineNormals.Detach(renderer);
        }
    }
}
