using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Procedurally builds the tank interior: sand bed, rocks, driftwood,
    /// plants, water surface and light shafts. Origin is the tank center;
    /// the bottom is at y = -tankSize.y / 2.
    /// </summary>
    public static class TankBuilder
    {
        public class Result
        {
            public Material LightShaftMaterial;
            public Material WaterSurfaceMaterial;
        }

        public static Result Build(Transform parent, Vector3 tankSize, int randomSeed)
        {
            var rng = new System.Random(randomSeed);
            var result = new Result();
            float bottom = -tankSize.y * 0.5f;
            float top = tankSize.y * 0.5f;

            BuildSand(parent, tankSize, bottom, rng);
            BuildRocks(parent, tankSize, bottom, rng);
            BuildDriftwood(parent, tankSize, bottom, rng);
            BuildPlants(parent, tankSize, bottom, rng);
            result.WaterSurfaceMaterial = BuildWaterSurface(parent, tankSize, top);
            result.LightShaftMaterial = BuildLightShafts(parent, tankSize, bottom, top, rng);
            BuildFrame(parent, tankSize);
            return result;
        }

        private static Material LitMaterial(Color color, float smoothness = 0.2f)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Sprites/Default");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        private static GameObject AddMeshObject(Transform parent, string name, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go;
        }

        private static void BuildSand(Transform parent, Vector3 size, float bottom, System.Random rng)
        {
            const int resX = 24;
            const int resZ = 16;
            var builder = new MeshBuilder();
            var indices = new int[resX + 1, resZ + 1];
            float phaseA = (float)rng.NextDouble() * 10f;
            float phaseB = (float)rng.NextDouble() * 10f;

            for (int x = 0; x <= resX; x++)
            {
                for (int z = 0; z <= resZ; z++)
                {
                    float u = (float)x / resX;
                    float v = (float)z / resZ;
                    float px = (u - 0.5f) * size.x;
                    float pz = (v - 0.5f) * size.z;
                    float h = Mathf.Sin(u * 9f + phaseA) * 0.004f
                            + Mathf.Cos(v * 7f + phaseB) * 0.004f
                            + Mathf.Sin((u + v) * 17f) * 0.0015f;
                    // Rise slightly toward the back wall.
                    h += (0.5f - v) * size.y * 0.03f;
                    float shade = 0.85f + 0.15f * Mathf.Sin(u * 40f + v * 31f);
                    var color = new Color(0.76f * shade, 0.68f * shade, 0.5f * shade);
                    indices[x, z] = builder.AddVertex(
                        new Vector3(px, bottom + size.y * 0.04f + h, pz), color, new Vector2(u, v));
                }
            }
            for (int x = 0; x < resX; x++)
            {
                for (int z = 0; z < resZ; z++)
                {
                    builder.AddTriangleIndices(indices[x, z], indices[x, z + 1], indices[x + 1, z]);
                    builder.AddTriangleIndices(indices[x + 1, z], indices[x, z + 1], indices[x + 1, z + 1]);
                }
            }

            // Vertex colors need a shader that reads them; reuse the plant
            // shader with zero sway for a simple lit look.
            Shader plantShader = Shader.Find("Aquarium/Plant");
            Material mat;
            if (plantShader != null)
            {
                mat = new Material(plantShader);
                mat.SetFloat("_SwayAmp", 0f);
            }
            else
            {
                mat = LitMaterial(new Color(0.76f, 0.68f, 0.5f));
            }
            AddMeshObject(parent, "SandBed", builder.ToMesh("SandBed"), mat);
        }

        private static Mesh DeformedSphere(float radius, System.Random rng, float roughness)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh source = sphere.GetComponent<MeshFilter>().sharedMesh;
            var vertices = source.vertices;
            var colors = new Color[vertices.Length];
            float seed = (float)rng.NextDouble() * 100f;
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 v = vertices[i];
                float n = Mathf.PerlinNoise(v.x * 3f + seed, v.y * 3f + v.z * 2f + seed);
                float scale = 1f + (n - 0.5f) * roughness;
                vertices[i] = v * radius * 2f * scale;
                float shade = 0.7f + 0.3f * n;
                colors[i] = new Color(0.42f * shade, 0.44f * shade, 0.47f * shade);
            }
            var mesh = new Mesh { name = "Rock" };
            mesh.vertices = vertices;
            mesh.triangles = source.triangles;
            mesh.uv = source.uv;
            mesh.colors = colors;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            Object.Destroy(sphere);
            return mesh;
        }

        private static void BuildRocks(Transform parent, Vector3 size, float bottom, System.Random rng)
        {
            Shader plantShader = Shader.Find("Aquarium/Plant");
            Material mat;
            if (plantShader != null)
            {
                mat = new Material(plantShader);
                mat.SetFloat("_SwayAmp", 0f);
            }
            else
            {
                mat = LitMaterial(new Color(0.42f, 0.44f, 0.47f));
            }

            int count = 7;
            for (int i = 0; i < count; i++)
            {
                float radius = size.x * (0.05f + (float)rng.NextDouble() * 0.07f);
                Mesh mesh = DeformedSphere(radius, rng, 0.55f);
                GameObject rock = AddMeshObject(parent, "Rock" + i, mesh, mat);
                float px = ((float)rng.NextDouble() - 0.5f) * size.x * 0.8f;
                float pz = ((float)rng.NextDouble() - 0.5f) * size.z * 0.7f;
                rock.transform.localPosition = new Vector3(px, bottom + size.y * 0.04f + radius * 0.35f, pz);
                rock.transform.localRotation = Quaternion.Euler(
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f,
                    (float)rng.NextDouble() * 360f);
                rock.transform.localScale = new Vector3(1f, 0.65f + (float)rng.NextDouble() * 0.4f, 1f);
            }
        }

        private static void BuildDriftwood(Transform parent, Vector3 size, float bottom, System.Random rng)
        {
            Material mat = LitMaterial(new Color(0.32f, 0.22f, 0.14f), 0.05f);
            var root = new GameObject("Driftwood");
            root.transform.SetParent(parent, false);
            root.transform.localPosition = new Vector3(-size.x * 0.18f, bottom + size.y * 0.05f, -size.z * 0.1f);

            // A few tapered cylinders chained into a gnarled branch.
            Vector3 pos = Vector3.zero;
            Quaternion rot = Quaternion.Euler(0f, 25f, 68f);
            float segmentLength = size.y * 0.16f;
            for (int i = 0; i < 5; i++)
            {
                var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = "DriftwoodSeg" + i;
                seg.transform.SetParent(root.transform, false);
                Object.Destroy(seg.GetComponent<Collider>());
                seg.GetComponent<MeshRenderer>().sharedMaterial = mat;
                float r = size.x * 0.028f * (1f - i * 0.14f);
                seg.transform.localScale = new Vector3(r * 2f, segmentLength * 0.55f, r * 2f);
                Vector3 dir = rot * Vector3.up;
                seg.transform.localPosition = pos + dir * segmentLength * 0.5f;
                seg.transform.localRotation = rot;
                pos += dir * segmentLength;
                rot *= Quaternion.Euler((float)rng.NextDouble() * 24f - 12f,
                                        (float)rng.NextDouble() * 40f - 20f,
                                        (float)rng.NextDouble() * 24f - 12f);
            }
            // One side branch.
            var branch = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            branch.name = "DriftwoodBranch";
            branch.transform.SetParent(root.transform, false);
            Object.Destroy(branch.GetComponent<Collider>());
            branch.GetComponent<MeshRenderer>().sharedMaterial = mat;
            branch.transform.localScale = new Vector3(size.x * 0.03f, size.y * 0.11f, size.x * 0.03f);
            branch.transform.localPosition = new Vector3(size.x * 0.05f, size.y * 0.16f, 0f);
            branch.transform.localRotation = Quaternion.Euler(15f, 0f, -42f);
        }

        private static void BuildPlants(Transform parent, Vector3 size, float bottom, System.Random rng)
        {
            Shader plantShader = Shader.Find("Aquarium/Plant");
            Material mat = plantShader != null
                ? new Material(plantShader)
                : LitMaterial(new Color(0.15f, 0.5f, 0.22f));
            if (mat.HasProperty("_SwayAmp")) mat.SetFloat("_SwayAmp", size.x * 0.05f);
            if (mat.HasProperty("_SwayFreq")) mat.SetFloat("_SwayFreq", 1.1f);

            // Clusters along the back and sides.
            var clusterPositions = new[]
            {
                new Vector2(-0.40f, -0.32f), new Vector2(-0.28f, -0.38f),
                new Vector2(0.34f, -0.36f),  new Vector2(0.44f, -0.20f),
                new Vector2(-0.45f, 0.05f),  new Vector2(0.12f, -0.40f),
                new Vector2(-0.05f, -0.42f),
            };

            int clusterIndex = 0;
            foreach (Vector2 cp in clusterPositions)
            {
                var builder = new MeshBuilder();
                int blades = 9 + rng.Next(6);
                for (int b = 0; b < blades; b++)
                {
                    float bx = ((float)rng.NextDouble() - 0.5f) * size.x * 0.07f;
                    float bz = ((float)rng.NextDouble() - 0.5f) * size.z * 0.10f;
                    float bladeHeight = size.y * (0.35f + (float)rng.NextDouble() * 0.45f);
                    float bladeWidth = size.x * 0.012f;
                    float lean = ((float)rng.NextDouble() - 0.5f) * size.x * 0.06f;
                    float hue = 0.75f + (float)rng.NextDouble() * 0.5f;
                    var baseColor = new Color(0.10f * hue, 0.42f * hue, 0.18f * hue);
                    var tipColor = new Color(0.25f * hue, 0.65f * hue, 0.28f * hue);

                    const int segs = 5;
                    int prevLeft = -1, prevRight = -1;
                    for (int s = 0; s <= segs; s++)
                    {
                        float t = (float)s / segs;
                        float y = t * bladeHeight;
                        float xOff = lean * t * t;
                        float w = bladeWidth * (1f - t * 0.8f);
                        Color c = Color.Lerp(baseColor, tipColor, t);
                        int left = builder.AddVertex(
                            new Vector3(bx + xOff - w, y, bz), c, new Vector2(0f, t));
                        int right = builder.AddVertex(
                            new Vector3(bx + xOff + w, y, bz), c, new Vector2(1f, t));
                        if (prevLeft >= 0)
                        {
                            builder.AddTriangleIndices(prevLeft, left, prevRight);
                            builder.AddTriangleIndices(prevRight, left, right);
                        }
                        prevLeft = left;
                        prevRight = right;
                    }
                }
                GameObject cluster = AddMeshObject(parent, "PlantCluster" + clusterIndex++,
                    builder.ToMesh("PlantCluster"), mat);
                cluster.transform.localPosition = new Vector3(
                    cp.x * size.x, bottom + size.y * 0.04f, cp.y * size.z);
                cluster.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
            }
        }

        private static Material BuildWaterSurface(Transform parent, Vector3 size, float top)
        {
            Shader shader = Shader.Find("Aquarium/WaterSurface");
            Material mat = shader != null
                ? new Material(shader)
                : LitMaterial(new Color(0.35f, 0.65f, 0.85f, 0.35f), 0.9f);

            var builder = new MeshBuilder();
            const int res = 12;
            var indices = new int[res + 1, res + 1];
            for (int x = 0; x <= res; x++)
            {
                for (int z = 0; z <= res; z++)
                {
                    float u = (float)x / res;
                    float v = (float)z / res;
                    indices[x, z] = builder.AddVertex(
                        new Vector3((u - 0.5f) * size.x, 0f, (v - 0.5f) * size.z),
                        Color.white, new Vector2(u, v));
                }
            }
            for (int x = 0; x < res; x++)
            {
                for (int z = 0; z < res; z++)
                {
                    builder.AddTriangleIndices(indices[x, z], indices[x, z + 1], indices[x + 1, z]);
                    builder.AddTriangleIndices(indices[x + 1, z], indices[x, z + 1], indices[x + 1, z + 1]);
                }
            }
            GameObject surface = AddMeshObject(parent, "WaterSurface", builder.ToMesh("WaterSurface"), mat);
            surface.transform.localPosition = new Vector3(0f, top - size.y * 0.02f, 0f);
            return mat;
        }

        private static Material BuildLightShafts(Transform parent, Vector3 size, float bottom,
            float top, System.Random rng)
        {
            Shader shader = Shader.Find("Aquarium/LightShaft");
            if (shader == null) return null;
            var mat = new Material(shader);

            for (int i = 0; i < 4; i++)
            {
                var builder = new MeshBuilder();
                float w = size.x * (0.10f + (float)rng.NextDouble() * 0.08f);
                float h = top - bottom;
                // Quad: uv.y = 1 at top, 0 at bottom.
                int bl = builder.AddVertex(new Vector3(-w, 0f, 0f), Color.white, new Vector2(0f, 0f));
                int br = builder.AddVertex(new Vector3(w, 0f, 0f), Color.white, new Vector2(1f, 0f));
                int tl = builder.AddVertex(new Vector3(-w * 0.45f, h, 0f), Color.white, new Vector2(0f, 1f));
                int tr = builder.AddVertex(new Vector3(w * 0.45f, h, 0f), Color.white, new Vector2(1f, 1f));
                builder.AddTriangleIndices(bl, tl, br);
                builder.AddTriangleIndices(br, tl, tr);

                GameObject shaft = AddMeshObject(parent, "LightShaft" + i, builder.ToMesh("LightShaft"), mat);
                shaft.transform.localPosition = new Vector3(
                    ((float)rng.NextDouble() - 0.5f) * size.x * 0.7f,
                    bottom,
                    ((float)rng.NextDouble() - 0.5f) * size.z * 0.5f);
                shaft.transform.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 6f);
            }
            return mat;
        }

        private static void BuildFrame(Transform parent, Vector3 size)
        {
            // Thin dark frame along the tank edges so the box reads as an aquarium.
            Material mat = LitMaterial(new Color(0.08f, 0.09f, 0.11f), 0.4f);
            float t = Mathf.Min(size.x, size.y) * 0.02f;
            var root = new GameObject("TankFrame");
            root.transform.SetParent(parent, false);

            void Bar(Vector3 pos, Vector3 scale)
            {
                var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bar.transform.SetParent(root.transform, false);
                Object.Destroy(bar.GetComponent<Collider>());
                bar.GetComponent<MeshRenderer>().sharedMaterial = mat;
                bar.transform.localPosition = pos;
                bar.transform.localScale = scale;
            }

            float hx = size.x * 0.5f, hy = size.y * 0.5f, hz = size.z * 0.5f;
            // Vertical corner bars.
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Bar(new Vector3(sx * hx, 0f, sz * hz), new Vector3(t, size.y, t));
            // Top and bottom rims.
            foreach (float sy in new[] { -1f, 1f })
            {
                Bar(new Vector3(0f, sy * hy, hz), new Vector3(size.x + t, t, t));
                Bar(new Vector3(0f, sy * hy, -hz), new Vector3(size.x + t, t, t));
                Bar(new Vector3(hx, sy * hy, 0f), new Vector3(t, t, size.z + t));
                Bar(new Vector3(-hx, sy * hy, 0f), new Vector3(t, t, size.z + t));
            }
        }
    }
}
