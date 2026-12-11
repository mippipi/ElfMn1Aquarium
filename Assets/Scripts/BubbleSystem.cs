using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// Rising air bubbles from an airstone, built with a code-configured
    /// ParticleSystem. Local space: tank center = origin.
    /// </summary>
    public static class BubbleSystem
    {
        public static void Build(Transform parent, Vector3 tankSize)
        {
            float bottom = -tankSize.y * 0.5f;

            // Airstone block the bubbles come from.
            var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stone.name = "Airstone";
            stone.transform.SetParent(parent, false);
            Object.Destroy(stone.GetComponent<Collider>());
            Shader lit = Shader.Find("Universal Render Pipeline/Lit")
                         ?? Shader.Find("Universal Render Pipeline/Unlit")
                         ?? Shader.Find("Sprites/Default");
            var stoneMat = new Material(lit);
            stoneMat.SetColor("_BaseColor", new Color(0.55f, 0.6f, 0.65f));
            stone.GetComponent<MeshRenderer>().sharedMaterial = stoneMat;
            stone.transform.localScale = new Vector3(tankSize.x * 0.16f, tankSize.y * 0.025f, tankSize.z * 0.08f);
            stone.transform.localPosition = new Vector3(tankSize.x * 0.32f, bottom + tankSize.y * 0.055f, -tankSize.z * 0.28f);

            var go = new GameObject("Bubbles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(tankSize.x * 0.32f, bottom + tankSize.y * 0.07f, -tankSize.z * 0.28f);

            var particles = go.AddComponent<ParticleSystem>();
            var main = particles.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = tankSize.y * 2.2f;          // seconds to reach the surface
            main.startSpeed = tankSize.y * 0.42f;
            main.startSize = new ParticleSystem.MinMaxCurve(tankSize.x * 0.006f, tankSize.x * 0.016f);
            main.startColor = new Color(0.85f, 0.95f, 1.0f, 0.55f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 300;

            var emission = particles.emission;
            emission.rateOverTime = 26f;

            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(tankSize.x * 0.14f, 0.001f, tankSize.z * 0.06f);

            // Wobble sideways while rising.
            var velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.x = new ParticleSystem.MinMaxCurve(-tankSize.x * 0.02f, tankSize.x * 0.02f);
            velocity.z = new ParticleSystem.MinMaxCurve(-tankSize.z * 0.02f, tankSize.z * 0.02f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader != null)
            {
                var mat = new Material(particleShader);
                mat.SetColor("_BaseColor", new Color(0.85f, 0.95f, 1.0f, 0.55f));
                if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // transparent
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                renderer.sharedMaterial = mat;
            }

            particles.Play();
        }
    }
}
