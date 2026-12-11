using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Slow solo swimmer (angelfish) following smooth waypoints,
    /// with gentle banking in turns. Local space: tank center = origin.
    /// </summary>
    public class AngelFish : MonoBehaviour
    {
        private Vector3 _tankSize;
        private Vector3 _target;
        private Vector3 _velocity;
        private float _cruiseSpeed;
        private float _phase;
        private float _roll;

        public FoodSystem Food;

        public void Initialize(Vector3 tankSize, float fishLength, Vector3 startPosition, float phase)
        {
            _tankSize = tankSize;
            _phase = phase;
            _cruiseSpeed = tankSize.x * 0.07f;
            transform.localPosition = startPosition;
            _velocity = new Vector3(_cruiseSpeed, 0f, 0f);
            PickNewTarget();

            Mesh mesh = FishFactory.CreateAngelMesh(fishLength);
            Material material = FishFactory.CreateFishMaterial(fishLength, wiggleFreq: 5f, wiggleAmp: 0.10f);
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private void PickNewTarget()
        {
            _target = new Vector3(
                (Random.value - 0.5f) * _tankSize.x * 0.62f,
                (Random.value - 0.5f) * _tankSize.y * 0.5f,
                (Random.value - 0.5f) * _tankSize.z * 0.55f);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            Vector3 pos = transform.localPosition;
            Vector3 goal = _target;
            float speedCap = _cruiseSpeed;

            // Drift toward food when pellets are around, but stay stately.
            if (Food != null && Food.TryGetNearestPellet(pos, out Vector3 pelletPos))
            {
                goal = pelletPos;
                speedCap = _cruiseSpeed * 1.7f;
                if (Vector3.Distance(pos, pelletPos) < _tankSize.x * 0.05f)
                {
                    Food.EatPelletNear(pelletPos);
                    PickNewTarget();
                }
            }
            else if (Vector3.Distance(pos, _target) < _tankSize.x * 0.08f)
            {
                PickNewTarget();
            }

            Vector3 desired = (goal - pos);
            if (desired.sqrMagnitude > 0.000001f)
                desired = desired.normalized * speedCap;

            // Smooth acceleration for a graceful glide.
            _velocity = Vector3.Lerp(_velocity, desired, 1f - Mathf.Exp(-1.2f * dt));

            // Subtle vertical bobbing.
            Vector3 bob = Vector3.up * Mathf.Sin(Time.time * 0.9f + _phase) * _tankSize.y * 0.004f;
            pos += _velocity * dt + bob * dt;

            Vector3 half = _tankSize * 0.5f;
            pos.x = Mathf.Clamp(pos.x, -half.x * 0.9f, half.x * 0.9f);
            pos.y = Mathf.Clamp(pos.y, -half.y * 0.8f, half.y * 0.88f);
            pos.z = Mathf.Clamp(pos.z, -half.z * 0.85f, half.z * 0.85f);
            transform.localPosition = pos;

            if (_velocity.sqrMagnitude > 0.000001f)
            {
                Vector3 forward = _velocity.normalized;
                // Bank into the turn: roll from lateral acceleration
                // (desired - velocity), smoothed to avoid jitter.
                Vector3 side = Vector3.Cross(Vector3.up, forward);
                float lateral = side.sqrMagnitude > 0.0001f
                    ? Vector3.Dot(desired - _velocity, side.normalized)
                    : 0f;
                float targetRoll = Mathf.Clamp(
                    lateral / Mathf.Max(_cruiseSpeed, 0.0001f) * 18f, -22f, 22f);
                _roll = Mathf.Lerp(_roll, targetRoll, 1f - Mathf.Exp(-2f * dt));
                Quaternion target = Quaternion.LookRotation(forward, Vector3.up)
                                  * Quaternion.Euler(0f, 0f, _roll);
                transform.localRotation = Quaternion.Slerp(
                    transform.localRotation, target, 1f - Mathf.Exp(-2.5f * dt));
            }
        }
    }
}
