using UnityEngine;

namespace ElfMn1Aquarium
{
    /// <summary>
    /// ELF-MN1 desktop aquarium. Attach this to an empty GameObject in a scene
    /// that already contains the PortraitSRDisplayManager prefab from the
    /// Spatial Reality Display Unity Plugin. Everything (tank, fish, plants,
    /// bubbles, light, sound) is generated procedurally at runtime.
    ///
    /// Controls: Space = feed, N = day/night, M = mute.
    /// </summary>
    public class AquariumBootstrap : MonoBehaviour
    {
        [Header("Tank (meters). Adjust to match the SRDisplayBox in your scene.")]
        [Tooltip("Width x Height x Depth of the aquarium box. Origin is the tank center.")]
        public Vector3 tankSize = new Vector3(0.30f, 0.35f, 0.20f);

        [Header("Fish")]
        public int tetraCount = 25;
        public int angelCount = 3;

        [Header("Audio")]
        [Tooltip("Drag Assets/Audio/aquarium_ambient.wav here.")]
        public AudioClip ambientClip;
        [Range(0f, 1f)] public float ambientVolume = 0.5f;

        [Header("Misc")]
        public int randomSeed = 20261211;
        public bool startAtNight = false;

        private FoodSystem _food;
        private Light _sunLight;
        private AudioSource _audioSource;
        private Material _lightShaftMaterial;
        private Material _waterSurfaceMaterial;
        private bool _isNight;
        private float _dayNightBlend; // 0 = day, 1 = night

        private void Awake()
        {
            Random.InitState(randomSeed);
            BuildScene();
            _isNight = startAtNight;
            _dayNightBlend = _isNight ? 1f : 0f;
            ApplyDayNight(_dayNightBlend);

            // Check GitHub Releases for a newer version (silent on failure).
            gameObject.AddComponent<AutoUpdater>();
        }

        private void BuildScene()
        {
            var root = new GameObject("AquariumRoot");
            root.transform.SetParent(transform, false);

            // Lighting: one directional "sun" through the water + soft ambient.
            var lightGo = new GameObject("AquariumLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localRotation = Quaternion.Euler(55f, -20f, 0f);
            _sunLight = lightGo.AddComponent<Light>();
            _sunLight.type = LightType.Directional;
            _sunLight.shadows = LightShadows.None;

            TankBuilder.Result tank = TankBuilder.Build(root.transform, tankSize, randomSeed);
            _lightShaftMaterial = tank.LightShaftMaterial;
            _waterSurfaceMaterial = tank.WaterSurfaceMaterial;

            BubbleSystem.Build(root.transform, tankSize);

            var foodGo = new GameObject("FoodSystem");
            foodGo.transform.SetParent(root.transform, false);
            _food = foodGo.AddComponent<FoodSystem>();
            _food.Initialize(root.transform, tankSize);

            float tetraLength = tankSize.x * 0.09f;
            var schoolGo = new GameObject("TetraSchool");
            schoolGo.transform.SetParent(root.transform, false);
            var school = schoolGo.AddComponent<TetraSchool>();
            school.Food = _food;
            school.Initialize(root.transform, tankSize, tetraCount, tetraLength);

            float angelLength = tankSize.x * 0.20f;
            for (int i = 0; i < angelCount; i++)
            {
                var angelGo = new GameObject("Angelfish" + i);
                angelGo.transform.SetParent(root.transform, false);
                var angel = angelGo.AddComponent<AngelFish>();
                angel.Food = _food;
                Vector3 start = new Vector3(
                    (i - (angelCount - 1) * 0.5f) * tankSize.x * 0.22f,
                    (Random.value - 0.5f) * tankSize.y * 0.3f,
                    (Random.value - 0.5f) * tankSize.z * 0.3f);
                angel.Initialize(tankSize, angelLength, start, i * 2.1f);
            }

            // Ambient sound (looping generated water/bubble noise).
            _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.loop = true;
            _audioSource.playOnAwake = false;
            _audioSource.volume = ambientVolume;
            if (ambientClip != null)
            {
                _audioSource.clip = ambientClip;
                _audioSource.Play();
            }
            else
            {
                Debug.LogWarning("[Aquarium] ambientClip is not assigned. " +
                                 "Drag Assets/Audio/aquarium_ambient.wav onto the AquariumBootstrap component.");
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
                _food.DropFood();
            if (Input.GetKeyDown(KeyCode.N))
                _isNight = !_isNight;
            if (Input.GetKeyDown(KeyCode.M) && _audioSource != null)
                _audioSource.mute = !_audioSource.mute;

            float target = _isNight ? 1f : 0f;
            if (!Mathf.Approximately(_dayNightBlend, target))
            {
                _dayNightBlend = Mathf.MoveTowards(_dayNightBlend, target, Time.deltaTime * 0.6f);
                ApplyDayNight(_dayNightBlend);
            }
        }

        private void ApplyDayNight(float nightBlend)
        {
            if (_sunLight != null)
            {
                _sunLight.color = Color.Lerp(
                    new Color(1.0f, 0.98f, 0.92f),   // daylight
                    new Color(0.25f, 0.45f, 0.95f),  // blue night light
                    nightBlend);
                _sunLight.intensity = Mathf.Lerp(1.6f, 0.55f, nightBlend);
            }
            RenderSettings.ambientLight = Color.Lerp(
                new Color(0.45f, 0.55f, 0.60f),
                new Color(0.06f, 0.10f, 0.22f),
                nightBlend);

            if (_lightShaftMaterial != null && _lightShaftMaterial.HasProperty("_Intensity"))
                _lightShaftMaterial.SetFloat("_Intensity", Mathf.Lerp(1f, 0.25f, nightBlend));

            if (_waterSurfaceMaterial != null && _waterSurfaceMaterial.HasProperty("_Color"))
            {
                _waterSurfaceMaterial.SetColor("_Color", Color.Lerp(
                    new Color(0.35f, 0.65f, 0.85f, 0.35f),
                    new Color(0.08f, 0.20f, 0.45f, 0.45f),
                    nightBlend));
            }
        }
    }
}
