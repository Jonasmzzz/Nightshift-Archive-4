using System;

namespace Nachtschicht
{
    /// <summary>
    /// Gruselmusik und Schreckschläge aus Code: drei Schleifen (Spannung, Grauen, Panik), ein Herzschlag
    /// und vier kurze, laute Einschläge. Echte Stücke lassen sich im AudioManager unter "Overrides" eintragen.
    /// </summary>
    public static class MusicSynth
    {
        const int Rate = 44100;
        const double Tau = Math.PI * 2;

        /// <summary>Länge der Überblendung, die ProceduralAudio am Schleifenende braucht.</summary>
        const float Fade = 0.5f;

        static float[] Buffer(float seconds) => new float[(int)(seconds * Rate)];
        static double Saw(double phase) => 2 * (phase - Math.Floor(phase + 0.5));
        static double Noise(Random r) => r.NextDouble() * 2 - 1;

        /// <summary>Dreifach leicht verstimmter Sägezahn: klingt wie mehrere Streicher zugleich.</summary>
        static double Strings(double freq, double t) =>
            (Saw(freq * t) + Saw(freq * 1.004 * t + 0.33) + Saw(freq * 0.995 * t + 0.71)) / 3;

        static double Thump(double local, double freq, double decay) => local < 0
            ? 0
            : Math.Sin(Tau * (freq * local + 40 * (1 - Math.Exp(-local * 30)) / 30)) * Math.Exp(-local * decay)
              * Math.Min(1, local * 300);

        /// <summary>Leise Unruhe: tiefe Streicher, die an- und abschwellen, und einzelne Klaviertöne.</summary>
        public static float[] Tension()
        {
            var d = Buffer(16f + Fade);
            double low = 0, lower = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate, loop = t % 16;
                double swell = 0.5 - 0.5 * Math.Cos(Tau * loop / 8);
                double raw = Strings(73.42, t) + Strings(110, t) * 0.6 + Strings(116.54, t) * 0.45;
                low += 0.07 * (raw - low);
                lower += 0.07 * (low - lower);
                double sample = lower * (0.25 + 0.75 * swell);

                double glass = Math.Max(0, Math.Sin(Tau * (loop - 4) / 8));
                sample += (Math.Sin(Tau * 1318.5 * t) + Math.Sin(Tau * 1396.9 * t)) * glass * glass * glass * 0.035;

                foreach (var (at, freq) in new[] { (2.0, 146.83), (10.0, 155.56) })
                {
                    double local = loop - at;
                    if (local < 0) continue;
                    double envelope = Math.Exp(-local * 0.9) * Math.Min(1, local * 200);
                    sample += (Math.Sin(Tau * freq * local) + Math.Sin(Tau * freq * 2.01 * local) * 0.5
                               + Math.Sin(Tau * freq * 3.03 * local) * 0.25 + Math.Sin(Tau * freq * 4.1 * local) * 0.12)
                              * envelope * 0.28;
                }
                d[i] = (float)sample;
            }
            return d;
        }

