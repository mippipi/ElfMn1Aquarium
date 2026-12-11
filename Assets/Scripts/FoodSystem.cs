using System.Collections.Generic;
using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Food pellets dropped from the water surface. Fish query the nearest
    /// pellet and eat it on contact. Local space: tank center = origin.
    /// </summary>
    public class FoodSystem : MonoBehaviour
    {
        private class Pellet
        {
            public Transform Transform;
            public float SinkSpeed;
            public float Age;
        }

        private readonly List<Pellet> _pellets = new List<Pellet>();
        private Vector3 _tankSize;
        private Mesh _pelletMesh;
        private Material _pelletMaterial;
        private Transform _parent;

        public void Initialize(Transform parent, Vector3 tankSize)
        {
            _parent = parent;
            _tankSize = tankSize;

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _pelletMesh = sphere.GetComponent<MeshFilter>().sharedMesh;
            Object.Destroy(sphere);

            Shader shader = Shader.Find("Universal Render Pipeline/Lit")
                            ?? Shader.Find("Universal Render Pipeline/Unlit")
                            ?? Shader.Find("Sprites/Default");
            _pelletMaterial = new Material(shader);
            _pelletMaterial.SetColor("_BaseColor", new Color(0.55f, 0.38f, 0.18f));
        }

        /// <summary>Drop a pinch of food near the surface center.</summary>
        public void DropFood(int count = 14)
        {
            float top = _tankSize.y * 0.5f;
            float dropX = (Random.value - 0.5f) * _tankSize.x * 0.4f;
            float dropZ = (Random.value - 0.5f) * _tankSize.z * 0.4f;
            float pelletScale = _tankSize.x * 0.012f;

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("FoodPellet");
                go.transform.SetParent(_parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = _pelletMesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = _pelletMaterial;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                go.transform.localScale = Vector3.one * pelletScale * Random.Range(0.7f, 1.3f);
                go.transform.localPosition = new Vector3(
                    dropX + (Random.value - 0.5f) * _tankSize.x * 0.12f,
                    top - _tankSize.y * 0.04f - Random.value * _tankSize.y * 0.03f,
                    dropZ + (Random.value - 0.5f) * _tankSize.z * 0.12f);

                _pellets.Add(new Pellet
                {
                    Transform = go.transform,
                    SinkSpeed = _tankSize.y * Random.Range(0.03f, 0.06f),
                    Age = 0f,
                });
            }
        }

        public bool TryGetNearestPellet(Vector3 fromLocalPos, out Vector3 pelletLocalPos)
        {
            pelletLocalPos = Vector3.zero;
            float best = float.MaxValue;
            bool found = false;
            for (int i = 0; i < _pellets.Count; i++)
            {
                Vector3 p = _pellets[i].Transform.localPosition;
                float d = (p - fromLocalPos).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    pelletLocalPos = p;
                    found = true;
                }
            }
            return found;
        }

        public void EatPelletNear(Vector3 pelletLocalPos)
        {
            // Eat the closest pellet within a small tolerance (positions are
            // captured earlier in the same frame, so exact matching would
            // work, but tolerance is safer against update-order changes).
            float tolerance = _tankSize.x * 0.03f;
            int bestIndex = -1;
            float bestSqr = tolerance * tolerance;
            for (int i = 0; i < _pellets.Count; i++)
            {
                float d = (_pellets[i].Transform.localPosition - pelletLocalPos).sqrMagnitude;
                if (d < bestSqr)
                {
                    bestSqr = d;
                    bestIndex = i;
                }
            }
            if (bestIndex >= 0)
            {
                Object.Destroy(_pellets[bestIndex].Transform.gameObject);
                _pellets.RemoveAt(bestIndex);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float floorY = -_tankSize.y * 0.5f + _tankSize.y * 0.05f;
            for (int i = _pellets.Count - 1; i >= 0; i--)
            {
                Pellet pellet = _pellets[i];
                pellet.Age += dt;
                Vector3 pos = pellet.Transform.localPosition;
                // Sink slowly with a side-to-side flutter.
                pos.y -= pellet.SinkSpeed * dt;
                pos.x += Mathf.Sin(Time.time * 3f + i * 2.1f) * _tankSize.x * 0.01f * dt;
                pellet.Transform.localPosition = pos;

                if (pos.y <= floorY || pellet.Age > 25f)
                {
                    Object.Destroy(pellet.Transform.gameObject);
                    _pellets.RemoveAt(i);
                }
            }
        }
    }
}
