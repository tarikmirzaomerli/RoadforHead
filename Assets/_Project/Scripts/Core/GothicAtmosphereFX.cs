using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Screen-wide, biome-reactive Blasphemous-style Gothic Atmospheric Particle Controller.
    /// Attaches to Main Camera and emits 3 subtle world-space ambient layers across the viewport:
    /// 1. Drifting Cathedral Ash & Dust Motes (midground)
    /// 2. Rising Sacred Incense Embers (additive warm glint)
    /// 3. Subtle Low-Ground Cathedral Mist Wisps (depth haze, never darkens or obscures gameplay)
    /// </summary>
    public class GothicAtmosphereFX : MonoBehaviour
    {
        public enum AtmosphereBiome
        {
            Courtyard,
            SunkenPlains,
            CrackedCrypt,
            ClockworkBelfry,
            CitadelEclipse
        }

        [Header("Intensity Multipliers")]
        [Range(0.2f, 2f)] public float masterIntensity = 1.0f;

        private ParticleSystem _ashPs;
        private ParticleSystem _emberPs;
        private ParticleSystem _mistPs;
        private ParticleSystem _fgAshPs;
        private ParticleSystem _rainPs;

        private Material _alphaMat;
        private Material _additiveMat;
        private Material _mistMat;
        private Material _rainMat;
        private Texture2D _moteTex;
        private Texture2D _mistTex;
        private Texture2D _rainTex;

        private AtmosphereBiome _currentBiome = AtmosphereBiome.Courtyard;
        private Color _curAshColor;
        private Color _curEmberColor;
        private Color _curMistColor;
        private float _curWindX;
        private float _curEmberRate;

        private void Awake()
        {
            BuildMaterials();
            BuildParticleLayers();
            ApplyBiomeTarget(DetectBiome(transform.position), instant: true);
        }

        private void OnDestroy()
        {
            if (_moteTex != null) Destroy(_moteTex);
            if (_mistTex != null) Destroy(_mistTex);
            if (_rainTex != null) Destroy(_rainTex);
            if (_alphaMat != null) Destroy(_alphaMat);
            if (_additiveMat != null) Destroy(_additiveMat);
            if (_mistMat != null) Destroy(_mistMat);
            if (_rainMat != null) Destroy(_rainMat);
        }

        private void LateUpdate()
        {
            AtmosphereBiome targetBiome = DetectBiome(transform.position);
            ApplyBiomeTarget(targetBiome, instant: false);
        }

        private static AtmosphereBiome DetectBiome(Vector3 camPos)
        {
            float x = camPos.x;
            float y = camPos.y;
            if (x < 78.5f) return AtmosphereBiome.Courtyard;
            if (x >= 252.0f && x < 285.0f && y < 3.0f) return AtmosphereBiome.CrackedCrypt;
            if (x >= 146.0f && x < 183.0f) return AtmosphereBiome.CrackedCrypt;
            if (x < 320.5f) return AtmosphereBiome.SunkenPlains;
            if (x < 570.5f) return AtmosphereBiome.ClockworkBelfry;
            return AtmosphereBiome.CitadelEclipse;
        }

        private void BuildMaterials()
        {
            // Soft glowing circular mote (32x32 radial falloff)
            _moteTex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            _moteTex.filterMode = FilterMode.Bilinear;
            _moteTex.wrapMode = TextureWrapMode.Clamp;
            for (int py = 0; py < 32; py++)
            {
                for (int px = 0; px < 32; px++)
                {
                    float dx = (px - 15.5f) / 14.5f;
                    float dy = (py - 15.5f) / 14.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a;
                    _moteTex.SetPixel(px, py, new Color(1f, 1f, 1f, a));
                }
            }
            _moteTex.Apply();

            // Ultra-soft feathered gothic mist wisp (64x32)
            _mistTex = new Texture2D(64, 32, TextureFormat.RGBA32, false);
            _mistTex.filterMode = FilterMode.Bilinear;
            _mistTex.wrapMode = TextureWrapMode.Clamp;
            for (int py = 0; py < 32; py++)
            {
                for (int px = 0; px < 64; px++)
                {
                    float dx = (px - 31.5f) / 29.5f;
                    float dy = (py - 15.5f) / 14.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a * a * (3f - 2f * a);
                    _mistTex.SetPixel(px, py, new Color(1f, 1f, 1f, a));
                }
            }
            _mistTex.Apply();

            // CRITICAL: Always use URP 2D Sprite-Unlit-Default / Sprites/Default so URP NEVER renders opaque particle quads!
            Shader spriteUnlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (spriteUnlit == null) spriteUnlit = Shader.Find("Sprites/Default");

            _alphaMat = new Material(spriteUnlit);
            _alphaMat.mainTexture = _moteTex;

            _additiveMat = new Material(spriteUnlit);
            _additiveMat.mainTexture = _moteTex;

            _mistMat = new Material(spriteUnlit);
            _mistMat.mainTexture = _mistTex;

            // Fine diagonal REPLACED cinematic rain-needle texture (2x32, crisp thin droplet!)
            _rainTex = new Texture2D(2, 32, TextureFormat.RGBA32, false);
            _rainTex.filterMode = FilterMode.Bilinear;
            _rainTex.wrapMode = TextureWrapMode.Clamp;
            for (int py = 0; py < 32; py++)
            {
                float fy = Mathf.Sin((py / 31f) * Mathf.PI);
                for (int px = 0; px < 2; px++)
                {
                    _rainTex.SetPixel(px, py, new Color(0.76f, 0.88f, 0.96f, Mathf.Clamp01(fy * 0.28f)));
                }
            }
            _rainTex.Apply();
            _rainMat = new Material(spriteUnlit);
            _rainMat.mainTexture = _rainTex;
        }

        private void BuildParticleLayers()
        {
            // 1. Midground Cathedral Ash & Dust Motes
            _ashPs = CreateLayer("Atmo_AshMotes", new Vector3(0f, 0.4f, 10f), new Vector3(26f, 15f, 0.2f),
                maxParticles: 95, rate: 14f, lifetimeMin: 4.5f, lifetimeMax: 8.5f,
                sizeMin: 0.08f, sizeMax: 0.17f, speedMin: 0.18f, speedMax: 0.50f,
                sortingOrder: 14, mat: _alphaMat, noiseStrength: 0.45f, noiseFreq: 0.35f);

            // 2. Rising Sacred Incense Embers (warm glowing sparks)
            _emberPs = CreateLayer("Atmo_SacredEmbers", new Vector3(0f, -3.4f, 10f), new Vector3(24f, 6.5f, 0.2f),
                maxParticles: 50, rate: 6.0f, lifetimeMin: 3.0f, lifetimeMax: 5.8f,
                sizeMin: 0.08f, sizeMax: 0.16f, speedMin: 0.25f, speedMax: 0.68f,
                sortingOrder: 19, mat: _additiveMat, noiseStrength: 0.65f, noiseFreq: 0.55f);
            var emberVel = _emberPs.velocityOverLifetime;
            emberVel.enabled = true;
            emberVel.y = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);

            // 3. Subtle Low-Ground Cathedral Mist Wisps (behind foreground characters at sortingOrder -2)
            _mistPs = CreateLayer("Atmo_GroundMist", new Vector3(0f, -4.0f, 10f), new Vector3(28f, 2.4f, 0.2f),
                maxParticles: 18, rate: 2.0f, lifetimeMin: 6.5f, lifetimeMax: 10.5f,
                sizeMin: 4.2f, sizeMax: 6.8f, speedMin: 0.15f, speedMax: 0.38f,
                sortingOrder: -2, mat: _mistMat, noiseStrength: 0.18f, noiseFreq: 0.15f);

            // 4. Sparse Foreground Parallax Ash Flakes (subtle depth layer)
            _fgAshPs = CreateLayer("Atmo_ForegroundAsh", new Vector3(0f, 0.2f, 10f), new Vector3(24f, 13f, 0.2f),
                maxParticles: 24, rate: 3.6f, lifetimeMin: 3.8f, lifetimeMax: 6.4f,
                sizeMin: 0.13f, sizeMax: 0.22f, speedMin: 0.35f, speedMax: 0.80f,
                sortingOrder: 22, mat: _alphaMat, noiseStrength: 0.55f, noiseFreq: 0.42f);

            // 5. Razor-thin Cinematic Drizzle Needles (only in outdoor Sunken Ruins, never blobby!)
            _rainPs = CreateLayer("Atmo_CinematicDrizzle", new Vector3(1.5f, 7.2f, 10f), new Vector3(28f, 1.5f, 0.2f),
                maxParticles: 90, rate: 0f, lifetimeMin: 0.70f, lifetimeMax: 1.05f,
                sizeMin: 0.035f, sizeMax: 0.060f, speedMin: 0.1f, speedMax: 0.2f,
                sortingOrder: 18, mat: _rainMat, noiseStrength: 0.02f, noiseFreq: 0.2f);
            var rainVel = _rainPs.velocityOverLifetime;
            rainVel.enabled = true;
            rainVel.x = new ParticleSystem.MinMaxCurve(-2.2f, -1.6f);
            rainVel.y = new ParticleSystem.MinMaxCurve(-15.5f, -12.5f);
            var rainRend = _rainPs.GetComponent<ParticleSystemRenderer>();
            if (rainRend != null)
            {
                rainRend.renderMode = ParticleSystemRenderMode.Stretch;
                rainRend.velocityScale = 0.045f;
                rainRend.lengthScale = 5.0f;
            }
        }

        private ParticleSystem CreateLayer(string childName, Vector3 localPos, Vector3 boxScale,
            int maxParticles, float rate, float lifetimeMin, float lifetimeMax,
            float sizeMin, float sizeMax, float speedMin, float speedMax,
            int sortingOrder, Material mat, float noiseStrength, float noiseFreq)
        {
            GameObject go = new GameObject(childName);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetimeMin, lifetimeMax);
            main.startSize = new ParticleSystem.MinMaxCurve(sizeMin, sizeMax);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speedMin, speedMax);
            main.gravityModifier = 0f;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate * masterIntensity;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.18f),
                    new GradientAlphaKey(0.9f, 0.78f),
                    new GradientAlphaKey(0f, 1f)
                });
            colOverLife.color = new ParticleSystem.MinMaxGradient(fade);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = noiseStrength;
            noise.frequency = noiseFreq;
            noise.scrollSpeed = 0.25f;
            noise.octaveCount = 2;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.sharedMaterial = mat;
            rend.sortingOrder = sortingOrder;

            ps.Play();
            return ps;
        }

        private void ApplyBiomeTarget(AtmosphereBiome biome, bool instant)
        {
            _currentBiome = biome;

            Color targetAsh;
            Color targetEmber;
            Color targetMist;
            float targetWindX;
            float targetEmberRate;

            switch (biome)
            {
                case AtmosphereBiome.Courtyard:
                    targetAsh = new Color(0.95f, 0.88f, 0.74f, 0.42f);
                    targetEmber = new Color(1.00f, 0.82f, 0.42f, 0.65f);
                    targetMist = new Color(0.84f, 0.86f, 0.94f, 0.065f);
                    targetWindX = -0.35f;
                    targetEmberRate = 5.5f;
                    break;
                case AtmosphereBiome.SunkenPlains:
                    targetAsh = new Color(0.82f, 0.90f, 0.84f, 0.40f);
                    targetEmber = new Color(0.96f, 0.86f, 0.50f, 0.52f);
                    targetMist = new Color(0.76f, 0.86f, 0.84f, 0.075f);
                    targetWindX = -0.48f;
                    targetEmberRate = 4.5f;
                    break;
                case AtmosphereBiome.CrackedCrypt:
                    targetAsh = new Color(0.78f, 0.76f, 0.90f, 0.38f);
                    targetEmber = new Color(0.76f, 0.56f, 1.00f, 0.50f);
                    targetMist = new Color(0.68f, 0.66f, 0.84f, 0.085f);
                    targetWindX = -0.15f;
                    targetEmberRate = 5.0f;
                    break;
                case AtmosphereBiome.ClockworkBelfry:
                    targetAsh = new Color(0.94f, 0.82f, 0.66f, 0.44f);
                    targetEmber = new Color(1.00f, 0.72f, 0.34f, 0.72f);
                    targetMist = new Color(0.90f, 0.80f, 0.68f, 0.065f);
                    targetWindX = -0.62f;
                    targetEmberRate = 8.0f;
                    break;
                default: // CitadelEclipse
                    targetAsh = new Color(0.92f, 0.76f, 0.76f, 0.48f);
                    targetEmber = new Color(1.00f, 0.54f, 0.28f, 0.84f);
                    targetMist = new Color(0.82f, 0.66f, 0.86f, 0.08f);
                    targetWindX = -0.95f;
                    targetEmberRate = 11.5f;
                    break;
            }

            float k = instant ? 1f : Mathf.Clamp01(Time.deltaTime * 2.2f);
            _curAshColor = Color.Lerp(_curAshColor, targetAsh, k);
            _curEmberColor = Color.Lerp(_curEmberColor, targetEmber, k);
            _curMistColor = Color.Lerp(_curMistColor, targetMist, k);
            _curWindX = Mathf.Lerp(_curWindX, targetWindX, k);
            _curEmberRate = Mathf.Lerp(_curEmberRate, targetEmberRate, k);

            if (_ashPs != null)
            {
                var main = _ashPs.main;
                main.startColor = _curAshColor;
                var vel = _ashPs.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(_curWindX * 0.6f, _curWindX * 1.4f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.35f, -0.08f);
            }

            if (_emberPs != null)
            {
                var main = _emberPs.main;
                main.startColor = _curEmberColor;
                var em = _emberPs.emission;
                em.rateOverTime = _curEmberRate * masterIntensity;
                var vel = _emberPs.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(_curWindX * 0.4f, _curWindX * 1.1f);
            }

            if (_mistPs != null)
            {
                var main = _mistPs.main;
                main.startColor = _curMistColor;
                var vel = _mistPs.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(_curWindX * 0.5f, _curWindX * 0.9f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.04f, 0.08f);
            }

            if (_fgAshPs != null)
            {
                var main = _fgAshPs.main;
                Color fgCol = _curAshColor;
                fgCol.a *= 0.68f;
                main.startColor = fgCol;
                var vel = _fgAshPs.velocityOverLifetime;
                vel.x = new ParticleSystem.MinMaxCurve(_curWindX * 1.1f, _curWindX * 2.0f);
                vel.y = new ParticleSystem.MinMaxCurve(-0.42f, -0.10f);
            }

            if (_rainPs != null)
            {
                var em = _rainPs.emission;
                float rainRate = biome == AtmosphereBiome.SunkenPlains ? 28f : 0f;
                em.rateOverTime = rainRate * masterIntensity;
            }
        }
    }
}
