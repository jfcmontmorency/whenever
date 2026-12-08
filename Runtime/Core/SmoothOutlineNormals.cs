using System.Collections.Generic;
using UnityEngine;

namespace JFCartier.Whenever
{
    /// <summary>
    /// Gives an outline shader a direction to push each vertex in that has no gaps at hard edges.
    ///
    /// An outline made by pushing the mesh out along its normals splits open wherever the mesh has a hard
    /// edge: a cube corner or a cylinder rim is several vertices at the same place, each with its own normal
    /// (one per face), so they move apart and leave holes. Here every vertex at the same place gets the same
    /// direction - the average of the faces meeting there - stretched so that each of those faces still
    /// moves out by the full width (a cube corner goes out by the width along all three axes).
    ///
    /// The directions go in UV channel 7 (xyz = direction in object space, w = stretch), through the
    /// Renderer's additionalVertexStreams: the mesh itself is left untouched. Only for a material whose shader
    /// has a "_SmoothOutline" property turned on (Whenever's Hint Effect), on a MeshRenderer whose mesh is
    /// readable (Read/Write in its import settings); otherwise the shader keeps the plain normals.
    /// </summary>
    internal static class SmoothOutlineNormals
    {
        private const string Property = "_SmoothOutline";
        private const int Channel = 7;

        // Pushing a face out by the full width at a very sharp edge would need a huge spike - capped.
        private const float MaxStretch = 2f;

        // One set of directions per mesh, shared by every Renderer that uses it.
        private static readonly Dictionary<Mesh, Mesh> s_Streams = new Dictionary<Mesh, Mesh>();

        // What each Renderer had in additionalVertexStreams before we put ours there.
        private static readonly Dictionary<Renderer, Mesh> s_Previous = new Dictionary<Renderer, Mesh>();

        private static readonly HashSet<Mesh> s_WarnedUnreadable = new HashSet<Mesh>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            foreach (Mesh stream in s_Streams.Values)
            {
                if (stream != null) Object.Destroy(stream);
            }

            s_Streams.Clear();
            s_Previous.Clear();
            s_WarnedUnreadable.Clear();
        }

        public static bool Wants(Material material)
        {
            return material != null && material.HasProperty(Property) && material.GetFloat(Property) > 0.5f;
        }

        /// <summary>Puts the directions on the Renderer if it can take them (and doesn't have them yet).</summary>
        public static void Attach(Renderer renderer)
        {
            if (!(renderer is MeshRenderer meshRenderer) || s_Previous.ContainsKey(renderer)) return;
            if (meshRenderer.isPartOfStaticBatch) return;

            MeshFilter filter = renderer.GetComponent<MeshFilter>();
            Mesh mesh = filter != null ? filter.sharedMesh : null;
            if (mesh == null) return;

            Mesh stream = StreamFor(mesh);
            if (stream == null) return;

            s_Previous[renderer] = meshRenderer.additionalVertexStreams;
            meshRenderer.additionalVertexStreams = stream;
        }

        /// <summary>Puts back what the Renderer had before Attach.</summary>
        public static void Detach(Renderer renderer)
        {
            if (ReferenceEquals(renderer, null) || !s_Previous.TryGetValue(renderer, out Mesh previous)) return;

            s_Previous.Remove(renderer);
            if (renderer is MeshRenderer meshRenderer && meshRenderer != null)
            {
                meshRenderer.additionalVertexStreams = previous;
            }
        }

        private static Mesh StreamFor(Mesh mesh)
        {
            if (s_Streams.TryGetValue(mesh, out Mesh stream) && stream != null) return stream;

            if (!mesh.isReadable)
            {
                if (s_WarnedUnreadable.Add(mesh))
                {
                    Debug.LogWarning($"Whenever: the outline on '{mesh.name}' may show gaps at hard edges - " +
                                     "turn on Read/Write in its model's import settings to close them.");
                }

                return null;
            }

            stream = Build(mesh);
            s_Streams[mesh] = stream;
            return stream;
        }

        private static Mesh Build(Mesh mesh)
        {
            Vector3[] positions = mesh.vertices;
            Vector3[] normals = mesh.normals;
            int count = positions.Length;
            if (normals.Length != count) return null;

            // The distinct face normals meeting at each place. A vertex repeated with the same normal (a UV
            // seam) is counted once, so it doesn't pull the average its way.
            var facesAt = new Dictionary<Vector3, List<Vector3>>();
            for (int i = 0; i < count; i++)
            {
                if (!facesAt.TryGetValue(positions[i], out List<Vector3> faces))
                {
                    faces = new List<Vector3>(3);
                    facesAt[positions[i]] = faces;
                }

                Vector3 n = normals[i].normalized;
                if (n == Vector3.zero) continue;

                bool known = false;
                for (int f = 0; f < faces.Count && !known; f++) known = Vector3.Dot(faces[f], n) > 0.999f;
                if (!known) faces.Add(n);
            }

            var directions = new Dictionary<Vector3, Vector4>(facesAt.Count);
            foreach (KeyValuePair<Vector3, List<Vector3>> place in facesAt)
            {
                directions[place.Key] = Direction(place.Value);
            }

            var smoothed = new List<Vector4>(count);
            for (int i = 0; i < count; i++)
            {
                Vector4 d = directions[positions[i]];
                // Faces cancelling out (a two-sided sheet): no shared direction, keep this vertex's own.
                if (d.w <= 0f) d = new Vector4(normals[i].x, normals[i].y, normals[i].z, 1f);
                smoothed.Add(d);
            }

            var stream = new Mesh { name = mesh.name + " (Whenever Outline)" };
            stream.indexFormat = mesh.indexFormat;
            stream.vertices = positions;
            stream.SetUVs(Channel, smoothed);
            return stream;
        }

        private static Vector4 Direction(List<Vector3> faces)
        {
            if (faces.Count == 0) return Vector4.zero;

            Vector3 sum = Vector3.zero;
            foreach (Vector3 n in faces) sum += n;
            if (sum.sqrMagnitude < 1e-8f) return Vector4.zero;

            Vector3 direction = sum.normalized;

            // Moving out by w along the direction moves a face out by w * cos(angle to its normal): stretch
            // so the face that gets the least still gets the full width.
            float least = 1f;
            foreach (Vector3 n in faces) least = Mathf.Min(least, Vector3.Dot(direction, n));
            float stretch = least > 1f / MaxStretch ? 1f / least : MaxStretch;

            return new Vector4(direction.x, direction.y, direction.z, stretch);
        }
    }
}
