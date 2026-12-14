using UnityEngine;

namespace RoadforHead.Core
{
    public enum GothicMusicTrack
    {
        Exploration = 0,
        ForgeCitadel = 1,
        BossBattle = 2
    }

    /// <summary>
    /// Procedural Dark-Gothic Soundtrack Engine (D Phrygian & D Harmonic Minor).
    /// Synthesizes 3 seamless looping orchestral/organ tracks (Exploration, Forge/Citadel, Boss Battle)
    /// and crossfades smoothly as the player traverses biomes or enters Boss Arenas.
    /// </summary>
    public class GothicMusicManager : MonoBehaviour
    {
        public static GothicMusicManager Instance { get; private set; }

        [Range(0f, 1f)]
        public float masterVolume = 0.34f;
        public float crossfadeSeconds = 1.25f;
        public float forgeZoneStartX = 240f;

        private AudioSource _srcA;
        private AudioSource _srcB;
        private bool _usingA = true;
        private float _fadeT = 1f;

        private AudioClip _explorationClip;
        private AudioClip _forgeClip;
        private AudioClip _bossClip;

        private GothicMusicTrack _currentTrack = GothicMusicTrack.Exploration;
        private bool _bossOverride;
        private Transform _playerTf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;

            _srcA = gameObject.AddComponent<AudioSource>();
            _srcB = gameObject.AddComponent<AudioSource>();
            ConfigureSource(_srcA);
            ConfigureSource(_srcB);

            _explorationClip = BuildExplorationTrack();
            _forgeClip = BuildForgeCitadelTrack();
            _bossClip = BuildBossBattleTrack();

            _srcA.clip = _explorationClip;
            _srcA.volume = masterVolume;
            _srcA.Play();
            _usingA = true;
            _fadeT = 1f;
        }

        private static void ConfigureSource(AudioSource src)
        {
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.priority = 16;
            src.volume = 0f;
        }

        public static void SetBossMusic(bool active)
        {
            if (Instance == null) return;
            Instance._bossOverride = active;
            if (active)
                Instance.SwitchTrack(GothicMusicTrack.BossBattle);
            else
                Instance.EvaluateZoneTrack();
        }

        private void Update()
        {
            if (!_bossOverride)
            {
                if (_playerTf == null)
                {
                    GameObject p = GameObject.FindGameObjectWithTag("Player");
                    if (p != null) _playerTf = p.transform;
                }
                if (_playerTf != null)
                {
                    GothicMusicTrack desired = _playerTf.position.x >= forgeZoneStartX
                        ? GothicMusicTrack.ForgeCitadel
                        : GothicMusicTrack.Exploration;
                    if (desired != _currentTrack)
                        SwitchTrack(desired);
                }
            }

            if (_fadeT < 1f)
            {
                _fadeT = Mathf.MoveTowards(_fadeT, 1f, Time.unscaledDeltaTime / Mathf.Max(0.2f, crossfadeSeconds));
                AudioSource activeSrc = _usingA ? _srcA : _srcB;
                AudioSource prevSrc = _usingA ? _srcB : _srcA;
                activeSrc.volume = Mathf.Lerp(0f, masterVolume, _fadeT);
                prevSrc.volume = Mathf.Lerp(masterVolume, 0f, _fadeT);
                if (_fadeT >= 1f && prevSrc.isPlaying)
                    prevSrc.Stop();
            }
        }

        private void EvaluateZoneTrack()
        {
            if (_playerTf != null && _playerTf.position.x >= forgeZoneStartX)
                SwitchTrack(GothicMusicTrack.ForgeCitadel);
            else
                SwitchTrack(GothicMusicTrack.Exploration);
        }

