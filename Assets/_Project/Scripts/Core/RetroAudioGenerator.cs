using System;
using System.IO;
using UnityEngine;

namespace RoadforHead.Core
{
    /// <summary>
    /// Dark-Gothic Organic Procedural Audio Synthesizer (V9 Overhaul).
    /// Replaces harsh 8-bit square-wave chiptune tones with warm 16-bit foley,
    /// forged steel swings, wet flesh/bone melee impacts, deep cathedral bronze bells,
    /// pipe-organ shrine swells, and subterranean boss horns.
    /// </summary>
    public static class RetroAudioGenerator
    {
        public const int SampleRate = 22050;

        public static AudioClip CreateJumpClip() => BuildClip("sfx_jump", GenerateJumpSamples());
        public static AudioClip CreateDashClip() => BuildClip("sfx_dash", GenerateDashSamples());
        public static AudioClip CreateAttackClip() => BuildClip("sfx_attack", GenerateAttackSamples());
        public static AudioClip CreatePogoClip() => BuildClip("sfx_pogo", GeneratePogoSamples());
        public static AudioClip CreateCloudstepClip() => BuildClip("sfx_cloudstep", GeneratePogoSamples());
        public static AudioClip CreateBellClip() => BuildClip("sfx_bell", GenerateBellSamples());
        public static AudioClip CreateTetherClip() => BuildClip("sfx_tether", GenerateTetherSamples());
        public static AudioClip CreateHurtClip() => BuildClip("sfx_hurt", GenerateHurtSamples());
        public static AudioClip CreateThiefStealClip() => BuildClip("sfx_thief_steal", GenerateThiefStealSamples());
        public static AudioClip CreateShrineClip() => BuildClip("sfx_shrine", GenerateShrineSamples());
        public static AudioClip CreateGateOpenClip() => BuildClip("sfx_gate_open", GenerateGateOpenSamples());
        public static AudioClip CreateBellCrackClip() => BuildClip("sfx_bell_crack", GenerateBellCrackSamples());
        public static AudioClip CreateDeflectClip() => BuildClip("sfx_deflect", GenerateDeflectSamples());
        public static AudioClip CreateCrystalShatterClip() => BuildClip("sfx_crystal_shatter", GenerateCrystalShatterSamples());
        public static AudioClip CreateBossRoarClip() => BuildClip("sfx_boss_roar", GenerateBossRoarSamples());
        public static AudioClip CreateBossDefeatClip() => BuildClip("sfx_boss_defeat", GenerateBossDefeatSamples());
        public static AudioClip CreatePhantomSolidifyClip() => BuildClip("sfx_phantom_solid", GeneratePhantomSolidifySamples());
        public static AudioClip CreateHitLightClip() => BuildClip("sfx_hit_light", GenerateHitLightSamples());
        public static AudioClip CreateHitHeavyClip() => BuildClip("sfx_hit_heavy", GenerateHitHeavySamples());
        public static AudioClip CreateHitCritClip() => BuildClip("sfx_hit_crit", GenerateHitCritSamples());
        public static AudioClip CreateShieldClangClip() => BuildClip("sfx_shield_clang", GenerateShieldClangSamples());
        public static AudioClip CreateParryClip() => BuildClip("sfx_parry_perfect", GenerateParrySamples());
        public static AudioClip CreateDiveSlamClip() => BuildClip("sfx_dive_slam", GenerateDiveSlamSamples());
        public static AudioClip CreateTelegraphClip() => BuildClip("sfx_enemy_telegraph", GenerateTelegraphSamples());
        public static AudioClip CreateEnemyDeathClip() => BuildClip("sfx_enemy_death", GenerateEnemyDeathSamples());
        public static AudioClip CreatePropBreakClip() => BuildClip("sfx_prop_break", GeneratePropBreakSamples());
        public static AudioClip CreateEchoStrikeClip() => BuildClip("sfx_echo_strike", GenerateEchoStrikeSamples());

