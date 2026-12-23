using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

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

        // What is laid over a Renderer whose mesh has several sub-meshes, to hold the material Add puts on top.
        private sealed class Highlight
        {
            public readonly List<Renderer> Covers = new List<Renderer>();
            public readonly List<Material> Copies = new List<Material>();
        }

        private static readonly Dictionary<Renderer, Highlight> s_Highlights = new Dictionary<Renderer, Highlight>();
        private const string CoverName = "Whenever Highlight";

        // The passes URP draws for an object, in the order it draws them.
        private static readonly string[] s_PassOrder = { "SRPDefaultUnlit", "UniversalForward", "UniversalForwardOnly" };

#if UNITY_EDITOR
        // Renderers are recreated (or destroyed) between Play sessions, so cached entries from a
        // previous session are never valid to restore from - clear regardless of Fast Enter Play Mode /
        // domain reload settings.
        [UnityEditor.InitializeOnEnterPlayMode]
        private static void ResetCache()
        {
            s_Originals.Clear();
            s_Highlights.Clear();
        }
#endif

        public static void Apply(Renderer renderer, Material material)
        {
            if (renderer == null || material == null) return;

            Material[] original = RememberOriginal(renderer);

            Material[] materials = new Material[original.Length];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            RemoveHighlight(renderer);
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
            RemoveHighlight(renderer);

            // A material past the last sub-mesh is drawn over that one only. A mesh made of several gets the
            // extra material on a copy laid over it instead, once for each of them.
            Mesh mesh = MeshOf(renderer);
            if (mesh != null && mesh.subMeshCount > 1 && !renderer.isPartOfStaticBatch)
            {
                renderer.materials = original; // in case Apply had replaced them
                SmoothOutlineNormals.Detach(renderer);
                s_Highlights[renderer] = LayOver(renderer, mesh, material);
                return;
            }

            Material[] materials = new Material[original.Length + 1];
            for (int i = 0; i < original.Length; i++) materials[i] = original[i];
            materials[original.Length] = material;
            renderer.materials = materials;
            UpdateOutlineNormals(renderer, material);
        }

        private static Mesh MeshOf(Renderer renderer)
        {
            if (renderer is SkinnedMeshRenderer skinned) return skinned.sharedMesh;

            MeshFilter filter = renderer is MeshRenderer ? renderer.GetComponent<MeshFilter>() : null;
            return filter != null ? filter.sharedMesh : null;
        }

        // Children that draw the same mesh at the same place, with the material in every slot. Unity finishes
        // one sub-mesh, all passes, before the next: with a shader of several passes (an outline after a fill),
        // the outline of one part would land on the next. So each pass gets a child of its own, drawn after the
        // previous pass has covered every part.
        private static Highlight LayOver(Renderer renderer, Mesh mesh, Material material)
        {
            var highlight = new Highlight();
            List<string> passes = PassesOf(material);
            Transform parent = renderer.transform;

            for (int layer = 0; layer < Mathf.Max(1, passes.Count); layer++)
            {
                Material shown = material;
                if (passes.Count > 1)
                {
                    shown = new Material(material) { renderQueue = material.renderQueue + layer };
                    foreach (string pass in s_PassOrder) shown.SetShaderPassEnabled(pass, pass == passes[layer]);
                    highlight.Copies.Add(shown);
                }

                Renderer cover = Cover(renderer, mesh, shown, parent);
                highlight.Covers.Add(cover);
                UpdateOutlineNormals(cover, material);
                parent = highlight.Covers[0].transform; // removing the first one removes them all
            }

            return highlight;
        }

        private static List<string> PassesOf(Material material)
        {
            var found = new bool[s_PassOrder.Length];
            var lightMode = new ShaderTagId("LightMode");
            for (int i = 0; i < material.passCount; i++)
            {
                // Unity gives some tags back in capitals (SRPDefaultUnlit)
                string name = material.shader.FindPassTagValue(i, lightMode).name;
                for (int at = 0; at < s_PassOrder.Length; at++)
                {
                    if (string.Equals(name, s_PassOrder[at], System.StringComparison.OrdinalIgnoreCase)) found[at] = true;
                }
            }

            var passes = new List<string>();
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i]) passes.Add(s_PassOrder[i]);
            }

            return passes;
        }

        // The mesh is shared and never read, so it doesn't need Read/Write.
        private static Renderer Cover(Renderer renderer, Mesh mesh, Material material, Transform parent)
        {
            var go = new GameObject(CoverName) { layer = renderer.gameObject.layer };
            go.transform.SetParent(parent, false);

            Renderer cover;
            if (renderer is SkinnedMeshRenderer source)
            {
                SkinnedMeshRenderer skinned = go.AddComponent<SkinnedMeshRenderer>();
                skinned.sharedMesh = mesh;
                skinned.bones = source.bones;
                skinned.rootBone = source.rootBone;
                skinned.localBounds = source.localBounds;
                for (int i = 0; i < mesh.blendShapeCount; i++) skinned.SetBlendShapeWeight(i, source.GetBlendShapeWeight(i));
                cover = skinned;
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                cover = go.AddComponent<MeshRenderer>();
            }

            var materials = new Material[mesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            cover.sharedMaterials = materials;
            cover.shadowCastingMode = ShadowCastingMode.Off;
            cover.receiveShadows = renderer.receiveShadows;
            cover.renderingLayerMask = renderer.renderingLayerMask;
            return cover;
        }

        private static void RemoveHighlight(Renderer renderer)
        {
            if (!s_Highlights.TryGetValue(renderer, out Highlight highlight)) return;

            s_Highlights.Remove(renderer);
            foreach (Renderer cover in highlight.Covers)
            {
                if (cover == null) continue;

                SmoothOutlineNormals.Detach(cover);
                cover.enabled = false; // gone now; Destroy only happens at the end of the frame
            }

            if (highlight.Covers[0] != null) Object.Destroy(highlight.Covers[0].gameObject);
            foreach (Material copy in highlight.Copies) Object.Destroy(copy);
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

            RemoveHighlight(renderer);
            if (s_Originals.TryGetValue(renderer, out Material[] original))
            {
                renderer.materials = original;
                s_Originals.Remove(renderer);
            }

            SmoothOutlineNormals.Detach(renderer);
        }
    }
}
