using System.Collections.Generic;
using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Boids flocking for the neon tetra school:
    /// separation / alignment / cohesion + tank-boundary steering + food attraction.
    /// All positions are local to the aquarium root (tank center = origin).
    /// </summary>
    public class TetraSchool : MonoBehaviour
    {
        private class Boid
        {
            public Transform Transform;
            public Vector3 Position; // cached local position (avoids Transform bridge calls in the O(N^2) loop)
            public Vector3 Velocity;
        }

        private readonly List<Boid> _boids = new List<Boid>();
        private Vector3 _tankSize;
        private float _minSpeed;
        private float _maxSpeed;
        private float _neighborRadius;
        private float _separationRadius;

        /// <summary>Food pellets the school is attracted to (local positions).</summary>
        public FoodSystem Food;

        public void Initialize(Transform parent, Vector3 tankSize, int count, float fishLength)
        {
            _tankSize = tankSize;
            _minSpeed = tankSize.x * 0.10f;
            _maxSpeed = tankSize.x * 0.30f;
            _neighborRadius = tankSize.x * 0.22f;
            _separationRadius = tankSize.x * 0.07f;

            Mesh mesh = FishFactory.CreateTetraMesh(fishLength);
            Material material = FishFactory.CreateFishMaterial(fishLength, wiggleFreq: 14f, wiggleAmp: 0.22f);

            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("NeonTetra" + i);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = false;

                go.transform.localPosition = RandomPointInTank(0.7f);
                Vector3 dir = Random.onUnitSphere;
                dir.y *= 0.3f;
                _boids.Add(new Boid
                {
                    Transform = go.transform,
                    Position = go.transform.localPosition,
                    Velocity = dir.normalized * (_minSpeed + _maxSpeed) * 0.5f,
                });
            }
        }

        private Vector3 RandomPointInTank(float fraction)
        {
            return new Vector3(
                (Random.value - 0.5f) * _tankSize.x * fraction,
                (Random.value - 0.5f) * _tankSize.y * fraction,
                (Random.value - 0.5f) * _tankSize.z * fraction);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 half = _tankSize * 0.5f;

            for (int i = 0; i < _boids.Count; i++)
            {
                Boid boid = _boids[i];
                Vector3 pos = boid.Position;

                Vector3 separation = Vector3.zero;
                Vector3 alignment = Vector3.zero;
                Vector3 cohesion = Vector3.zero;
                int neighbors = 0;

                for (int j = 0; j < _boids.Count; j++)
                {
                    if (i == j) continue;
                    Vector3 otherPos = _boids[j].Position;
                    Vector3 diff = pos - otherPos;
                    float dist = diff.magnitude;
                    if (dist > _neighborRadius || dist < 0.0001f) continue;
                    neighbors++;
                    alignment += _boids[j].Velocity;
                    cohesion += otherPos;
                    if (dist < _separationRadius)
                        separation += diff / (dist * dist);
                }

                Vector3 steer = Vector3.zero;
                if (neighbors > 0)
                {
                    alignment = (alignment / neighbors).normalized * _maxSpeed - boid.Velocity;
                    cohesion = ((cohesion / neighbors) - pos).normalized * _maxSpeed - boid.Velocity;
                    steer += separation.normalized * _maxSpeed * 1.4f;
                    steer += alignment * 0.8f;
                    steer += cohesion * 0.6f;
                }

                // Steer away from the glass (margin proportional to each axis,
                // since the tank depth is smaller than its width).
                steer += BoundarySteer(pos.x, half.x, _tankSize.x * 0.10f) * Vector3.right;
                steer += BoundarySteer(pos.y, half.y * 0.92f, _tankSize.y * 0.10f) * Vector3.up;
                steer += BoundarySteer(pos.z, half.z, _tankSize.z * 0.12f) * Vector3.forward;

                // Gentle wander so the school never freezes.
                float t = Time.time * 0.7f + i * 1.37f;
                steer += new Vector3(Mathf.Sin(t), Mathf.Sin(t * 1.3f) * 0.4f, Mathf.Cos(t * 0.9f))
                         * _maxSpeed * 0.25f;

                // Food attraction (stronger than flocking).
                float speedCap = _maxSpeed;
                if (Food != null && Food.TryGetNearestPellet(pos, out Vector3 pelletPos))
                {
                    Vector3 toFood = pelletPos - pos;
                    float dist = toFood.magnitude;
                    if (dist < _tankSize.x * 0.9f)
                    {
                        steer += toFood.normalized * _maxSpeed * 3.0f;
                        speedCap = _maxSpeed * 1.8f;
                        if (dist < _tankSize.x * 0.035f)
                            Food.EatPelletNear(pelletPos);
                    }
                }

                boid.Velocity += steer * dt;
                float speed = boid.Velocity.magnitude;
                if (speed > speedCap)
                    boid.Velocity = boid.Velocity / speed * speedCap;
                else if (speed < _minSpeed && speed > 0.0001f)
                    boid.Velocity = boid.Velocity / speed * _minSpeed;

                pos += boid.Velocity * dt;
                // Hard clamp inside the tank as a safety net.
                pos.x = Mathf.Clamp(pos.x, -half.x * 0.96f, half.x * 0.96f);
                pos.y = Mathf.Clamp(pos.y, -half.y * 0.88f, half.y * 0.94f);
                pos.z = Mathf.Clamp(pos.z, -half.z * 0.92f, half.z * 0.92f);
                boid.Position = pos;
                boid.Transform.localPosition = pos;

                if (boid.Velocity.sqrMagnitude > 0.000001f)
                {
                    Quaternion target = Quaternion.LookRotation(boid.Velocity.normalized, Vector3.up);
                    boid.Transform.localRotation = Quaternion.Slerp(
                        boid.Transform.localRotation, target, 1f - Mathf.Exp(-6f * dt));
                }
            }
        }

        private static float BoundarySteer(float value, float limit, float margin)
        {
            float inner = limit - margin;
            if (value > inner) return -(value - inner) / margin * 2.5f;
            if (value < -inner) return (-inner - value) / margin * 2.5f;
            return 0f;
        }
    }
}