        private void SwitchTrack(GothicMusicTrack track)
        {
            if (track == _currentTrack) return;
            _currentTrack = track;

            AudioClip clip = track == GothicMusicTrack.BossBattle ? _bossClip
                           : track == GothicMusicTrack.ForgeCitadel ? _forgeClip
                           : _explorationClip;
            if (clip == null) return;

            _usingA = !_usingA;
            AudioSource nextSrc = _usingA ? _srcA : _srcB;
            nextSrc.clip = clip;
            nextSrc.volume = 0f;
            nextSrc.Play();
            _fadeT = 0f;
        }

        // =========================================================================
        // TRACK 1: EXPLORATION (Haunting D-Phrygian Cathedral Organ + Plucked Lute)
        // =========================================================================
        private static AudioClip BuildExplorationTrack()
        {
            const int sr = 22050;
            const float bpm = 72f;
            const int beats = 16; // 4 bars of 4/4 -> 13.333s seamless loop
            float dur = beats * (60f / bpm);
            int total = Mathf.RoundToInt(dur * sr);
            float[] buf = new float[total];

            // Bar chords: Dm -> Eb -> C -> A7 (dark Spanish/Blasphemous Phrygian cadence!)
            float[] bassRoots = { 73.42f, 77.78f, 65.41f, 55.00f }; // D2, Eb2, C2, A1
            // Plucked arpeggio eighth-notes (32 steps across 4 bars)
            float[] arpNotes =
            {
                293.66f, 349.23f, 440.00f, 349.23f, 311.13f, 349.23f, 440.00f, 349.23f, // Bar 1 Dm
                311.13f, 392.00f, 466.16f, 392.00f, 349.23f, 392.00f, 466.16f, 392.00f, // Bar 2 Eb
                261.63f, 329.63f, 392.00f, 329.63f, 293.66f, 329.63f, 392.00f, 329.63f, // Bar 3 C
                220.00f, 277.18f, 329.63f, 349.23f, 329.63f, 277.18f, 220.00f, 277.18f  // Bar 4 A7
            };

            float stepDur = dur / arpNotes.Length;
            float lp = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                int bar = Mathf.Clamp((int)(t / (dur * 0.25f)), 0, 3);
                float barT = (t % (dur * 0.25f)) / (dur * 0.25f);
                float root = bassRoots[bar];

                // Deep warm pipe-organ drone with fifth & octave
                float organEnv = 0.78f + 0.22f * Mathf.Sin(barT * Mathf.PI);
                float organ = (Mathf.Sin(2f * Mathf.PI * root * t) * 0.45f
                             + Mathf.Sin(2f * Mathf.PI * root * 2f * t) * 0.28f
                             + Mathf.Sin(2f * Mathf.PI * root * 3f * t) * 0.14f) * organEnv;

                // Soft plucked dark nylon/lute arpeggio
                int stepIdx = Mathf.Clamp((int)(t / stepDur), 0, arpNotes.Length - 1);
                float localT = t - stepIdx * stepDur;
                float fArp = arpNotes[stepIdx];
                float pluckEnv = Mathf.Clamp01(localT / 0.008f) * Mathf.Exp(-localT * 6.2f);
                float pluck = (Mathf.Sin(2f * Mathf.PI * fArp * localT) * 0.65f
                             + Mathf.Sin(2f * Mathf.PI * fArp * 2f * localT) * 0.24f
                             + Mathf.Sin(2f * Mathf.PI * fArp * 3f * localT) * 0.11f) * pluckEnv * 0.42f;

                // Subtle haunting cello choir shimmer on beats 1 and 9
                float padFreq = bar < 2 ? 440.00f : (bar == 2 ? 392.00f : 329.63f);
                float pad = Mathf.Sin(2f * Mathf.PI * padFreq * t) * 0.10f * (0.5f + 0.5f * Mathf.Sin(t * 1.4f));

                float raw = (organ * 0.48f + pluck + pad) * 0.72f;
                lp = Mathf.Lerp(lp, raw, 0.28f);
                buf[i] = Mathf.Clamp(lp, -0.92f, 0.92f);
            }

