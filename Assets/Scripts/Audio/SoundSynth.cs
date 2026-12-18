using System;
using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Builds every sound effect from simple waveforms and noise, so the prototype needs no audio files.
    /// Each sound is a few lines: tweak the numbers to change how it sounds.
    /// </summary>
    public static class SoundSynth
    {
        const int Rate = 44100;
        static System.Random rng = new System.Random(1234);

        public static Dictionary<Sound, AudioClip> MakeAll()
        {
            return new Dictionary<Sound, AudioClip>
            {
                // Bow twang: a fast falling tone plus a click of string noise.
                { Sound.ArrowShot, Make("ArrowShot", 0.16f, (t, d) =>
                    Sine(Sweep(t, 900f, 280f, 0.12f)) * Decay(t, 18f) * 0.6f + Noise() * Decay(t, 90f) * 0.5f) },

                // Cannon: deep falling boom with a burst of rumble.
                { Sound.CannonShot, Make("CannonShot", 0.5f, (t, d) =>
                    Sine(Sweep(t, 150f, 38f, 0.35f)) * Decay(t, 7f) * 0.9f + LowNoise(0.08f) * Decay(t, 10f) * 0.8f) },

                // Arrow hit: a short dull tick.
                { Sound.Hit, Make("Hit", 0.06f, (t, d) =>
                    LowNoise(0.35f) * Decay(t, 60f) * 0.7f + Sine(Sweep(t, 400f, 200f, 0.05f)) * Decay(t, 50f) * 0.4f) },

                // Cannonball lands: crunchy low noise.
                { Sound.Explosion, Make("Explosion", 0.45f, (t, d) =>
                    LowNoise(0.05f) * Decay(t, 8f) * 1.0f + Sine(Sweep(t, 90f, 30f, 0.3f)) * Decay(t, 9f) * 0.6f) },

                // Monster pops: a squelchy falling blip.
                { Sound.MonsterDie, Make("MonsterDie", 0.2f, (t, d) =>
                    Square(Sweep(t, 520f, 110f, 0.18f)) * Decay(t, 14f) * 0.35f + LowNoise(0.2f) * Decay(t, 30f) * 0.4f) },

                // City hit: low thud plus a sour buzz.
                { Sound.CityHit, Make("CityHit", 0.45f, (t, d) =>
                    Sine(Sweep(t, 110f, 55f, 0.3f)) * Decay(t, 8f) * 0.8f
                    + (Square(155f * t) + Square(164f * t)) * Decay(t, 9f) * 0.12f) },

                // Building: two wooden knocks.
                { Sound.Build, Make("Build", 0.28f, (t, d) =>
                    Knock(t, 0f, 330f) + Knock(t, 0.11f, 440f)) },

                // Upgrade: rising sparkle arpeggio.
                { Sound.Upgrade, Make("Upgrade", 0.5f, (t, d) =>
                    Note(t, 0.00f, 523f) + Note(t, 0.08f, 659f) + Note(t, 0.16f, 784f) + Note(t, 0.24f, 1047f, 0.3f)) },

                // Sell: coin ding.
                { Sound.Sell, Make("Sell", 0.4f, (t, d) =>
                    Note(t, 0f, 1319f, 0.4f, 9f) + Note(t, 0.07f, 1760f, 0.4f, 8f)) },

                // Can't do that: low double buzz.
                { Sound.Denied, Make("Denied", 0.25f, (t, d) =>
                    Square(140f * t) * (Window(t, 0f, 0.09f) + Window(t, 0.12f, 0.21f)) * 0.18f) },

                // UI click.
                { Sound.Click, Make("Click", 0.04f, (t, d) =>
                    Sine(1800f * t) * Decay(t, 120f) * 0.4f) },

                // Wave start: a war horn.
                { Sound.WaveStart, Make("WaveStart", 1.0f, (t, d) => Horn(t, d)) },

                // Wave cleared: bright chime up a major chord.
                { Sound.WaveClear, Make("WaveClear", 0.9f, (t, d) =>
                    Note(t, 0f, 523f) + Note(t, 0.1f, 659f) + Note(t, 0.2f, 784f) + Note(t, 0.3f, 1047f, 0.5f, 4f)) },

                // Win: short fanfare.
                { Sound.Win, Make("Win", 1.6f, (t, d) =>
                    Brass(t, 0f, 392f, 0.15f) + Brass(t, 0.16f, 523f, 0.15f) + Brass(t, 0.32f, 659f, 0.15f)
                    + Brass(t, 0.5f, 784f, 0.9f) + Brass(t, 0.5f, 523f, 0.9f) * 0.6f) },

                // Lose: slow sad descent.
                { Sound.Lose, Make("Lose", 1.8f, (t, d) =>
                    Brass(t, 0f, 392f, 0.35f) + Brass(t, 0.4f, 311f, 0.35f) + Brass(t, 0.8f, 262f, 0.9f) + Brass(t, 0.8f, 196f, 0.9f) * 0.6f) },

                // Sniper: a sharp crack of the longbow with a whistle.
                { Sound.SniperShot, Make("SniperShot", 0.3f, (t, d) =>
                    Noise() * Decay(t, 70f) * 0.7f + Sine(Sweep(t, 1400f, 700f, 0.25f)) * Decay(t, 9f) * 0.4f) },

                // Trebuchet: a creaking wooden swing then a whoosh.
                { Sound.BoulderThrow, Make("BoulderThrow", 0.55f, (t, d) =>
                    Square(Sweep(t, 60f, 90f, 0.15f)) * Window(t, 0f, 0.12f) * Decay(t, 10f) * 0.3f
                    + LowNoise(0.15f) * Mathf.Sin(Mathf.Clamp01(t / 0.5f) * Mathf.PI) * 0.6f) },

                // Arcane bolt: a soft shimmering blip.
                { Sound.MagicCast, Make("MagicCast", 0.3f, (t, d) =>
                    (Sine(Sweep(t, 700f, 1400f, 0.25f)) * 0.6f + Sine(1800f * t + Mathf.Sin(t * 60f)) * 0.2f) * Decay(t, 9f)) },

                // Fireball: a breathy roar.
                { Sound.FireCast, Make("FireCast", 0.45f, (t, d) =>
                    LowNoise(0.25f) * Mathf.Clamp01(t / 0.03f) * Decay(t, 6f) * 0.9f + Sine(Sweep(t, 220f, 120f, 0.4f)) * Decay(t, 8f) * 0.3f) },

                // Lightning: crackling buzz.
                { Sound.Zap, Make("Zap", 0.3f, (t, d) =>
                    (Square(t * 95f) * 0.3f + Noise() * 0.6f) * (Mathf.Sin(t * 260f) > 0f ? 1f : 0.3f) * Decay(t, 10f)) },

                // Water: a bloop then a splash.
                { Sound.Splash, Make("Splash", 0.4f, (t, d) =>
                    Sine(Sweep(t, 300f, 900f, 0.08f)) * Window(t, 0f, 0.08f) * 0.5f + LowNoise(0.4f) * Decay(Mathf.Max(0f, t - 0.05f), 9f) * 0.5f) },

                // Boss warning: low drum hits under a deep, dissonant horn.
                { Sound.BossWarning, Make("BossWarning", 2.6f, (t, d) =>
                    Drum(t, 0f) + Drum(t, 0.45f) + Drum(t, 0.9f)
                    + (Saw(98f * t) * 0.35f + Saw(104f * t) * 0.3f + Sine(49f * t) * 0.5f) * Mathf.Clamp01((t - 1.1f) / 0.2f) * Mathf.Clamp01((d - t) / 0.4f) * 0.6f) },
            };
        }

        static float Drum(float t, float start)
        {
            float u = t - start;
            if (u < 0f || u > 0.5f) return 0f;
            return (Mathf.Sin(2f * Mathf.PI * (70f * u - 40f * u * u)) * 0.9f + LowNoise(0.1f) * 0.4f) * Decay(u, 9f);
        }

        // ---------- Building blocks ----------

        static AudioClip Make(string name, float seconds, Func<float, float, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * Rate);
            var data = new float[n];
            phase = 0;
            float peak = 0.0001f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float v = sample(t, seconds);
                // Short fade in and out so clips never click.
                v *= Mathf.Clamp01(t / 0.003f) * Mathf.Clamp01((seconds - t) / 0.02f);
                data[i] = v;
                peak = Mathf.Max(peak, Mathf.Abs(v));
            }
            // Normalise loudness; per-sound volume is set in Sfx.
            float gain = 0.9f / peak;
            for (int i = 0; i < n; i++) data[i] *= gain;

            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // Phase accumulator for sweeps (Make resets it for each clip).
        static double phase;
        static float lastT = -1f;

        /// <summary>Phase (in cycles) of a tone sliding from f0 to f1 over 'time' seconds.</summary>
        static float Sweep(float t, float f0, float f1, float time)
        {
            float f = Mathf.Lerp(f0, f1, Mathf.Clamp01(t / time));
            if (t <= 0f || t < lastT) phase = 0;
            phase += f / Rate;
            lastT = t;
            return (float)phase;
        }

        static float Sine(float cycles) => Mathf.Sin(cycles * 2f * Mathf.PI);
        static float Square(float cycles) => (cycles % 1f) < 0.5f ? 1f : -1f;
        static float Saw(float cycles) => (cycles % 1f) * 2f - 1f;
        static float Triangle(float cycles) => 1f - 4f * Mathf.Abs((cycles % 1f) - 0.5f);
        static float Decay(float t, float rate) => Mathf.Exp(-t * rate);
        static float Window(float t, float a, float b) => t >= a && t < b ? 1f : 0f;
        static float Noise() => (float)(rng.NextDouble() * 2.0 - 1.0);

        static float lowNoiseState;
        /// <summary>Noise with the highs smoothed off; smaller 'smooth' is darker.</summary>
        static float LowNoise(float smooth)
        {
            lowNoiseState += (Noise() - lowNoiseState) * smooth;
            return lowNoiseState * 2.5f;
        }

        static float Knock(float t, float start, float freq)
        {
            float u = t - start;
            if (u < 0f) return 0f;
            return (Triangle(freq * u) * 0.6f + Noise() * 0.3f) * Decay(u, 35f);
        }

        static float Note(float t, float start, float freq, float length = 0.25f, float decay = 6f)
        {
            float u = t - start;
            if (u < 0f || u > length + 0.4f) return 0f;
            return (Sine(freq * u) * 0.7f + Triangle(freq * 2f * u) * 0.15f) * Decay(u, decay) * 0.5f;
        }

        static float Brass(float t, float start, float freq, float length)
        {
            float u = t - start;
            if (u < 0f || u > length + 0.15f) return 0f;
            float env = Mathf.Clamp01(u / 0.03f) * (u > length ? Decay(u - length, 25f) : 1f);
            float vib = 1f + 0.006f * Mathf.Sin(u * 2f * Mathf.PI * 5.5f);
            return (Saw(freq * vib * u) * 0.5f + Sine(freq * u) * 0.5f) * env * 0.3f;
        }

        static float Horn(float t, float d)
        {
            float env = Mathf.Clamp01(t / 0.12f) * Mathf.Clamp01((d - t) / 0.3f);
            float f = 196f * (1f + 0.04f * Mathf.Clamp01(t / 0.2f)); // bends up into the note
            float vib = 1f + 0.008f * Mathf.Sin(t * 2f * Mathf.PI * 5f);
            float tone = Saw(f * vib * t) * 0.45f + Saw(f * 1.005f * t) * 0.3f + Sine(f * 0.5f * t) * 0.4f;
            return tone * env * 0.5f;
        }
    }
}
