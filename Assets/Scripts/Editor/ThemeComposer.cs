using System;
using System.Collections.Generic;
using System.IO;

namespace MonsterAttackTD.EditorTools
{
    /// <summary>
    /// Writes and performs the title screen music, "The Hunt Sets Out": an original tune in D Dorian,
    /// in the 6/8 lilt of a medieval dance. Everything is synthesised here (hunting horns, recorder, lute,
    /// fiddle, hurdy-gurdy drone and frame drum), so there are no samples and nothing to license.
    /// It is saved as a WAV because rendering a minute of music at startup would slow the web version's loading.
    /// Change the notes below, then use the menu: Monster Attack TD > Render Title Music.
    /// </summary>
    public static class ThemeComposer
    {
        public const string OutputPath = "Assets/Resources/Music/TitleTheme.wav";

        const int Rate = 32000;
        const double BeatsPerMinute = 92;                       // dotted quarters; two to a bar
        const double Eighth = 60.0 / BeatsPerMinute / 3.0;
        const double Bar = Eighth * 6;
        const double Tail = 3.5;                                // the last notes ring out before the loop

        // ---------- The tune: "note:eighths", six eighths to a bar, r is a rest ----------

        const string HornCall =
            "D4:3 A4:2 A4:1 | D5:5 r:1 | A4:2 A4:1 D5:2 A4:1 | A4:5 r:1";
        const string VerseTune =
            "A4:2 D5:1 D5:2 E5:1 | F5:2 G5:1 A5:3 | G5:2 E5:1 C5:2 D5:1 | E5:2 F5:1 E5:3 | " +
            "A4:2 D5:1 D5:2 E5:1 | F5:2 G5:1 A5:2 B5:1 | A5:1 G5:1 F5:1 E5:2 C5:1 | D5:5 r:1";
        const string VerseHarmony =
            "F4:3 F4:3 | A4:3 C5:3 | C5:3 G4:3 | C5:3 C5:3 | F4:3 F4:3 | A4:3 C5:3 | C5:3 G4:3 | A4:5 r:1";
        const string ChorusTune =
            "D6:3 C6:2 A5:1 | A5:2 F5:1 F5:1 G5:1 A5:1 | C6:3 G5:2 E5:1 | G5:2 A5:1 B5:3 | " +
            "D6:2 C6:1 A5:2 C6:1 | A5:2 G5:1 F5:3 | A5:1 G5:1 F5:1 E5:2 C5:1 | D5:5 r:1";
        const string ChorusHorns =
            "D4:6 | F4:3 A4:3 | G4:6 | G4:3 D5:3 | D4:3 A4:3 | F4:3 A4:3 | G4:3 G4:3 | D4:5 r:1";
        const string Ending =
            "A4:2 D5:1 D5:2 E5:1 | F5:2 E5:1 D5:3 | A4:2 C5:1 E5:2 C5:1 | D5:6";

        static readonly string[] IntroChords = { "D", "D", "D", "D" };
        static readonly string[] VerseChords = { "Dm", "F", "C", "Am", "Dm", "F", "C", "D" };
        static readonly string[] ChorusChords = { "Dm", "F", "C", "G", "Dm", "F", "C", "D" };
        static readonly string[] EndChords = { "Dm", "Dm", "Am", "D" };

        // ---------- The performance ----------

        static float[] left, right, sendLeft, sendRight;
        static Random rng;