            ApplyLoopCrossfade(buf, 512);
            AudioClip clip = AudioClip.Create("bgm_gothic_exploration", total, 1, sr, false);
            clip.SetData(buf, 0);
            return clip;
        }

        // =========================================================================
        // TRACK 2: FORGE & CITADEL (Brooding Bronze Ostinato + Deep Kettle Pulse)
        // =========================================================================
        private static AudioClip BuildForgeCitadelTrack()
        {
            const int sr = 22050;
            const float bpm = 92f;
            const int beats = 16; // ~10.43s seamless loop
            float dur = beats * (60f / bpm);
            int total = Mathf.RoundToInt(dur * sr);
            float[] buf = new float[total];

            float[] ostinato =
            {
                73.42f, 73.42f, 110.00f, 73.42f, 77.78f, 73.42f, 110.00f, 116.54f,
                73.42f, 73.42f, 110.00f, 73.42f, 87.31f, 82.41f, 77.78f, 65.41f
            };
            float[] highChoir = { 293.66f, 311.13f, 349.23f, 277.18f }; // D4 - Eb4 - F4 - C#4

            float stepDur = dur / ostinato.Length;
            float lp = 0f;

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                int step = Mathf.Clamp((int)(t / stepDur), 0, ostinato.Length - 1);
                float localT = t - step * stepDur;
                int bar = Mathf.Clamp(step / 4, 0, 3);

                float fBass = ostinato[step];
                float bassEnv = Mathf.Clamp01(localT / 0.012f) * Mathf.Exp(-localT * 3.4f);
                float saw = ((fBass * t) - Mathf.Floor(fBass * t)) * 2f - 1f;
                float bass = (Mathf.Sin(2f * Mathf.PI * fBass * t) * 0.65f + saw * 0.25f) * bassEnv * 0.56f;

                // Deep anvil / kettle drum pulse on every second beat
                float drum = 0f;
                if (step % 2 == 0)
                {
                    float df = Mathf.Lerp(95f, 38f, Mathf.Clamp01(localT * 6f));
                    drum = Mathf.Sin(2f * Mathf.PI * df * localT) * Mathf.Exp(-localT * 12f) * 0.42f;
                }

                // Eerie gothic cathedral choir pad
                float fc = highChoir[bar];
                float choir = (Mathf.Sin(2f * Mathf.PI * fc * t) * 0.60f
                             + Mathf.Sin(2f * Mathf.PI * fc * 1.5f * t) * 0.25f) * 0.16f;

                float raw = (bass + drum + choir) * 0.78f;
                lp = Mathf.Lerp(lp, raw, 0.24f);
                buf[i] = Mathf.Clamp(lp, -0.92f, 0.92f);
            }

            ApplyLoopCrossfade(buf, 512);
            AudioClip clip = AudioClip.Create("bgm_gothic_forge_citadel", total, 1, sr, false);
            clip.SetData(buf, 0);
            return clip;
        }

        // =========================================================================
        // TRACK 3: BOSS BATTLE (Driving 128 BPM D-Harmonic-Minor Organ + War Drums)
        // =========================================================================
        private static AudioClip BuildBossBattleTrack()
        {
            const int sr = 22050;
            const float bpm = 128f;
            const int beats = 32; // 8 bars of 4/4 -> 15.0s seamless high-intensity loop
            float dur = beats * (60f / bpm);
            int total = Mathf.RoundToInt(dur * sr);
            float[] buf = new float[total];

            // 32 quarter-note bass gallop roots (Dm -> Bb -> Gm -> A7 x2)
            float[] bassProg = { 73.42f, 73.42f, 58.27f, 55.00f, 73.42f, 65.41f, 58.27f, 55.00f };
            // Dramatic Castlevania / Blasphemous cathedral organ lead (32 eighth-note half-measures -> 64 steps)
            float[] lead =
            {
                293.66f, 0f, 349.23f, 440.00f, 466.16f, 440.00f, 349.23f, 329.63f,
                293.66f, 0f, 440.00f, 0f, 523.25f, 466.16f, 440.00f, 349.23f,
                466.16f, 0f, 440.00f, 392.00f, 349.23f, 392.00f, 440.00f, 349.23f,
                329.63f, 277.18f, 329.63f, 440.00f, 554.37f, 0f, 440.00f, 329.63f,

                587.33f, 0f, 523.25f, 466.16f, 440.00f, 466.16f, 523.25f, 440.00f,
                523.25f, 0f, 466.16f, 440.00f, 392.00f, 349.23f, 392.00f, 440.00f,
                466.16f, 523.25f, 587.33f, 523.25f, 466.16f, 440.00f, 392.00f, 349.23f,
                329.63f, 440.00f, 554.37f, 587.33f, 659.25f, 554.37f, 440.00f, 0f
            };

            float eighthDur = dur / lead.Length;
            float lp = 0f;
            System.Random rng = new System.Random(666);

            for (int i = 0; i < total; i++)
            {
                float t = i / (float)sr;
                int step = Mathf.Clamp((int)(t / eighthDur), 0, lead.Length - 1);
                float localT = t - step * eighthDur;
                int bar = Mathf.Clamp(step / 8, 0, bassProg.Length - 1);

                // Driving low brass/strings eighth-note chug
                float fBass = bassProg[bar] * ((step % 2 == 1) ? 2f : 1f);
                float sawBass = ((fBass * t) - Mathf.Floor(fBass * t)) * 2f - 1f;
                float bassEnv = Mathf.Clamp01(localT / 0.008f) * Mathf.Exp(-localT * 6.5f);
                float bass = (Mathf.Sin(2f * Mathf.PI * fBass * t) * 0.55f + sawBass * 0.38f) * bassEnv * 0.48f;

                // Cathedral organ lead melody
                float fLead = lead[step];
                float organLead = 0f;
                if (fLead > 1f)
                {
                    float lEnv = Mathf.Clamp01(localT / 0.010f) * Mathf.Exp(-localT * 3.2f);
                    organLead = (Mathf.Sin(2f * Mathf.PI * fLead * t) * 0.56f
                               + Mathf.Sin(2f * Mathf.PI * fLead * 2f * t) * 0.28f
                               + Mathf.Sin(2f * Mathf.PI * fLead * 3f * t) * 0.14f) * lEnv * 0.36f;
                }

                // War-drum timpani kick on beats 0, 2, 4, 6 + crisp snare brush on beats 2, 6
                float drum = 0f;
                if (step % 2 == 0)
                {
                    float kf = Mathf.Lerp(115f, 40f, Mathf.Clamp01(localT * 10f));
                    drum += Mathf.Sin(2f * Mathf.PI * kf * localT) * Mathf.Exp(-localT * 14f) * 0.44f;
                }
                if (step % 4 == 2)
                {
                    float sn = (float)(rng.NextDouble() * 2.0 - 1.0);
                    drum += sn * Mathf.Exp(-localT * 24f) * 0.22f;
                }

                float raw = (bass + organLead + drum) * 0.80f;
                lp = Mathf.Lerp(lp, raw, 0.30f);
                buf[i] = Mathf.Clamp(lp, -0.94f, 0.94f);
            }

            ApplyLoopCrossfade(buf, 512);
            AudioClip clip = AudioClip.Create("bgm_gothic_boss", total, 1, sr, false);
            clip.SetData(buf, 0);
            return clip;
        }

        private static void ApplyLoopCrossfade(float[] samples, int fadeLen)
        {
            int n = samples.Length;
            int len = Mathf.Min(fadeLen, n / 4);
            for (int i = 0; i < len; i++)
            {
                float w = i / (float)len;
                samples[i] *= w;
                samples[n - 1 - i] *= w;
            }
        }
    }
}