        /// <summary>Etwas stimmt nicht: Herzschlag, dumpfes Grollen und zitternde hohe Streicher.</summary>
        public static float[] Dread()
        {
            var d = Buffer(12f + Fade);
            double low = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate, loop = t % 12, beat = loop % 1.0;
                double sample = Thump(beat, 48, 16) * 0.85 + Thump(beat - 0.28, 44, 20) * 0.55;

                low += 0.03 * (Strings(36.71, t) + Strings(38.89, t) - low);
                sample += low * 0.55;

                double swell = 0.5 - 0.5 * Math.Cos(Tau * loop / 12);
                double tremble = 0.6 + 0.4 * Math.Sin(Tau * 7 * t);
                sample += (Strings(987.77, t) + Strings(1046.5, t) + Strings(1108.73, t)) * swell * swell * tremble * 0.075;
                d[i] = (float)sample;
            }
            return d;
        }

        /// <summary>Gehetzt: Trommel, stampfender Bass und kreischende Streicher (150 Schläge je Minute).</summary>
        public static float[] Panic()
        {
            var d = Buffer(9.6f + Fade);
            var r = new Random(11);
            double[] notes = { 73.42, 73.42, 77.78, 73.42, 73.42, 87.31, 77.78, 73.42 };
            double bass = 0, scream = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate, loop = t % 9.6, beat = loop % 0.4, eighth = loop % 0.2;
                double noise = Noise(r);

                double sample = Thump(beat, 46, 13) * 0.9 + noise * Math.Exp(-beat * 90) * 0.35;
                if (beat >= 0.2) sample += noise * Math.Exp(-(beat - 0.2) * 38) * 0.22;

                double note = notes[(int)(loop / 0.2) % notes.Length];
                bass += 0.13 * (Strings(note, t) - bass);
                sample += bass * Math.Exp(-eighth * 8) * 0.9;

                double bar = loop % 3.2 / 3.2;
                double raw = Strings(880, t) + Strings(932.33, t) + Strings(987.77, t);
                scream += 0.45 * (raw - scream);
                sample += scream * (0.04 + 0.16 * bar * bar) * (0.6 + 0.4 * Math.Sin(Tau * 11 * t));
                d[i] = (float)sample;
            }
            return d;
        }

        /// <summary>Dein Herz, während du dich versteckst.</summary>
        public static float[] Heart()
        {
            var d = Buffer(3.2f + Fade);
            for (int i = 0; i < d.Length; i++)
            {
                double beat = i / (double)Rate % 0.8;
                d[i] = (float)(Thump(beat, 46, 17) + Thump(beat - 0.24, 40, 22) * 0.7);
            }
            return d;
        }

        /// <summary>Der große Einschlag: Bass, Krach und ein schiefer Akkord, übersteuert für Wucht.</summary>
        public static float[] Hit()
        {
            var d = Buffer(3.5f);
            var r = new Random(5);
            double[] chord = { 146.83, 155.56, 207.65, 293.66, 622.25, 659.25 };
            double phase = 0, low = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate;
                phase += (35 + 90 * Math.Exp(-t * 8)) / Rate;
                double sample = Math.Sin(Tau * phase) * Math.Exp(-t * 1.4) * 1.1 + Noise(r) * Math.Exp(-t * 14) * 0.9;

                double raw = 0;
                foreach (var f in chord) raw += Strings(f, t);
                low += 0.4 * (raw - low);
                sample += low * Math.Min(1, t * 200) * Math.Exp(-t * 1.2) * 0.45;
                d[i] = (float)(Math.Tanh(sample * 2.4) * Math.Min(1, (3.5 - t) * 3));
            }
            return d;
        }

        /// <summary>Kreischende Streicher, die nach oben reißen.</summary>
        public static float[] Screech()
        {
            var d = Buffer(2.2f);
            var r = new Random(9);
            double phase = 0, smooth = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate;
                double freq = 900 * (1 + 0.55 * Math.Min(1, t / 0.45)) * (1 + 0.012 * Math.Sin(Tau * 6.5 * t));
                phase += freq / Rate;
                double sample = (Saw(phase) + Saw(phase * 1.06) + Saw(phase * 1.122) + Saw(phase * 1.5)) * 0.3;
                double noise = Noise(r);
                smooth += 0.3 * (noise - smooth);
                sample += (noise - smooth) * 0.25;
                double envelope = Math.Min(1, t * 60) * (t < 1.4 ? 1 : Math.Exp(-(t - 1.4) * 6));
                d[i] = (float)(Math.Tanh(sample * 2.2) * envelope);
            }
            return d;
        }

        /// <summary>Vier Sekunden, in denen es immer höher und lauter wird, dann reißt es ab.</summary>
        public static float[] Riser()
        {
            var d = Buffer(4f);
            var r = new Random(13);
            double phase = 0, low = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate, k = t / 4;
                phase += 110 * Math.Pow(5, k) / Rate;
                double sample = (Saw(phase) + Saw(phase * 1.06) + Saw(phase * 1.5)) * 0.25;
                low += (0.01 + 0.5 * k * k) * (Noise(r) - low);
                sample += low * 0.6;
                d[i] = (float)(Math.Tanh(sample * 1.8) * k * k * Math.Min(1, (4 - t) * 80));
            }
            return d;
        }

        /// <summary>Alles fällt aus: ein Ton, der in den Keller stürzt.</summary>
        public static float[] Drop()
        {
            var d = Buffer(3f);
            var r = new Random(15);
            double phase = 0, low = 0;
            for (int i = 0; i < d.Length; i++)
            {
                double t = i / (double)Rate;
                phase += (24 + 210 * Math.Exp(-t * 1.7)) / Rate;
                low += 0.12 * (Saw(phase) - low);
                double sample = low * 0.8 + Math.Sin(Tau * phase) * 0.7 + Noise(r) * Math.Exp(-t * 25) * 0.7;
                d[i] = (float)(Math.Tanh(sample * 1.8) * Math.Exp(-t * 0.8) * Math.Min(1, (3 - t) * 3));
            }
            return d;
        }
    }
}
