using System;
using System.Collections.Generic;
using UnityEngine;

namespace EMET
{
    /// <summary>
    /// Sound for the 2D section (Technical Design · audio system). Only subscribes to events; never called by other systems.
    ///   Music: timeline Music events (track name + fade-in seconds), crossfaded, seamless loops.
    ///   Ambience: ship hum; volume and low-pass drop with the "observation" value.
    ///   Footsteps: wooden floor steps, spaced by the protagonist's speed.
    ///   UI: letter chime, the swallowed key "click" when control is lost, typing.
    ///   SFX: glass cracking and shattering, doctor vanishing, breathing in the mirror (tentacle state).
    /// Slots without final assets use placeholder sounds synthesized at runtime (marked PLACEHOLDER); assigned assets are used automatically.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        [Serializable]
        public struct NamedClip { public string name; public AudioClip clip; }

        [Header("Final assets (optional; empty slots use synthesized placeholders)")]
        [SerializeField] List<NamedClip> music = new List<NamedClip>();  // ambient_gentle / ambient_sermon / ambient_fanatic / ambient_gloomy / doubt
        [SerializeField] AudioClip shipHum;
        [SerializeField] AudioClip[] footstepsWood = new AudioClip[0];
        [SerializeField] AudioClip letterChime;
        [SerializeField] AudioClip swallowedClick;
        [SerializeField] AudioClip typeTick;
        [SerializeField] AudioClip glassCrack;
        [SerializeField] AudioClip glassShatter;
        [SerializeField] AudioClip doctorVanish;
        [SerializeField] AudioClip breathing;

        [Header("Volume")]
        [SerializeField, Range(0, 1)] float musicVolume = 0.35f;
        [SerializeField, Range(0, 1)] float humVolume = 0.25f;
        [SerializeField, Range(0, 1)] float footstepVolume = 0.35f;
        [SerializeField, Range(0, 1)] float uiVolume = 0.5f;
        [SerializeField, Range(0, 1)] float typeVolume = 0.08f;
        [SerializeField, Range(0, 1)] float sfxVolume = 0.7f;

        [SerializeField] PlayerController2D player;
        [SerializeField] float stepInterval = 0.42f;   // step rate at normal speed

        AudioSource musicA, musicB, hum, steps, ui, sfx, breath;
        AudioLowPassFilter humLowPass;
        bool aIsCurrent = true;
        float fadeFrom, fadeDur, fadeT = 1f, stepTimer, typeCooldown;
        readonly Dictionary<string, AudioClip> generated = new Dictionary<string, AudioClip>();
        const int Rate = 44100;

        void Awake()
        {
            musicA = Source("Music A", loop: true);
            musicB = Source("Music B", loop: true);
            hum = Source("Ambience", loop: true);
            humLowPass = hum.gameObject.AddComponent<AudioLowPassFilter>();
            steps = Source("Footsteps", loop: false);
            ui = Source("UI", loop: false);
            sfx = Source("SFX", loop: false);
            breath = Source("Breath", loop: true);

            hum.clip = shipHum != null ? shipHum : Placeholder("hum", () => SynthHum(8f));
            hum.volume = humVolume;
            hum.Play();
        }