        /// <summary>Grounded leather boot push + cloak air whoosh (NO retro arcade beep).</summary>
        public static float[] GenerateJumpSamples()
        {
            float duration = 0.16f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(101);
            float lp = 0f, hp = 0f, subPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, white, 0.16f);
                hp = Mathf.Lerp(hp, white, 0.55f);
                float band = hp - lp;

                subPhase += Mathf.Lerp(125f, 68f, t) / SampleRate;
                float thump = Mathf.Sin(subPhase * Mathf.PI * 2f) * Mathf.Exp(-t * 22f) * 0.45f;
                float cloth = band * Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-t * 5.5f) * 0.52f;
                data[i] = SoftClip((thump + cloth) * 0.72f);
            }
            return data;
        }

        /// <summary>Heavy dark-cloak dodge roll + leather ground slide.</summary>
        public static float[] GenerateDashSamples()
        {
            float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(1337);
            float lp1 = 0f, lp2 = 0f, subPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float alpha = Mathf.Lerp(0.42f, 0.08f, t);
                lp1 = Mathf.Lerp(lp1, n, alpha);
                lp2 = Mathf.Lerp(lp2, lp1, 0.25f);
                float whoosh = (lp1 - lp2 * 0.45f);

                subPhase += Mathf.Lerp(118f, 44f, t) / SampleRate;
                float env = Mathf.Sin(Mathf.Clamp01(t * 1.15f) * Mathf.PI) * Mathf.Pow(1f - t, 0.7f);
                float thump = Mathf.Sin(subPhase * Mathf.PI * 2f) * Mathf.Exp(-t * 15f) * 0.48f;
                data[i] = SoftClip((whoosh * 0.72f * env + thump) * 0.80f);
            }
            return data;
        }

        /// <summary>Weighty forged-steel halberd/blade cleave through air (no chiptune beep).</summary>
        public static float[] GenerateAttackSamples()
        {
            float duration = 0.19f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(4242);
            float lp1 = 0f, lp2 = 0f;
            float steelPhase = 0f, lowPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                // Sweeping bandpass wind-slice from crisp edge to weighty tail
                float hiCut = Mathf.Lerp(0.55f, 0.12f, t);
                float loCut = Mathf.Lerp(0.18f, 0.04f, t);
                lp1 = Mathf.Lerp(lp1, n, hiCut);
                lp2 = Mathf.Lerp(lp2, n, loCut);
                float sliceNoise = lp1 - lp2;

                steelPhase += Mathf.Lerp(780f, 290f, Mathf.Pow(t, 0.6f)) / SampleRate;
                lowPhase += Mathf.Lerp(190f, 72f, t) / SampleRate;

                float env = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.75f);
                float bladeAir = sliceNoise * env * 0.82f;
                float steelWhisper = Mathf.Sin(steelPhase * Mathf.PI * 2f) * Mathf.Exp(-t * 14f) * 0.14f;
                float weightBody = Mathf.Sin(lowPhase * Mathf.PI * 2f) * Mathf.Exp(-t * 12f) * 0.28f;
                data[i] = SoftClip((bladeAir + steelWhisper + weightBody) * 0.78f);
            }
            return data;
        }

        /// <summary>Cloudstep / Hit-to-Reset Air Jump: airy dark-gold wind gust + warm soft harmonic shimmer.</summary>
        public static float[] GeneratePogoSamples()
        {
            float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(5150);
            float lp = 0f, hp = 0f, p1 = 0f, p2 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.28f);
                hp = Mathf.Lerp(hp, n, 0.07f);
                float wind = (lp - hp) * Mathf.Sin(t * Mathf.PI) * 0.45f;

                p1 += Mathf.Lerp(293.66f, 440.0f, Mathf.Pow(t, 0.65f)) / SampleRate; // D4 -> A4 warm fifth
                p2 += Mathf.Lerp(440.0f, 587.33f, Mathf.Pow(t, 0.65f)) / SampleRate; // A4 -> D5
                float toneEnv = Mathf.Clamp01(t * 25f) * Mathf.Exp(-t * 8.5f);
                float tone = (Mathf.Sin(p1 * Mathf.PI * 2f) * 0.60f + Mathf.Sin(p2 * Mathf.PI * 2f) * 0.28f) * toneEnv * 0.42f;
                data[i] = SoftClip((wind + tone) * 0.72f);
            }
            return data;
        }

        /// <summary>
        /// Deep, warm gothic cathedral bronze bell toll (D3/D4 harmonic partials, soft leather mallet attack).
        /// Warm and atmospheric — NEVER shrill or piercing!
        /// </summary>
        public static float[] GenerateBellSamples()
        {
            float duration = 1.15f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float fHum = 146.83f;   // D3 deep hum tone
            float fPrime = 293.66f; // D4 fundamental
            float fTierce = 349.23f;// F4 dark minor third (gothic cathedral signature!)
            float fQuint = 440.00f; // A4 fifth
            float lp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;
                float attack = Mathf.Clamp01(t / 0.018f); // Soft heavy mallet strike, no click!
                float slowBeat = 1f + 0.08f * Mathf.Sin(t * 5.2f);

                float wHum = Mathf.Sin(2f * Mathf.PI * fHum * t) * Mathf.Exp(-t * 2.2f) * 0.42f;
                float wPrime = Mathf.Sin(2f * Mathf.PI * fPrime * t) * Mathf.Exp(-t * 3.1f) * 0.36f * slowBeat;
                float wTierce = Mathf.Sin(2f * Mathf.PI * fTierce * t) * Mathf.Exp(-t * 4.4f) * 0.20f;
                float wQuint = Mathf.Sin(2f * Mathf.PI * fQuint * t) * Mathf.Exp(-t * 5.8f) * 0.14f;

                float fadeOut = 1f - Mathf.Pow(norm, 5f);
                float raw = (wHum + wPrime + wTierce + wQuint) * attack * fadeOut * 0.55f;
                lp = Mathf.Lerp(lp, raw, 0.32f); // Warm bronze low-pass filter
                data[i] = SoftClip(lp);
            }
            return data;
        }

        /// <summary>Taut iron chain grapple whip + muted harmonic pull (no arcade arpeggio).</summary>
        public static float[] GenerateTetherSamples()
        {
            float duration = 0.26f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(3030);
            float lp = 0f, chainP = 0f, subP = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.32f);

                chainP += Mathf.Lerp(620f, 1180f, t) / SampleRate;
                subP += Mathf.Lerp(180f, 340f, t) / SampleRate;
                float clink = Mathf.Sin(chainP * Mathf.PI * 2f) * Mathf.Exp(-t * 14f) * 0.30f;
                float pull = Mathf.Sin(subP * Mathf.PI * 2f) * Mathf.Sin(t * Mathf.PI) * 0.28f;
                float whip = lp * Mathf.Exp(-t * 10f) * 0.44f;
                data[i] = SoftClip((clink + pull + whip) * 0.72f);
            }
            return data;
        }

        /// <summary>Heavy iron-and-flesh damage impact on player.</summary>
        public static float[] GenerateHurtSamples()
        {
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(9001);
            float lp = 0f, subP = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.22f);
                subP += Mathf.Lerp(140f, 44f, Mathf.Pow(t, 0.55f)) / SampleRate;

                float thud = Mathf.Sin(subP * Mathf.PI * 2f) * Mathf.Exp(-t * 10f) * 0.76f;
                float crunch = lp * Mathf.Exp(-t * 18f) * 0.58f;
                data[i] = SoftClip((thud + crunch) * 0.85f);
            }
            return data;
        }

        /// <summary>Dark abyssal rumble & spectral tear.</summary>
        public static float[] GenerateThiefStealSamples()
        {
            float duration = 0.62f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(777);
            float lp = 0f, phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.14f);
                phase += Mathf.Lerp(112f, 46f, t) / SampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 5f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.1f);
                float sample = (lp * 0.55f + Mathf.Sin(phase * Mathf.PI * 2f) * 0.65f) * env;
                data[i] = SoftClip(sample * 0.80f);
            }
            return data;
        }

        /// <summary>Solemn cathedral pipe-organ sanctuary chord (D3 - A3 - D4 - F#4 warm swell).</summary>
        public static float[] GenerateShrineSamples()
        {
            float duration = 1.25f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float[] freqs = { 146.83f, 220.00f, 293.66f, 369.99f, 440.00f }; // D major sanctuary organ

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;
                float env = Mathf.Clamp01(t / 0.14f) * Mathf.Pow(1f - norm, 1.35f);
                float mix = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    float w = (f == 0 ? 0.34f : (f < 3 ? 0.24f : 0.15f));
                    float detune = 1f + (f % 2 == 0 ? 0.0018f : -0.0018f);
                    mix += (Mathf.Sin(2f * Mathf.PI * freqs[f] * t) * 0.72f
                          + Mathf.Sin(2f * Mathf.PI * freqs[f] * 2f * detune * t) * 0.28f) * w;
                }
                data[i] = SoftClip(mix * env * 0.65f);
            }
            return data;
        }

        /// <summary>Massive ancient stone crypt door grinding open.</summary>
        public static float[] GenerateGateOpenSamples()
        {
            float duration = 0.95f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(2026);
            float lp1 = 0f, lp2 = 0f, pLow = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp1 = Mathf.Lerp(lp1, n, 0.09f);
                lp2 = Mathf.Lerp(lp2, lp1, 0.14f);
                pLow += Mathf.Lerp(68f, 42f, t) / SampleRate;

                float env = Mathf.Sin(t * Mathf.PI) * 0.85f + (1f - t) * 0.15f;
                float grit = (lp1 - lp2 * 0.3f) * 0.75f;
                float rumble = Mathf.Sin(pLow * Mathf.PI * 2f) * 0.55f;
                data[i] = SoftClip((grit + rumble) * env * 0.80f);
            }
            return data;
        }

        /// <summary>Heavy iron/stone fracture crack.</summary>
        public static float[] GenerateBellCrackSamples()
        {
            float duration = 0.34f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(5511);
            float lp = 0f, p1 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.35f);
                p1 += Mathf.Lerp(420f, 165f, t) / SampleRate;
                float crack = lp * Mathf.Exp(-t * 14f) * 0.68f;
                float ring = Mathf.Sin(p1 * Mathf.PI * 2f) * Mathf.Exp(-t * 9f) * 0.42f;
                data[i] = SoftClip((crack + ring) * 0.76f);
            }
            return data;
        }

        /// <summary>Crisp forged steel deflect clang.</summary>
        public static float[] GenerateDeflectSamples()
        {
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f, p3 = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                p1 += 587.33f / SampleRate;
                p2 += 880.00f / SampleRate;
                p3 += 1618.0f / SampleRate; // Inharmonic steel clang partial
                float env = Mathf.Exp(-t * 10f);
                float steel = Mathf.Sin(p1 * Mathf.PI * 2f) * 0.42f
                            + Mathf.Sin(p2 * Mathf.PI * 2f) * 0.34f
                            + Mathf.Sin(p3 * Mathf.PI * 2f) * 0.24f * Mathf.Exp(-t * 16f);
                data[i] = SoftClip(steel * env * 0.78f);
            }
            return data;
        }

        /// <summary>Ancient rune-stone seal shattering.</summary>
        public static float[] GenerateCrystalShatterSamples()
        {
            float duration = 0.52f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(8899);
            float lp = 0f, pSub = 0f, pRing = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.30f);
                pSub += Mathf.Lerp(150f, 38f, t) / SampleRate;
                pRing += Mathf.Lerp(980f, 440f, t) / SampleRate;

                float shatter = lp * Mathf.Exp(-t * 8.5f) * 0.65f;
                float boom = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 7f) * 0.60f;
                float chime = Mathf.Sin(pRing * Mathf.PI * 2f) * Mathf.Exp(-t * 12f) * 0.22f;
                data[i] = SoftClip((shatter + boom + chime) * 0.80f);
            }
            return data;
        }

        /// <summary>Abyssal cathedral brass war-horn + dark boss roar (D2 Phrygian drone).</summary>
        public static float[] GenerateBossRoarSamples()
        {
            float duration = 0.95f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(9001);
            float p1 = 0f, p2 = 0f, lp = 0f, nLp = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float f1 = Mathf.Lerp(92f, 65.4f, Mathf.Pow(t, 0.7f));
                float f2 = f1 * 1.498f; // Dark fifth brass growl
                p1 += f1 / SampleRate;
                p2 += f2 / SampleRate;

                float saw1 = (p1 - Mathf.Floor(p1)) * 2f - 1f;
                float saw2 = (p2 - Mathf.Floor(p2)) * 2f - 1f;
                float rawBrass = saw1 * 0.62f + saw2 * 0.38f;
                lp = Mathf.Lerp(lp, rawBrass, 0.14f); // Heavy low-pass -> dark gothic war-horn!

                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                nLp = Mathf.Lerp(nLp, n, 0.12f);

                float env = Mathf.Clamp01(t * 7f) * Mathf.Pow(1f - t, 0.85f);
                data[i] = SoftClip((lp * 0.82f + nLp * 0.35f) * env * 0.95f);
            }
            return data;
        }

        /// <summary>Solemn dark-gothic boss victory cathedral organ + distant funeral bell.</summary>
        public static float[] GenerateBossDefeatSamples()
        {
            float duration = 1.80f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            // Solemn D-minor -> D-major liturgical resolution
            float[] chord = { 73.42f, 146.83f, 220.00f, 293.66f, 369.99f };

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)SampleRate;
                float norm = i / (float)count;
                float env = Mathf.Clamp01(t / 0.08f) * Mathf.Exp(-t * 1.25f) * (1f - Mathf.Pow(norm, 5f));
                float mix = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    float w = c < 2 ? 0.30f : 0.18f;
                    mix += Mathf.Sin(2f * Mathf.PI * chord[c] * t) * w;
                    mix += Mathf.Sin(2f * Mathf.PI * chord[c] * 2f * t) * w * 0.25f;
                }
                data[i] = SoftClip(mix * env * 0.78f);
            }
            return data;
        }

        /// <summary>Spectral stone solidification hum.</summary>
        public static float[] GeneratePhantomSolidifySamples()
        {
            float duration = 0.32f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float f = Mathf.Lerp(220f, 330f, t);
                p1 += f / SampleRate;
                p2 += (f * 1.5f) / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * 0.75f;
                float w = Mathf.Sin(p1 * Mathf.PI * 2f) * 0.65f + Mathf.Sin(p2 * Mathf.PI * 2f) * 0.35f;
                data[i] = SoftClip(w * env * 0.52f);
            }
            return data;
        }

        /// <summary>Visceral wet flesh cleave + bone snap (light melee hit).</summary>
        public static float[] GenerateHitLightSamples()
        {
            float duration = 0.14f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(7101);
            float pSub = 0f, lp = 0f, hp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.38f);
                hp = Mathf.Lerp(hp, n, 0.10f);
                float wetSlice = (lp - hp) * Mathf.Exp(-t * 24f) * 0.72f;
                pSub += Mathf.Lerp(195f, 52f, Mathf.Pow(t, 0.5f)) / SampleRate;
                float thump = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 14f) * 0.80f;
                data[i] = SoftClip((wetSlice + thump) * 0.88f);
            }
            return data;
        }

        /// <summary>Deep Blasphemous heavy cleave: chest thud + tearing flesh + steel bite.</summary>
        public static float[] GenerateHitHeavySamples()
        {
            float duration = 0.22f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(7102);
            float pSub = 0f, pSteel = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.34f);
                pSub += Mathf.Lerp(165f, 38f, Mathf.Pow(t, 0.48f)) / SampleRate;
                pSteel += 460f / SampleRate;

                float crunch = lp * Mathf.Exp(-t * 18f) * 0.70f;
                float bass = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 9.5f) * 0.92f;
                float bite = Mathf.Sin(pSteel * Mathf.PI * 2f) * Mathf.Exp(-t * 18f) * 0.22f;
                data[i] = SoftClip((crunch + bass + bite) * 0.92f);
            }
            return data;
        }

        /// <summary>Execution / Critical cleave: crushing sub-bass + visceral wet rend + dark bronze resonance.</summary>
        public static float[] GenerateHitCritSamples()
        {
            float duration = 0.28f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(7103);
            float pSub = 0f, p1 = 0f, p2 = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.42f);
                pSub += Mathf.Lerp(185f, 34f, Mathf.Pow(t, 0.42f)) / SampleRate;
                p1 += 587.33f / SampleRate;
                p2 += 880.00f / SampleRate;

                float punch = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 8.5f) * 0.95f;
                float crack = lp * Mathf.Exp(-t * 20f) * 0.72f;
                float ring = (Mathf.Sin(p1 * Mathf.PI * 2f) * 0.55f + Mathf.Sin(p2 * Mathf.PI * 2f) * 0.45f) * Mathf.Exp(-t * 9f) * 0.32f;
                data[i] = SoftClip((punch + crack + ring) * 0.95f);
            }
            return data;
        }

        /// <summary>Heavy iron-on-iron shield deflection clang.</summary>
        public static float[] GenerateShieldClangSamples()
        {
            float duration = 0.24f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                p1 += 740f / SampleRate;
                p2 += 1185f / SampleRate;
                p3 += 1860f / SampleRate;
                float env = Mathf.Exp(-t * 12f);
                float metal = Mathf.Sin(p1 * Mathf.PI * 2f) * 0.42f
                            + Mathf.Sin(p2 * Mathf.PI * 2f) * 0.34f
                            + Mathf.Sin(p3 * Mathf.PI * 2f) * 0.24f;
                data[i] = SoftClip(metal * env * 0.80f);
            }
            return data;
        }

        /// <summary>Blasphemous Perfect Parry: deep steel ring + golden cathedral resonance.</summary>
        public static float[] GenerateParrySamples()
        {
            float duration = 0.48f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p1 = 0f, p2 = 0f, p3 = 0f, pSub = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                pSub += Mathf.Lerp(160f, 48f, t) / SampleRate;
                p1 += 587.33f / SampleRate; // D5
                p2 += 880.00f / SampleRate; // A5
                p3 += 1174.66f / SampleRate; // D6
                float thump = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 14f) * 0.68f;
                float ring = (Mathf.Sin(p1 * Mathf.PI * 2f) * 0.45f
                            + Mathf.Sin(p2 * Mathf.PI * 2f) * 0.34f
                            + Mathf.Sin(p3 * Mathf.PI * 2f) * 0.21f) * Mathf.Exp(-t * 4.8f) * 0.72f;
                data[i] = SoftClip((thump + ring) * 0.90f);
            }
            return data;
        }

        /// <summary>Heavy seismic floor slam + crumbling stone debris.</summary>
        public static float[] GenerateDiveSlamSamples()
        {
            float duration = 0.38f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(7106);
            float pSub = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.20f);
                pSub += Mathf.Lerp(135f, 30f, Mathf.Pow(t, 0.42f)) / SampleRate;
                float boom = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 6.0f) * 0.95f;
                float rubble = lp * Mathf.Exp(-t * 10f) * 0.62f;
                data[i] = SoftClip((boom + rubble) * 0.94f);
            }
            return data;
        }

        /// <summary>Subtle sharp steel glint telegraph before enemy strikes.</summary>
        public static float[] GenerateTelegraphSamples()
        {
            float duration = 0.14f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            float p = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                p += Mathf.Lerp(620f, 1120f, t) / SampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * Mathf.Exp(-t * 5.5f);
                data[i] = SoftClip(Mathf.Sin(p * Mathf.PI * 2f) * env * 0.45f);
            }
            return data;
        }

        /// <summary>Visceral arterial burst + collapsing armor on enemy death.</summary>
        public static float[] GenerateEnemyDeathSamples()
        {
            float duration = 0.34f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(7108);
            float pSub = 0f, lp = 0f, pRattle = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.28f);
                pSub += Mathf.Lerp(175f, 34f, Mathf.Pow(t, 0.46f)) / SampleRate;
                pRattle += Mathf.Lerp(320f, 110f, t) / SampleRate;

                float punch = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 7.5f) * 0.92f;
                float burst = lp * Mathf.Exp(-t * 11f) * 0.68f;
                float armor = Mathf.Sin(pRattle * Mathf.PI * 2f) * Mathf.Exp(-t * 12f) * 0.26f;
                data[i] = SoftClip((punch + burst + armor) * 0.94f);
            }
            return data;
        }

        /// <summary>Splintering wood / shattering ceramic urn.</summary>
        public static float[] GeneratePropBreakSamples()
        {
            float duration = 0.18f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(7109);
            float p = 0f, lp = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, 0.36f);
                p += Mathf.Lerp(260f, 75f, t) / SampleRate;
                float env = Mathf.Exp(-t * 15f);
                data[i] = SoftClip((lp * 0.68f + Mathf.Sin(p * Mathf.PI * 2f) * 0.42f) * env * 0.78f);
            }
            return data;
        }

        /// <summary>Signature [Q] Yankı Hücumu thunder-blink cleave.</summary>
        public static float[] GenerateEchoStrikeSamples()
        {
            float duration = 0.36f;
            int count = Mathf.CeilToInt(SampleRate * duration);
            float[] data = new float[count];
            System.Random rng = new System.Random(8181);
            float lp = 0f, pSub = 0f, pRing = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp = Mathf.Lerp(lp, n, Mathf.Lerp(0.55f, 0.12f, t));
                pSub += Mathf.Lerp(240f, 42f, Mathf.Pow(t, 0.4f)) / SampleRate;
                pRing += Mathf.Lerp(880f, 440f, t) / SampleRate;

                float boom = Mathf.Sin(pSub * Mathf.PI * 2f) * Mathf.Exp(-t * 7f) * 0.85f;
                float slash = lp * Mathf.Exp(-t * 10f) * 0.72f;
                float resonance = Mathf.Sin(pRing * Mathf.PI * 2f) * Mathf.Exp(-t * 9f) * 0.30f;
                data[i] = SoftClip((boom + slash + resonance) * 0.92f);
            }
            return data;
        }

        private static AudioClip BuildClip(string clipName, float[] samples)
        {
            AudioClip clip = AudioClip.Create(clipName, samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float SoftClip(float x)
        {
            // Smooth warm analog-style soft saturation (zero harsh digital clipping)
            if (x > 1.5f) return 0.96f;
            if (x < -1.5f) return -0.96f;
            return x / (1f + Mathf.Abs(x) * 0.35f);
        }

        public static void WriteWavFile(string absolutePath, float[] samples, int sampleRate = SampleRate)
        {
            string dir = Path.GetDirectoryName(absolutePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            using (var fs = new FileStream(absolutePath, FileMode.Create))
            using (var bw = new BinaryWriter(fs))
            {
                int dataByteLength = samples.Length * 2;
                bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
                bw.Write(36 + dataByteLength);
                bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));

                bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
                bw.Write(16);
                bw.Write((short)1); // PCM
                bw.Write((short)1); // Mono
                bw.Write(sampleRate);
                bw.Write(sampleRate * 2);
                bw.Write((short)2);
                bw.Write((short)16);

                bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
                bw.Write(dataByteLength);

                for (int i = 0; i < samples.Length; i++)
                {
                    short val = (short)Mathf.Clamp(Mathf.RoundToInt(samples[i] * 32767f), short.MinValue, short.MaxValue);
                    bw.Write(val);
                }
            }
        }
    }
}
