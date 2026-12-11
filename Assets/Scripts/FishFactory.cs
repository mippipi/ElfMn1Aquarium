using System.Collections.Generic;
using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Builds simple procedural fish meshes (no external assets).
    /// Fish forward is +Z, up is +Y, tail is at -Z.
    /// Vertex colors carry the body pattern; the Aquarium/Fish shader
    /// adds the swimming wiggle.
    /// </summary>
    public static class FishFactory
    {
        /// <summary>Neon tetra: slim body, blue stripe on top, red rear belly.</summary>
        public static Mesh CreateTetraMesh(float length)
        {
            var builder = new MeshBuilder();
            float height = length * 0.32f;
            float width = length * 0.16f;

            AddSpindleBody(builder, length, height, width, (t, yNorm) =>
            {
                // t: 0 = tail end of body, 1 = head. yNorm: -1 bottom, +1 top.
                Color blue = new Color(0.1f, 0.55f, 1.0f);
                Color silver = new Color(0.85f, 0.9f, 0.95f);
                Color red = new Color(0.95f, 0.12f, 0.15f);
                if (yNorm > 0.25f)
                    return blue;
                if (t < 0.55f && yNorm < 0.25f)
                    return red;
                return silver;
            });

            // Tail fin (forked, two triangles) and a small dorsal fin.
            float tailZ = -length * 0.5f;
            float finLen = length * 0.28f;
            Color finColor = new Color(0.8f, 0.85f, 0.9f, 0.9f);
            builder.AddTriangle(
                new Vector3(0f, 0f, tailZ),
                new Vector3(0f, height * 0.55f, tailZ - finLen),
                new Vector3(0f, height * 0.08f, tailZ - finLen * 0.75f), finColor);
            builder.AddTriangle(
                new Vector3(0f, 0f, tailZ),
                new Vector3(0f, -height * 0.08f, tailZ - finLen * 0.75f),
                new Vector3(0f, -height * 0.55f, tailZ - finLen), finColor);
            builder.AddTriangle(
                new Vector3(0f, height * 0.42f, -length * 0.05f),
                new Vector3(0f, height * 0.75f, -length * 0.22f),
                new Vector3(0f, height * 0.40f, -length * 0.30f), finColor);

            return builder.ToMesh("NeonTetra");
        }

        /// <summary>Angelfish: tall disc body, vertical black stripes, long fins.</summary>
        public static Mesh CreateAngelMesh(float length)
        {
            var builder = new MeshBuilder();
            float height = length * 1.05f;
            float width = length * 0.14f;

            AddSpindleBody(builder, length, height, width, (t, yNorm) =>
            {
                Color silver = new Color(0.82f, 0.86f, 0.9f);
                Color black = new Color(0.08f, 0.08f, 0.1f);
                Color gold = new Color(0.95f, 0.8f, 0.45f);
                // Vertical stripes along the body.
                if (t > 0.78f) return black;                 // through the eye
                if (t > 0.45f && t < 0.58f) return black;    // mid stripe
                if (t > 0.12f && t < 0.24f) return black;    // rear stripe
                if (yNorm > 0.55f) return gold;              // golden back
                return silver;
            });

            Color finColor = new Color(0.75f, 0.8f, 0.85f);
            float tailZ = -length * 0.5f;
            // Long dorsal and anal fins sweeping back.
            builder.AddTriangle(
                new Vector3(0f, height * 0.35f, length * 0.15f),
                new Vector3(0f, height * 0.95f, -length * 0.55f),
                new Vector3(0f, height * 0.30f, -length * 0.35f), finColor);
            builder.AddTriangle(
                new Vector3(0f, -height * 0.35f, length * 0.15f),
                new Vector3(0f, -height * 0.30f, -length * 0.35f),
                new Vector3(0f, -height * 0.95f, -length * 0.55f), finColor);
            // Tail fin.
            builder.AddTriangle(
                new Vector3(0f, height * 0.18f, tailZ),
                new Vector3(0f, height * 0.42f, tailZ - length * 0.45f),
                new Vector3(0f, -height * 0.42f, tailZ - length * 0.45f), finColor);
            builder.AddTriangle(
                new Vector3(0f, height * 0.18f, tailZ),
                new Vector3(0f, -height * 0.42f, tailZ - length * 0.45f),
                new Vector3(0f, -height * 0.18f, tailZ), finColor);
            // Long ventral feelers.
            builder.AddTriangle(
                new Vector3(0f, -height * 0.42f, length * 0.22f),
                new Vector3(0f, -height * 1.15f, -length * 0.05f),
                new Vector3(0f, -height * 0.40f, length * 0.10f), finColor);

            return builder.ToMesh("Angelfish");
        }

        public static Material CreateFishMaterial(float bodyLength, float wiggleFreq, float wiggleAmp)
        {
            Shader shader = Shader.Find("Aquarium/Fish");
            if (shader == null)
            {
                Debug.LogError("[Aquarium] Shader 'Aquarium/Fish' not found. " +
                               "Make sure Assets/Resources/Shaders/Fish.shader is imported " +
                               "(Resources placement keeps it in standalone builds).");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            var mat = new Material(shader);
            if (mat.HasProperty("_BodyLength")) mat.SetFloat("_BodyLength", bodyLength);
            if (mat.HasProperty("_WiggleFreq")) mat.SetFloat("_WiggleFreq", wiggleFreq);
            if (mat.HasProperty("_WiggleAmp")) mat.SetFloat("_WiggleAmp", wiggleAmp);
            return mat;
        }

        /// <summary>
        /// Lathe-like spindle along Z. colorFunc(t, yNorm) with t=0 at tail,
        /// t=1 at head, yNorm=-1..1 across the body height.
        /// </summary>
        private static void AddSpindleBody(MeshBuilder builder, float length, float height,
            float width, System.Func<float, float, Color> colorFunc)
        {
            const int rings = 14;
            const int segments = 10;
            var ringStart = new int[rings + 1];

            for (int r = 0; r <= rings; r++)
            {
                float t = (float)r / rings;               // 0 tail -> 1 head
                float z = (t - 0.5f) * length;
                // Radius profile: pointed at both ends, widest slightly ahead of middle.
                float profile = Mathf.Sin(Mathf.Pow(t, 0.8f) * Mathf.PI);
                profile = Mathf.Max(profile, 0.02f);
                float ry = height * 0.5f * profile;
                float rx = width * 0.5f * profile;
                ringStart[r] = builder.VertexCount;
                for (int s = 0; s <= segments; s++)
                {
                    float a = (float)s / segments * Mathf.PI * 2f;
                    float x = Mathf.Cos(a) * rx;
                    float y = Mathf.Sin(a) * ry;
                    float yNorm = ry > 0.0001f ? y / (height * 0.5f) : 0f;
                    builder.AddVertex(new Vector3(x, y, z), colorFunc(t, yNorm));
                }
            }

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = ringStart[r] + s;
                    int b = ringStart[r] + s + 1;
                    int c = ringStart[r + 1] + s;
                    int d = ringStart[r + 1] + s + 1;
                    builder.AddTriangleIndices(a, c, b);
                    builder.AddTriangleIndices(b, c, d);
                }
            }
        }
    }

    /// <summary>Minimal mesh accumulator with vertex colors.</summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _vertices = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly List<int> _indices = new List<int>();

        public int VertexCount => _vertices.Count;

        public int AddVertex(Vector3 position, Color color)
        {
            return AddVertex(position, color, Vector2.zero);
        }

        public int AddVertex(Vector3 position, Color color, Vector2 uv)
        {
            _vertices.Add(position);
            _colors.Add(color);
            _uvs.Add(uv);
            return _vertices.Count - 1;
        }

        public void AddTriangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            int ia = AddVertex(a, color);
            int ib = AddVertex(b, color);
            int ic = AddVertex(c, color);
            AddTriangleIndices(ia, ib, ic);
        }

        public void AddTriangleIndices(int a, int b, int c)
        {
            _indices.Add(a);
            _indices.Add(b);
            _indices.Add(c);
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(_vertices);
            mesh.SetColors(_colors);
            mesh.SetUVs(0, _uvs);
            mesh.SetTriangles(_indices, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