        /// <summary>Performs the whole piece. Returns interleaved stereo samples.</summary>
        public static float[] Perform(out int rate)
        {
            rate = Rate;
            rng = new Random(1348);
            const int bars = 4 + 8 + 8 + 8 + 8 + 8 + 4;
            int n = (int)((bars * Bar + Tail) * Rate);
            left = new float[n]; right = new float[n]; sendLeft = new float[n]; sendRight = new float[n];

            int at = 0;
            // The horn calls the hunters together over a drone and a slow drum.
            Play(HornCall, at, (t, f, d) => Horn(t, f, d, 0.30, -0.15));
            Lute(IntroChords, at + 2, 0.5, 2);
            Drums(at, 4, 0);
            at += 4;
            int verse1 = at;    // lute and recorder set off
            Play(VerseTune, at, (t, f, d) => Recorder(t, f, d, 0.24, 0.12));
            Lute(VerseChords, at, 0.8); Drums(at, 8, 1);
            at += 8;            // the fiddle joins underneath
            Play(VerseTune, at, (t, f, d) => Recorder(t, f, d, 0.24, 0.12));
            Play(VerseHarmony, at, (t, f, d) => Fiddle(t, f, d, 0.11, 0.4));
            Lute(VerseChords, at, 0.85); Bass(VerseChords, at, 0.22); Drums(at, 8, 2);
            at += 8;            // chorus: horns and full drums
            Chorus(at, 3);
            at += 8;            // a quieter verse for the fiddle
            Play(VerseTune, at, (t, f, d) => Fiddle(t, f, d, 0.17, 0.25));
            Lute(VerseChords, at, 0.9); Bass(VerseChords, at, 0.15); Drums(at, 8, 1);
            at += 8;            // the biggest chorus, fiddle doubling the tune an octave down
            Chorus(at, 3);
            Play(ChorusTune, at, (t, f, d) => Fiddle(t, f * 0.5, d, 0.13, 0.4));
            at += 8;            // and off into the woods
            Play(Ending, at, (t, f, d) => Recorder(t, f, d, 0.2, 0.12));
            Play("r:6 | r:6 | A4:3 A4:3 | D4:6", at, (t, f, d) => Horn(t, f, d, 0.16, -0.3));
            Lute(EndChords, at, 0.7, 3); Bass(EndChords, at, 0.15); Drums(at, 3, 1);
            StrumLast(at + 3);
            at += 4;
            Drone(0, verse1 * Bar, 0.075);
            Drone(verse1 * Bar, at * Bar - Bar * 0.5, 0.045);

            Reverb();
            return Master();
        }

        static void Chorus(int bar, int drums)
        {
            Play(ChorusTune, bar, (t, f, d) => Recorder(t, f, d, 0.23, 0.12));
            Play(ChorusHorns, bar, (t, f, d) => Horn(t, f, d, 0.15, -0.3));
            Lute(ChorusChords, bar, 0.95);
            Bass(ChorusChords, bar, 0.24);
            Drums(bar, 8, drums);
        }