        AudioSource Source(string name, bool loop)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.ignoreListenerPause = true;
            return s;
        }

        void OnEnable()
        {
            GameDirector.MusicRequested += OnMusic;
            LetterSystem.Delivered += OnLetter;
            LetterView.CharTyped += OnType;
            InputGate.SwallowedPress += OnSwallowed;
            GlassWall.CrackAdvanced += OnCrack;
            GlassWall.Shattered += OnShatter;
            DialogueRunner.TagRaised += OnTag;
            Mirror.Opened += OnMirrorOpened;
            Mirror.Closed += OnMirrorClosed;
        }

        void OnDisable()
        {
            GameDirector.MusicRequested -= OnMusic;
            LetterSystem.Delivered -= OnLetter;
            LetterView.CharTyped -= OnType;
            InputGate.SwallowedPress -= OnSwallowed;
            GlassWall.CrackAdvanced -= OnCrack;
            GlassWall.Shattered -= OnShatter;
            DialogueRunner.TagRaised -= OnTag;
            Mirror.Opened -= OnMirrorOpened;
            Mirror.Closed -= OnMirrorClosed;
        }

        // ---------------- Events ----------------
        void OnMusic(string track, float fade)
        {
            var clip = FindMusic(track);
            if (clip == null) return;
            var next = aIsCurrent ? musicB : musicA;
            if ((aIsCurrent ? musicA : musicB).clip == clip) return;
            aIsCurrent = !aIsCurrent;
            next.clip = clip;
            next.volume = 0f;
            next.Play();
            fadeFrom = 0f; fadeDur = Mathf.Max(0.1f, fade); fadeT = 0f;
        }

        void OnLetter(int n) => ui.PlayOneShot(letterChime != null ? letterChime : Placeholder("chime", SynthChime), uiVolume);
        void OnSwallowed() => ui.PlayOneShot(swallowedClick != null ? swallowedClick : Placeholder("click", SynthClick), uiVolume * 0.5f);
        void OnCrack(int frame) => sfx.PlayOneShot(glassCrack != null ? glassCrack : Placeholder("crack", SynthCrack), sfxVolume * (0.5f + frame * 0.1f));
        void OnShatter() => sfx.PlayOneShot(glassShatter != null ? glassShatter : Placeholder("shatter", SynthShatter), sfxVolume);

        void OnType()
        {
            if (typeCooldown > 0f) return;
            typeCooldown = 0.045f;
            ui.PlayOneShot(typeTick != null ? typeTick : Placeholder("tick", SynthTick), typeVolume);
        }

        void OnTag(string tag)
        {
            if (tag == "doctor_vanish")
                sfx.PlayOneShot(doctorVanish != null ? doctorVanish : Placeholder("vanish", SynthVanish), sfxVolume * 0.6f);
        }

        void OnMirrorOpened(int state)
        {
            if (state != 5 || !MirrorCloseup.MutationsOn) return;   // tentacles off for now, breathing goes with them
            breath.clip = breathing != null ? breathing : Placeholder("breath", SynthBreath);
            breath.volume = sfxVolume * 0.5f;
            breath.Play();
        }

        void OnMirrorClosed() => breath.Stop();

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            typeCooldown -= dt;

            // Music crossfade
            if (fadeT < 1f)
            {
                fadeT = Mathf.Min(1f, fadeT + dt / fadeDur);
                var cur = aIsCurrent ? musicA : musicB;
                var old = aIsCurrent ? musicB : musicA;
                cur.volume = Mathf.Lerp(fadeFrom, musicVolume, fadeT);
                old.volume = musicVolume * (1f - fadeT);
                if (fadeT >= 1f) old.Stop();
            }

            // Observation: the hum gets quieter and duller
            float obs = Observation.Value;
            hum.volume = humVolume * Mathf.Lerp(0.4f, 1f, obs);
            humLowPass.cutoffFrequency = Mathf.Lerp(600f, 5000f, obs);

            // Footsteps
            if (player != null && player.Speed01 > 0.2f && player.GetComponent<SpriteRenderer>().enabled)
            {
                stepTimer -= dt;
                if (stepTimer <= 0f)
                {
                    stepTimer = stepInterval / Mathf.Max(0.3f, player.Speed01);
                    var clip = footstepsWood != null && footstepsWood.Length > 0
                        ? footstepsWood[UnityEngine.Random.Range(0, footstepsWood.Length)]
                        : Placeholder("step", SynthStep);
                    steps.pitch = UnityEngine.Random.Range(0.92f, 1.08f);
                    steps.PlayOneShot(clip, footstepVolume);
                }
            }
            else stepTimer = 0.05f;
        }

        AudioClip FindMusic(string track)
        {
            if (string.IsNullOrEmpty(track)) return null;
            foreach (var m in music) if (m.name == track && m.clip != null) return m.clip;
            return Placeholder("music_" + track, () => SynthPad(track));
        }

        // ---------------- PLACEHOLDER: procedural synthesis ----------------
        AudioClip Placeholder(string key, Func<AudioClip> make)
        {
            if (!generated.TryGetValue(key, out var c)) { c = make(); c.name = "PLACEHOLDER_" + key; generated[key] = c; }
            return c;
        }

        static AudioClip Make(string name, float seconds, Func<float, float> f)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(f(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Sin(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);

        /// <summary>Hum: 55 Hz plus overtones; periods divide the length exactly, so the loop is seamless.</summary>
        static AudioClip SynthHum(float len) => Make("hum", len, t =>
            (0.5f * Sin(55f, t) + 0.25f * Sin(110f, t) + 0.1f * Sin(165f, t)) * (0.8f + 0.2f * Sin(1f / len * 2f, t)) * 0.6f);

        /// <summary>One chord per mood, a slowly swelling sine bed. Integer hertz + 16 s length guarantee a seamless loop.</summary>
        static AudioClip SynthPad(string track)
        {
            float[] chord = track switch
            {
                "ambient_gentle" => new[] { 131f, 165f, 196f, 262f },   // C major
                "ambient_sermon" => new[] { 131f, 175f, 196f, 262f },   // sus4, like a chant
                "ambient_fanatic" => new[] { 139f, 175f, 208f, 277f },  // a semitone up, tense
                "ambient_gloomy" => new[] { 110f, 131f, 165f, 220f },   // A minor
                "doubt" => new[] { 110f, 117f, 165f, 233f },            // minor-second friction
                _ => new[] { 131f, 196f },
            };
            const float len = 16f;
            return Make("pad_" + track, len, t =>
            {
                float s = 0f;
                for (int i = 0; i < chord.Length; i++)
                {
                    float swell = 0.6f + 0.4f * Mathf.Sin(2f * Mathf.PI * (t / len) * (i % 2 == 0 ? 1 : 2) + i);
                    s += Sin(chord[i], t) * swell;
                }
                return s / chord.Length * 0.5f;
            });
        }

        static AudioClip SynthChime() => Make("chime", 1.2f, t =>
            (Sin(880f, t) * Mathf.Exp(-t * 4f) + (t > 0.12f ? Sin(1320f, t) * Mathf.Exp(-(t - 0.12f) * 4f) : 0f)) * 0.4f);

        static AudioClip SynthClick() => Make("click", 0.03f, t => (Hash(t) * 2f - 1f) * Mathf.Exp(-t * 300f) * 0.6f);
        static AudioClip SynthTick() => Make("tick", 0.02f, t => Sin(2400f, t) * Mathf.Exp(-t * 400f) * 0.5f);
        static AudioClip SynthStep() => Make("step", 0.12f, t => (Sin(90f, t) * 0.7f + (Hash(t) * 2f - 1f) * 0.3f) * Mathf.Exp(-t * 40f) * 0.7f);
        static AudioClip SynthCrack() => Make("crack", 0.25f, t => (Hash(t) * 2f - 1f) * Mathf.Exp(-t * 25f) * (Sin(3000f, t) > 0.6f ? 1f : 0.4f) * 0.7f);
        static AudioClip SynthShatter() => Make("shatter", 1.6f, t =>
            ((Hash(t) * 2f - 1f) * Mathf.Exp(-t * 3f) * 0.6f + Sin(2093f, t) * Mathf.Exp(-t * 2f) * 0.15f + Sin(3136f, t) * Mathf.Exp(-t * 2.5f) * 0.1f));
        static AudioClip SynthVanish() => Make("vanish", 3.5f, t => Sin(660f - t * 120f, t) * Mathf.Exp(-t * 0.9f) * 0.3f);
        static AudioClip SynthBreath() => Make("breath", 4f, t => (Hash(t) * 2f - 1f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * t / 2f)), 2f) * 0.25f);

        static float Hash(float t)
        {
            float x = Mathf.Sin(t * 12.9898f * 1000f) * 43758.5453f;
            return x - Mathf.Floor(x);
        }
    }
}
