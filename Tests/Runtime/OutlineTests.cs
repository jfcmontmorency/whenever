using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace JFCartier.Whenever.Tests
{
    /// <summary>
    /// Smooth Outline Corners: putting the Hint Effect on with a Material Action gives the Renderer shared
    /// push directions, so the outline doesn't split open at hard edges (0.17.1).
    /// </summary>
    public class OutlineTests : WheneverTestBase
    {
        private Material HintEffect()
        {
            Shader shader = Shader.Find("Whenever/Hint Effect");
            if (shader == null) Assert.Ignore("The Demo sample (Hint Effect shader) isn't imported in this project.");
            return Track(new Material(shader));
        }

        private MeshRenderer Primitive(PrimitiveType type)
        {
            GameObject go = Track(GameObject.CreatePrimitive(type));
            Object.Destroy(go.GetComponent<Collider>());
            return go.GetComponent<MeshRenderer>();
        }

        private MaterialAction AddAction(Renderer renderer, MaterialAction.Mode mode, Material material = null)
        {
            var action = renderer.gameObject.AddComponent<MaterialAction>();
            action.targetRenderer = renderer;
            action.mode = mode;
            action.newMaterial = material;
            return action;
        }

        private static List<Vector4> Directions(MeshRenderer renderer)
        {
            Mesh stream = renderer.additionalVertexStreams;
            Assert.IsNotNull(stream, "no outline directions on the Renderer");
            Assert.AreEqual(renderer.GetComponent<MeshFilter>().sharedMesh.vertexCount, stream.vertexCount);

            var directions = new List<Vector4>();
            stream.GetUVs(7, directions);
            Assert.AreEqual(stream.vertexCount, directions.Count);
            return directions;
        }

        // Every vertex of a cube is a corner: they all go out diagonally, stretched so each face moves out by
        // the full width (x, y and z all +/- width).
        [Test]
        public void Cube_CornersShareOneDirection()
        {
            MeshRenderer cube = Primitive(PrimitiveType.Cube);
            AddAction(cube, MaterialAction.Mode.Add, HintEffect()).Execute();

            List<Vector4> directions = Directions(cube);
            Vector3[] positions = cube.GetComponent<MeshFilter>().sharedMesh.vertices;

            for (int i = 0; i < positions.Length; i++)
            {
                Vector3 push = (Vector3)directions[i] * directions[i].w;
                Vector3 expected = new Vector3(Mathf.Sign(positions[i].x), Mathf.Sign(positions[i].y), Mathf.Sign(positions[i].z));
                Assert.That(Vector3.Distance(push, expected), Is.LessThan(0.001f), $"vertex {i} at {positions[i]} pushed along {push}");
            }
        }

        // A cylinder's rim is a cap vertex and a side vertex at the same place: same direction for both.
        [Test]
        public void Cylinder_RimVerticesMoveTogether()
        {
            MeshRenderer cylinder = Primitive(PrimitiveType.Cylinder);
            AddAction(cylinder, MaterialAction.Mode.Add, HintEffect()).Execute();

            List<Vector4> directions = Directions(cylinder);
            Vector3[] positions = cylinder.GetComponent<MeshFilter>().sharedMesh.vertices;

            var seen = new Dictionary<Vector3, Vector4>();
            for (int i = 0; i < positions.Length; i++)
            {
                if (seen.TryGetValue(positions[i], out Vector4 first))
                {
                    Assert.That(Vector4.Distance(first, directions[i]), Is.LessThan(0.0001f), $"vertex {i} at {positions[i]} splits away");
                }
                else
                {
                    seen[positions[i]] = directions[i];
                }
            }
        }

        [Test]
        public void Restore_TakesTheDirectionsOff()
        {
            MeshRenderer cube = Primitive(PrimitiveType.Cube);
            AddAction(cube, MaterialAction.Mode.Add, HintEffect()).Execute();
            Assert.IsNotNull(cube.additionalVertexStreams);

            AddAction(cube, MaterialAction.Mode.RestoreOriginal).Execute();
            Assert.IsNull(cube.additionalVertexStreams);
        }

        [Test]
        public void OtherMaterials_GetNoDirections()
        {
            MeshRenderer cube = Primitive(PrimitiveType.Cube);
            var plain = Track(new Material(Shader.Find("Universal Render Pipeline/Unlit")));
            AddAction(cube, MaterialAction.Mode.Apply, plain).Execute();

            Assert.IsNull(cube.additionalVertexStreams);
        }

        [Test]
        public void SmoothOutlineCornersOff_GetsNoDirections()
        {
            MeshRenderer cube = Primitive(PrimitiveType.Cube);
            Material hint = HintEffect();
            hint.SetFloat("_SmoothOutline", 0f);
            AddAction(cube, MaterialAction.Mode.Add, hint).Execute();

            Assert.IsNull(cube.additionalVertexStreams);
        }
    }
}
