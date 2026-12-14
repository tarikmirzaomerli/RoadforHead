using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RoadforHead.Core
{
    /// <summary>
    /// Modern Blasphemous / Katana ZERO 2D VFX engine:
    /// - Velocity-aligned glowing tapered ember sparks
    /// - Soft painterly expanding dust, ash & shadow smoke wisps
    /// - Ornate gothic expanding resonance shockwave rings
    /// - Real-time transient URP 2D Point Light impact flashes
    /// - Smooth fading dash/tether afterimages
    /// </summary>
    public static class PixelVFX
    {
        private static Sprite _sparkSprite;
        private static Sprite _smokeSprite;
        private static Sprite _ringSprite;
        private static Material _unlitSpriteMat;
        private static Material _additiveSpriteMat;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _sparkSprite = null;
            _smokeSprite = null;
            _ringSprite = null;
            _unlitSpriteMat = null;
            _additiveSpriteMat = null;
        }

        public static void ConfigureSprites(Sprite spark, Sprite smoke, Sprite ring)
        {
            if (spark != null) _sparkSprite = spark;
            if (smoke != null) _smokeSprite = smoke;
            if (ring != null) _ringSprite = ring;
        }

        public static Sprite GetPixelSprite()
        {
            if (_sparkSprite == null)
            {
                const int sz = 16;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                float c = (sz - 1) * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float dx = (x - c) / 7.2f;
                        float dy = (y - c) / 2.8f;
                        float d = Mathf.Sqrt(dx * dx + dy * dy);
                        float a = Mathf.Clamp01(1f - d);
                        a = Mathf.Pow(a, 1.5f);
                        tex.SetPixel(x, y, new Color(1f, 0.98f, 0.92f, a));
                    }
                }
                tex.Apply();
                _sparkSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
            }
            return _sparkSprite;
        }

        public static Sprite GetSmokeSprite()
        {
            if (_smokeSprite == null)
            {
                const int sz = 32;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                float c = (sz - 1) * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c)) / 14.5f;
                        float a = Mathf.Clamp01(1f - d);
                        a = a * a * 0.78f;
                        tex.SetPixel(x, y, new Color(1f, 0.98f, 0.95f, a));
                    }
                }
                tex.Apply();
                _smokeSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
            }
            return _smokeSprite;
        }

        public static Sprite GetRingSprite()
        {
            if (_ringSprite == null)
            {
                const int sz = 128;
                Texture2D tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Bilinear;
                float c = (sz - 1) * 0.5f;
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                        float core = Mathf.Exp(-Mathf.Pow((d - 52f) / 3.4f, 2f));
                        float halo = Mathf.Exp(-Mathf.Pow((d - 52f) / 9.5f, 2f)) * 0.42f;
                        float inner = Mathf.Exp(-Mathf.Pow((d - 42f) / 1.8f, 2f)) * 0.45f;
                        float a = Mathf.Clamp01(core + halo + inner);
                        tex.SetPixel(x, y, new Color(1f, 0.97f, 0.88f, a));
                    }
                }
                tex.Apply();
                _ringSprite = Sprite.Create(tex, new Rect(0, 0, sz, sz), new Vector2(0.5f, 0.5f), 64f);
            }
            return _ringSprite;
        }

        public static Material GetUnlitMaterial()
        {
            if (_unlitSpriteMat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (sh == null) sh = Shader.Find("Sprites/Default");
                _unlitSpriteMat = new Material(sh);
            }
            return _unlitSpriteMat;
        }

        public static Material GetAdditiveMaterial()
        {
            if (_additiveSpriteMat == null)
            {
                Shader sh = Shader.Find("Sprites/Default");
                if (sh == null) sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                _additiveSpriteMat = new Material(sh);
            }
            return _additiveSpriteMat;
        }

        public static void SpawnBurst(Vector3 pos, Color color, int count = 6, float speed = 3.2f, float lifetime = 0.28f, float gravity = 6f, float size = 1f)
        {
            Sprite spr = GetPixelSprite();
            Material mat = GetUnlitMaterial();
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("EmberSpark");
                go.transform.position = pos + new Vector3(Random.Range(-0.08f, 0.08f), Random.Range(-0.08f, 0.08f), 0f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.material = mat;
                sr.color = color;
                sr.sortingOrder = 25;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(speed * 0.42f, speed * 1.15f);
                Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spd;

                var p = go.AddComponent<SimplePixelParticle>();
                p.Init(vel, gravity, lifetime * Random.Range(0.75f, 1.22f), color, size * Random.Range(0.75f, 1.25f));
            }
        }

        /// <summary>
        /// Visceral Blasphemous-caliber arterial crimson blood ribbons, multi-droplet bursts,
        /// fine blood mist, and persistent floor + wall blood splatters!
        /// </summary>
        public static void SpawnBloodSplatter(Vector3 pos, Vector2 dir, int count = 18, bool isCrit = false, Color? customIchor = null)
        {
            Vector2 d = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector2.right;
            Color brightBlood = customIchor ?? new Color(0.86f, 0.06f, 0.11f, 1.0f);
            Color midBlood    = customIchor.HasValue
                ? new Color(customIchor.Value.r * 0.72f, customIchor.Value.g * 0.55f, customIchor.Value.b * 0.65f, 0.98f)
                : new Color(0.56f, 0.04f, 0.07f, 0.98f);
            Color darkBlood   = customIchor.HasValue
                ? new Color(customIchor.Value.r * 0.42f, customIchor.Value.g * 0.32f, customIchor.Value.b * 0.45f, 0.96f)
                : new Color(0.28f, 0.02f, 0.04f, 0.96f);

            // 1. Directional arterial crimson slash-ribbon streaks bursting out of the wound!
            SpawnDirectionalBurst(pos, d + Vector2.up * 0.18f, 24f, brightBlood, Mathf.Max(6, count / 2), isCrit ? 11.2f : 8.6f, 0.34f, 15.0f, isCrit ? 1.85f : 1.45f);
            // 2. Wide spray of rich arterial & dark venous crimson droplets arcing under gravity
            SpawnDirectionalBurst(pos, d + Vector2.up * 0.42f, 56f, midBlood, count, isCrit ? 7.8f : 5.8f, 0.48f, 18.5f, isCrit ? 1.55f : 1.25f);
            SpawnDirectionalBurst(pos, -d * 0.4f + Vector2.up * 0.55f, 75f, darkBlood, Mathf.Max(5, count / 3), isCrit ? 4.8f : 3.6f, 0.55f, 20.0f, isCrit ? 1.45f : 1.15f);
            // 3. Crimson blood mist cloud right at impact
            SpawnSmokePuff(pos + (Vector3)(d * 0.18f), new Color(brightBlood.r, brightBlood.g, brightBlood.b, 0.52f), isCrit ? 5 : 3, 2.6f, 0.36f, 0.42f, isCrit ? 1.55f : 1.15f);

            int gLayer = LayerMask.NameToLayer("Ground");
            int mask = 1 << (gLayer >= 0 ? gLayer : 9);

            // 4. Persistent stone-floor blood pools (1-3 overlapping splatters!)
            int poolCount = isCrit ? 3 : 2;
            for (int p = 0; p < poolCount; p++)
            {
                Vector3 rayOrigin = pos + (Vector3)(d * (0.30f + p * 0.42f)) + Vector3.up * 0.2f;
                RaycastHit2D floorHit = Physics2D.Raycast(rayOrigin, Vector2.down, 5.2f, mask);
                if (floorHit.collider != null)
                {
                    GameObject decal = new GameObject("BloodPoolDecal");
                    decal.transform.position = new Vector3(floorHit.point.x + Random.Range(-0.18f, 0.18f), floorHit.point.y + 0.045f, 0f);
                    SpriteRenderer sr = decal.AddComponent<SpriteRenderer>();
                    sr.sprite = GetSmokeSprite();
                    sr.material = GetUnlitMaterial();
                    sr.color = p == 0 ? new Color(midBlood.r, midBlood.g, midBlood.b, 0.88f) : new Color(darkBlood.r, darkBlood.g, darkBlood.b, 0.80f);
                    sr.sortingOrder = 5;
                    float w = Random.Range(1.10f, isCrit ? 2.45f : 1.75f);
                    float h = Random.Range(0.20f, 0.36f);
                    decal.transform.localScale = new Vector3(w, h, 1f);
                    decal.AddComponent<SimpleSpriteFade>().Init(sr.color, 12.0f);
                }
            }

            // 5. Wall blood splatter if an enemy is struck near stone masonry!
            RaycastHit2D wallHit = Physics2D.Raycast(pos, d, 2.8f, mask);
            if (wallHit.collider != null)
            {
                GameObject wDecal = new GameObject("WallBloodDecal");
                wDecal.transform.position = new Vector3(wallHit.point.x - d.x * 0.06f, wallHit.point.y + Random.Range(-0.25f, 0.35f), 0f);
                SpriteRenderer sr = wDecal.AddComponent<SpriteRenderer>();
                sr.sprite = GetSmokeSprite();
                sr.material = GetUnlitMaterial();
                sr.color = new Color(midBlood.r, midBlood.g, midBlood.b, 0.82f);
                sr.sortingOrder = 5;
                wDecal.transform.localScale = new Vector3(Random.Range(0.28f, 0.45f), Random.Range(1.0f, 1.85f), 1f);
                wDecal.AddComponent<SimpleSpriteFade>().Init(sr.color, 12.0f);
            }
        }

        /// <summary>
        /// Blazing dual-layer lightning/slash ribbon beam (for [Q] Yankı Hücumu & Boss Signature Beams).
        /// </summary>
        public static void SpawnEchoBeam(Vector3 start, Vector3 end, Color coreColor, Color glowColor, float duration = 0.26f)
        {
            GameObject go = new GameObject("EchoSlashBeam");
            LineRenderer glow = go.AddComponent<LineRenderer>();
            glow.useWorldSpace = true;
            glow.positionCount = 2;
            glow.SetPosition(0, start);
            glow.SetPosition(1, end);
            glow.startWidth = 0.65f;
            glow.endWidth = 0.28f;
            glow.sortingOrder = 27;
            glow.material = GetUnlitMaterial();
            glow.startColor = glowColor;
            glow.endColor = new Color(glowColor.r, glowColor.g, glowColor.b, 0.2f);

            GameObject coreObj = new GameObject("BeamCore");
            coreObj.transform.SetParent(go.transform, false);
            LineRenderer core = coreObj.AddComponent<LineRenderer>();
            core.useWorldSpace = true;
            core.positionCount = 2;
            core.SetPosition(0, start);
            core.SetPosition(1, end);
            core.startWidth = 0.24f;
            core.endWidth = 0.08f;
            core.sortingOrder = 28;
            core.material = GetUnlitMaterial();
            core.startColor = coreColor;
            core.endColor = coreColor;

            go.AddComponent<EchoBeamRunner>().Init(glow, core, glowColor, coreColor, duration);
        }

        public static void SpawnDirectionalBurst(Vector3 pos, Vector2 baseDir, float spreadDeg, Color color, int count = 6, float speed = 3.6f, float lifetime = 0.28f, float gravity = 5f, float size = 1f)
        {
            Sprite spr = GetPixelSprite();
            Material mat = GetUnlitMaterial();
            float baseAngle = Mathf.Atan2(baseDir.y, baseDir.x) * Mathf.Rad2Deg;
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("EmberSparkDir");
                go.transform.position = pos + new Vector3(Random.Range(-0.06f, 0.06f), Random.Range(-0.06f, 0.06f), 0f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.material = mat;
                sr.color = color;
                sr.sortingOrder = 25;

                float ang = (baseAngle + Random.Range(-spreadDeg, spreadDeg)) * Mathf.Deg2Rad;
                float spd = Random.Range(speed * 0.48f, speed * 1.18f);
                Vector2 vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * spd;

                var p = go.AddComponent<SimplePixelParticle>();
                p.Init(vel, gravity, lifetime * Random.Range(0.78f, 1.2f), color, size * Random.Range(0.8f, 1.25f));
            }
        }

        /// <summary>
        /// Spawns soft painterly expanding dust, ash, or dark shadow wisps!
        /// </summary>
        public static void SpawnSmokePuff(Vector3 pos, Color color, int count = 4, float speed = 1.4f, float lifetime = 0.42f, float startScale = 0.45f, float endScale = 1.35f, float riseSpeed = 0.65f)
        {
            Sprite spr = GetSmokeSprite();
            Material mat = GetUnlitMaterial();
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("SmokeWisp");
                go.transform.position = pos + new Vector3(Random.Range(-0.14f, 0.14f), Random.Range(-0.06f, 0.08f), 0f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = spr;
                sr.material = mat;
                sr.color = color;
                sr.sortingOrder = 21;

                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector2 vel = new Vector2(Mathf.Cos(ang) * speed * Random.Range(0.35f, 1f),
                                          Mathf.Abs(Mathf.Sin(ang)) * speed * 0.45f + riseSpeed);

                var wisp = go.AddComponent<SmokeWispRunner>();
                wisp.Init(vel, lifetime * Random.Range(0.8f, 1.2f), color, startScale * Random.Range(0.8f, 1.2f), endScale * Random.Range(0.85f, 1.2f));
            }
        }

        /// <summary>
        /// Spawns a dynamic real-time URP 2D Point Light impact flash that illuminates surrounding gothic stonework!
        /// </summary>
        public static void SpawnLightFlash(Vector3 pos, Color color, float intensity = 2.6f, float outerRadius = 4.2f, float duration = 0.18f)
        {
            GameObject go = new GameObject("ImpactLightFlash2D");
            go.transform.position = pos;

            Light2D lt = go.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = color;
            lt.intensity = intensity;
            lt.pointLightInnerRadius = outerRadius * 0.18f;
            lt.pointLightOuterRadius = outerRadius;
            lt.falloffIntensity = 0.55f;

            var runner = go.AddComponent<LightFlashRunner>();
            runner.Init(lt, intensity, outerRadius, duration);
        }

        public static void SpawnRingWave(Vector3 pos, Color color, float maxScale = 2.6f, float lifetime = 0.38f)
        {
            GameObject ringObj = new GameObject("ResonanceRingWave");
            ringObj.transform.position = pos;

            SpriteRenderer sr = ringObj.AddComponent<SpriteRenderer>();
            sr.sprite = GetRingSprite();
            sr.material = GetUnlitMaterial();
            sr.color = color;
            sr.sortingOrder = 26;

            var runner = ringObj.AddComponent<RingWaveRunner>();
            runner.Init(0.22f, maxScale, lifetime, color);
        }

        public static void SpawnAfterimage(SpriteRenderer source, Color tint, float lifetime = 0.18f)
        {
            if (source == null || source.sprite == null) return;
            GameObject go = new GameObject("DashGhost");
            go.transform.position = source.transform.position;
            go.transform.rotation = source.transform.rotation;
            go.transform.localScale = source.transform.lossyScale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = source.sprite;
            sr.flipX = source.flipX;
            sr.material = GetUnlitMaterial();
            sr.color = tint;
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder - 1;

            var fade = go.AddComponent<SimpleSpriteFade>();
            fade.Init(tint, lifetime);
        }
    }

    public class RingWaveRunner : MonoBehaviour
    {
        private float _startScale;
        private float _endScale;
        private float _lifetime;
        private float _age;
        private float _rotSpeed;
        private Color _startColor;
        private SpriteRenderer _sr;

        public void Init(float startScale, float endScale, float lifetime, Color color)
        {
            _startScale = startScale;
            _endScale = endScale;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _startColor = color;
            _rotSpeed = Random.Range(-55f, 55f);
            _sr = GetComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * _startScale;
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }
            float t = _age / _lifetime;
            float ease = 1f - Mathf.Pow(1f - t, 2.8f);
            transform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, ease);
            transform.Rotate(0f, 0f, _rotSpeed * dt);
            if (_sr != null)
            {
                Color c = _startColor;
                c.a = _startColor.a * Mathf.Pow(1f - t, 1.35f);
                _sr.color = c;
            }
        }
    }

    public class SimplePixelParticle : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _gravity;
        private float _lifetime;
        private float _age;
        private float _baseSize;
        private Color _startColor;
        private SpriteRenderer _sr;

        public void Init(Vector2 velocity, float gravity, float lifetime, Color color, float baseSize = 1f)
        {
            _velocity = velocity;
            _gravity = gravity;
            _lifetime = Mathf.Max(0.05f, lifetime);
            _startColor = color;
            _baseSize = Mathf.Max(0.25f, baseSize);
            _sr = GetComponent<SpriteRenderer>();
            AlignToVelocity(0f);
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            _velocity.y -= _gravity * dt;
            _velocity *= Mathf.Clamp01(1f - 1.8f * dt); // subtle aerodynamic drag
            transform.position += (Vector3)(_velocity * dt);

            float t = _age / _lifetime;
            AlignToVelocity(t);

            if (_sr != null)
            {
                Color c = _startColor;
                c.a = _startColor.a * (1f - t * t);
                _sr.color = c;
            }
        }

        private void AlignToVelocity(float t)
        {
            float spd = _velocity.magnitude;
            if (spd > 0.05f)
            {
                float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
            float shrink = Mathf.Lerp(1.15f, 0.25f, t);
            float stretch = Mathf.Clamp(0.85f + spd * 0.16f, 0.85f, 2.2f);
            transform.localScale = new Vector3(_baseSize * shrink * stretch, _baseSize * shrink * 0.78f, 1f);
        }
    }

    public class SmokeWispRunner : MonoBehaviour
    {
        private Vector2 _velocity;
        private float _lifetime;
        private float _age;
        private float _startScale;
        private float _endScale;
        private float _rotSpeed;
        private Color _startColor;
        private SpriteRenderer _sr;

        public void Init(Vector2 velocity, float lifetime, Color color, float startScale, float endScale)
        {
            _velocity = velocity;
            _lifetime = Mathf.Max(0.08f, lifetime);
            _startColor = color;
            _startScale = startScale;
            _endScale = endScale;
            _rotSpeed = Random.Range(-70f, 70f);
            _sr = GetComponent<SpriteRenderer>();
            transform.localScale = Vector3.one * _startScale;
            transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _age += dt;
            if (_age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            _velocity *= Mathf.Clamp01(1f - 3.2f * dt);
            transform.position += (Vector3)(_velocity * dt);
            transform.Rotate(0f, 0f, _rotSpeed * dt);

            float t = _age / _lifetime;
            float ease = 1f - Mathf.Pow(1f - t, 2.2f);
            transform.localScale = Vector3.one * Mathf.Lerp(_startScale, _endScale, ease);
            if (_sr != null)
            {
                Color c = _startColor;
                float fadeIn = Mathf.Clamp01(t * 6f);
                c.a = _startColor.a * fadeIn * Mathf.Pow(1f - t, 1.5f);
                _sr.color = c;
            }
        }
    }

    public class LightFlashRunner : MonoBehaviour
    {
        private Light2D _light;
        private float _startIntensity;
        private float _startRadius;
        private float _duration;
        private float _age;

        public void Init(Light2D light, float intensity, float radius, float duration)
        {
            _light = light;
            _startIntensity = intensity;
            _startRadius = radius;
            _duration = Mathf.Max(0.04f, duration);
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age >= _duration || _light == null)
            {
                Destroy(gameObject);
                return;
            }
            float t = _age / _duration;
            float decay = Mathf.Pow(1f - t, 1.8f);
            _light.intensity = _startIntensity * decay;
            _light.pointLightOuterRadius = _startRadius * Mathf.Lerp(0.85f, 1.25f, t);
        }
    }

    public class SimpleSpriteFade : MonoBehaviour
    {
        private Color _startColor;
        private float _lifetime;
        private float _age;
        private SpriteRenderer _sr;

        public void Init(Color color, float lifetime)
        {
            _startColor = color;
            _lifetime = Mathf.Max(0.03f, lifetime);
            _sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }
            if (_sr != null)
            {
                Color c = _startColor;
                c.a = _startColor.a * (1f - _age / _lifetime);
                _sr.color = c;
            }
        }
    }

    public class EchoBeamRunner : MonoBehaviour
    {
        private LineRenderer _glow;
        private LineRenderer _core;
        private Color _glowCol;
        private Color _coreCol;
        private float _dur;
        private float _age;

        public void Init(LineRenderer glow, LineRenderer core, Color glowCol, Color coreCol, float dur)
        {
            _glow = glow;
            _core = core;
            _glowCol = glowCol;
            _coreCol = coreCol;
            _dur = Mathf.Max(0.06f, dur);
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            if (_age >= _dur)
            {
                Destroy(gameObject);
                return;
            }
            float t = _age / _dur;
            float fade = 1f - t * t;
            if (_glow != null)
            {
                _glow.startWidth = 0.65f * fade;
                _glow.endWidth = 0.28f * fade;
                Color gc = _glowCol; gc.a *= fade;
                _glow.startColor = gc;
                _glow.endColor = new Color(gc.r, gc.g, gc.b, gc.a * 0.2f);
            }
            if (_core != null)
            {
                _core.startWidth = 0.24f * fade;
                _core.endWidth = 0.08f * fade;
                Color cc = _coreCol; cc.a *= fade;
                _core.startColor = cc;
                _core.endColor = cc;
            }
        }
    }
}