        static void Play(string tune, int bar, Action<double, double, double> instrument)
        {
            double t = bar * Bar;
            foreach (var token in tune.Split(new[] { ' ', '|' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = token.Split(':');
                double length = int.Parse(parts[1]) * Eighth;
                if (parts[0] != "r") instrument(t + Human(0.007), Freq(parts[0]), length);
                t += length;
            }
        }

        static double Freq(string note)
        {
            int semitone = "C D EF G A B".IndexOf(note[0]);
            return 440.0 * Math.Pow(2, (semitone + 12 * (note[note.Length - 1] - '0' + 1) - 69) / 12.0);
        }

        static string[] ChordNotes(string chord)
        {
            switch (chord)
            {
                case "Dm": return new[] { "D3", "A3", "D4", "F4", "A4" };
                case "F": return new[] { "F3", "C4", "F4", "A4", "C5" };
                case "C": return new[] { "C3", "G3", "C4", "E4", "G4" };
                case "Am": return new[] { "A2", "E3", "A3", "C4", "E4" };
                case "G": return new[] { "G2", "D3", "G3", "B3", "D4" };
                default: return new[] { "D3", "A3", "D4", "A4", "D5" };   // open fifth, no third: the medieval sound
            }
        }

        /// <summary>Rolling lute pattern, one pluck per eighth.</summary>
        static void Lute(string[] chords, int bar, double level, int count = -1)
        {
            int[] pattern = { 0, 2, 3, 1, 4, 3 };
            for (int b = 0; b < (count < 0 ? chords.Length : count); b++)
            {
                var notes = ChordNotes(chords[b]);
                for (int e = 0; e < 6; e++)
                {
                    double accent = e == 0 ? 1.0 : e == 3 ? 0.85 : 0.6;
                    Pluck((bar + b) * Bar + e * Eighth + Human(0.006), Freq(notes[pattern[e]]), 1.6, 0.2 * level * accent, -0.35 + 0.08 * pattern[e], 0.5);
                }
            }
        }

        static void StrumLast(int bar)
        {
            var notes = ChordNotes("D");
            for (int i = 0; i < notes.Length; i++)
                Pluck(bar * Bar + i * 0.045, Freq(notes[i]), 4.0, 0.17, -0.3 + 0.1 * i, 0.45);
            FrameDrum(bar * Bar, 0.45, 72);
        }

        static void Bass(string[] chords, int bar, double level)
        {
            for (int b = 0; b < chords.Length; b++)
            {
                var notes = ChordNotes(chords[b]);
                double root = Freq(notes[0]) * (Freq(notes[0]) > 125 ? 0.5 : 1);
                Pluck((bar + b) * Bar, root, 1.4, level, 0, 0.25);
                Pluck((bar + b) * Bar + 3 * Eighth, root * 1.5, 1.0, level * 0.7, 0, 0.25);
            }
        }

        /// <summary>energy 0: a slow march; 1: light; 2: dance beat; 3: full, with jingles.</summary>
        static void Drums(int bar, int bars, int energy)
        {
            for (int b = 0; b < bars; b++)
            {
                double t = (bar + b) * Bar;
                bool fill = energy >= 2 && b % 4 == 3;
                FrameDrum(t, energy == 0 ? 0.55 : 0.5, 72);
                if (energy >= 1) FrameDrum(t + 3 * Eighth, 0.32, 88);
                if (energy == 0 && b % 2 == 1) FrameDrum(t + 5 * Eighth, 0.25, 88);
                if (energy >= 2)
                {
                    FrameTap(t + 2 * Eighth, 0.16);
                    FrameTap(t + 5 * Eighth, 0.2);
                }
                if (fill) for (int i = 3; i < 6; i++) FrameDrum(t + i * Eighth, 0.22 + 0.06 * (i - 3), 95 + 8 * i);
                if (energy >= 3)
                    for (int i = 0; i < 6; i++) Jingle(t + i * Eighth + Human(0.004), i % 3 == 0 ? 0.085 : 0.04);
            }
        }

        // ---------- Instruments ----------

        static double Human(double seconds) => rng.NextDouble() * seconds;
        static double Noise() => rng.NextDouble() * 2 - 1;

        static void Add(int i, double v, double pan, double send)
        {
            if (i < 0 || i >= left.Length) return;
            double a = (pan + 1) * Math.PI / 4;
            float l = (float)(v * Math.Cos(a)), r = (float)(v * Math.Sin(a));
            left[i] += l; right[i] += r;
            sendLeft[i] += (float)(l * send); sendRight[i] += (float)(r * send);
        }

        /// <summary>A plucked string (Karplus-Strong with a tuned fractional delay).</summary>
        static void Pluck(double start, double freq, double seconds, double level, double pan, double brightness)
        {
            double period = Rate / freq - 0.5;                   // the averaging filter adds half a sample
            int whole = (int)period;
            double frac = period - whole;
            int size = whole + 2;
            var line = new double[size];
            double low = 0;
            for (int i = 0; i < size; i++) { low += (Noise() - low) * brightness; line[i] = low; }
            // Plucking near the bridge cancels some harmonics, which sounds less like a plain buzz.
            var shaped = new double[size];
            int pick = Math.Max(1, size / 5);
            double mean = 0, peak = 1e-6;
            for (int i = 0; i < size; i++) { shaped[i] = line[i] - line[(i + size - pick) % size]; mean += shaped[i] / size; }
            for (int i = 0; i < size; i++) { shaped[i] -= mean; peak = Math.Max(peak, Math.Abs(shaped[i])); }
            for (int i = 0; i < size; i++) line[i] = shaped[i] / peak;

            double loss = Math.Pow(0.001, 1.0 / (freq * seconds * 1.3));
            int first = (int)(start * Rate), n = (int)(seconds * Rate), write = 0;
            double last = 0;
            for (int i = 0; i < n; i++)
            {
                double a = line[(write + size - whole) % size], b = line[(write + size - whole - 1) % size];
                double s = a + (b - a) * frac;
                double v = (s + last) * 0.5 * loss;
                last = s;
                line[write] = v;
                write = (write + 1) % size;
                double fade = Math.Min(1, (n - i) / (0.1 * Rate));
                Add(first + i, v * level * fade, pan, 0.3);
            }
        }

        /// <summary>Wooden recorder: nearly pure tone, a chiff of breath at the start, vibrato on long notes.</summary>
        static void Recorder(double start, double freq, double length, double level, double pan)
        {
            int first = (int)(start * Rate), n = (int)((length + 0.06) * Rate);
            double phase = 0, breath = 0, hold = length - 0.025;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double env = Math.Min(1, t / 0.03) * (t > hold ? Math.Exp(-(t - hold) * 45) : 1) * (0.88 + 0.12 * Math.Min(1, t / 0.25));
                double wobble = Math.Min(1, Math.Max(0, (t - 0.22) / 0.3));
                double vib = Math.Sin(2 * Math.PI * 5.2 * t) * wobble;
                phase += freq * (1 + 0.0045 * vib - 0.012 * Math.Exp(-t * 60)) / Rate;
                double p = 2 * Math.PI * phase;
                breath += (Noise() - breath) * 0.35;
                double tone = Math.Sin(p) + 0.10 * Math.Sin(2 * p) + 0.17 * Math.Sin(3 * p) + 0.03 * Math.Sin(5 * p);
                double air = breath * (0.03 + 0.28 * Math.Exp(-t * 55));
                Add(first + i, (tone * (1 + 0.06 * vib) + air) * env * level * 0.8, pan, 0.45);
            }
        }

        /// <summary>Hunting horn: harmonics that open up as the note swells.</summary>
        static void Horn(double start, double freq, double length, double level, double pan)
        {
            int first = (int)(start * Rate), n = (int)((length + 0.25) * Rate);
            double phase = 0, hold = length - 0.04;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double env = Math.Min(1, t / 0.05) * (t > hold ? Math.Exp(-(t - hold) * 16) : 1);
                double bright = env * (0.55 + 0.25 * Math.Exp(-t * 5) + 0.1 * Math.Min(1, t));
                phase += freq * (1 - 0.02 * Math.Exp(-t * 40) + 0.002 * Math.Sin(2 * Math.PI * 4.6 * t) * Math.Min(1, t / 0.5)) / Rate;
                double p = 2 * Math.PI * phase, sum = 0, gain = 1;
                for (int h = 1; h <= 10 && h * freq < Rate * 0.45; h++)
                {
                    sum += Math.Sin(p * h) * gain * (h == 1 ? 0.8 : 1);
                    gain *= bright;
                }
                Add(first + i, sum * env * level * 0.6, pan, 0.75);
            }
        }

        /// <summary>Bowed fiddle: two slightly detuned saws through a soft wooden body.</summary>
        static void Fiddle(double start, double freq, double length, double level, double pan)
        {
            int first = (int)(start * Rate), n = (int)((length + 0.12) * Rate);
            double p1 = rng.NextDouble(), p2 = rng.NextDouble(), lowA = 0, lowB = 0, high = 0, hold = length - 0.03;
            double cut = 1 - Math.Exp(-2 * Math.PI * 2600 / Rate), hp = 1 - Math.Exp(-2 * Math.PI * 180 / Rate);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                double env = Math.Min(1, t / 0.06) * (t > hold ? Math.Exp(-(t - hold) * 28) : 1);
                double f = freq * (1 + 0.005 * Math.Sin(2 * Math.PI * 5.6 * t) * Math.Min(1, t / 0.35));
                p1 += f / Rate; p2 += f * 1.0025 / Rate;
                double saw = Saw(p1, f / Rate) + 0.7 * Saw(p2, f * 1.0025 / Rate) + 0.05 * Noise();
                lowA += (saw - lowA) * cut; lowB += (lowA - lowB) * cut;
                high += (lowB - high) * hp;
                Add(first + i, (lowB - high) * env * level, pan, 0.4);
            }
        }

        /// <summary>Hurdy-gurdy drone on D and A, pulsing gently with the beat.</summary>
        static void Drone(double start, double end, double level)
        {
            double[] freqs = { Freq("D3"), Freq("D3") * 1.003, Freq("A3"), Freq("D2") };
            double[] gains = { 1, 0.7, 0.6, 0.8 };
            var phases = new double[freqs.Length];
            double lowA = 0, lowB = 0, cut = 1 - Math.Exp(-2 * Math.PI * 1100 / Rate);
            int first = (int)(start * Rate), n = (int)((end - start) * Rate);
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate, sum = 0;
                for (int k = 0; k < freqs.Length; k++)
                {
                    phases[k] += freqs[k] / Rate;
                    sum += Saw(phases[k], freqs[k] / Rate) * gains[k];
                }
                lowA += (sum - lowA) * cut; lowB += (lowA - lowB) * cut;
                double beat = ((start + t) / (Eighth * 3)) % 1;
                double env = Math.Min(1, t / 0.4) * Math.Min(1, (end - start - t) / 0.4) * (0.75 + 0.25 * Math.Exp(-beat * 4));
                Add(first + i, lowB * env * level, 0.1, 0.35);
            }
        }

        static void FrameDrum(double start, double level, double freq)
        {
            int first = (int)(start * Rate), n = (int)(0.6 * Rate);
            double phase = 0, low = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                phase += freq * (1 + 0.9 * Math.Exp(-t * 35)) / Rate;
                low += (Noise() - low) * 0.12;
                double v = Math.Sin(2 * Math.PI * phase) * Math.Exp(-t * 8) + 0.35 * Math.Sin(2 * Math.PI * phase * 1.59) * Math.Exp(-t * 14)
                         + low * 1.6 * Math.Exp(-t * 45);
                Add(first + i, v * level * Math.Min(1, t / 0.002) * Math.Min(1, (0.6 - t) / 0.05), 0.05, 0.3);
            }
        }

        static void FrameTap(double start, double level)
        {
            int first = (int)(start * Rate), n = (int)(0.12 * Rate);
            double low = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate;
                low += (Noise() - low) * 0.4;
                Add(first + i, (low * 0.9 + 0.5 * Math.Sin(2 * Math.PI * 310 * t)) * Math.Exp(-t * 45) * level, 0.2, 0.3);
            }
        }

        static void Jingle(double start, double level)
        {
            int first = (int)(start * Rate), n = (int)(0.14 * Rate);
            double low = 0;
            for (int i = 0; i < n; i++)
            {
                double t = i / (double)Rate, x = Noise();
                low += (x - low) * 0.6;
                double ring = 0.3 * Math.Sin(2 * Math.PI * 6300 * t) + 0.25 * Math.Sin(2 * Math.PI * 8170 * t);
                Add(first + i, ((x - low) + ring) * Math.Exp(-t * 32) * level, 0.45, 0.3);
            }
        }

        /// <summary>A saw wave with its corner smoothed (polyBLEP), so high notes don't sound harsh.</summary>
        static double Saw(double phase, double step)
        {
            double p = phase - Math.Floor(phase), v = 2 * p - 1;
            if (p < step) { double x = p / step; v -= x + x - x * x - 1; }
            else if (p > 1 - step) { double x = (p - 1) / step; v -= x * x + x + x + 1; }
            return v;
        }

        // ---------- The hall ----------

        static void Reverb()
        {
            int[] combs = { 1117, 1189, 1277, 1357, 1423, 1493 }, passes = { 557, 443, 341 };
            for (int side = 0; side < 2; side++)
            {
                float[] input = side == 0 ? sendLeft : sendRight, output = side == 0 ? left : right;
                var wet = new double[input.Length];
                foreach (int c in combs)
                {
                    double scale = Rate / 44100.0 * 1.45;
                    var line = new double[(int)(c * scale) + side * 23];
                    double damp = 0;
                    for (int i = 0, w = 0; i < input.Length; i++, w = (w + 1) % line.Length)
                    {
                        double o = line[w];
                        damp += (o - damp) * 0.65;
                        line[w] = input[i] + damp * 0.83;
                        wet[i] += o / combs.Length;
                    }
                }
                foreach (int a in passes)
                {
                    var line = new double[a + side * 17];
                    for (int i = 0, w = 0; i < wet.Length; i++, w = (w + 1) % line.Length)
                    {
                        double o = line[w], x = wet[i];
                        line[w] = x + o * 0.5;
                        wet[i] = o - x * 0.5;
                    }
                }
                for (int i = 0; i < output.Length; i++) output[i] += (float)(wet[i] * 0.55);
            }
        }

        static float[] Master()
        {
            int n = left.Length;
            float peak = 0;
            for (int i = 0; i < n; i++) peak = Math.Max(peak, Math.Max(Math.Abs(left[i]), Math.Abs(right[i])));
            var result = new float[n * 2];
            double drive = 1.6 / peak, ceiling = 0.89 / Math.Tanh(1.6);
            for (int i = 0; i < n; i++)
            {
                double fade = Math.Min(1, (n - i) / (0.8 * Rate));  // reach silence before the loop point
                result[i * 2] = (float)(Math.Tanh(left[i] * drive) * ceiling * fade);
                result[i * 2 + 1] = (float)(Math.Tanh(right[i] * drive) * ceiling * fade);
            }
            return result;
        }

        public static void WriteWav(string path)
        {
            var samples = Perform(out int rate);
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = samples.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes); w.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
                w.Write(16); w.Write((short)1); w.Write((short)2); w.Write(rate); w.Write(rate * 4); w.Write((short)4); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (float s in samples) w.Write((short)Math.Round(s * 32767));
            }
            left = right = sendLeft = sendRight = null;
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Monster Attack TD/Render Title Music")]
        public static void Render()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            WriteWav(OutputPath);
            UnityEditor.AssetDatabase.ImportAsset(OutputPath);
            // Medium quality keeps the web download small; loading it up front lets it start straight away.
            var importer = (UnityEditor.AudioImporter)UnityEditor.AssetImporter.GetAtPath(OutputPath);
            var settings = importer.defaultSampleSettings;
            settings.quality = 0.5f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
#endif
    }
}
