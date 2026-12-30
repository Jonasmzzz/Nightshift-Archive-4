using System;
using UnityEngine;

namespace Nachtschicht
{
    /// <summary>
    /// Platzhalter-Sounds aus Code. Echte Aufnahmen können im AudioManager unter "Overrides"
    /// mit derselben ID eingetragen werden.
    /// </summary>
    public static class ProceduralAudio
    {
        const int Rate = 44100;

        public static AudioClip Create(string id)
        {
            // "knock~2" ist die dritte Variante von "knock".
            var rng = new System.Random(id.GetHashCode());
            int variant = 0, mark = id.IndexOf('~');
            if (mark > 0)
            {
                int.TryParse(id.Substring(mark + 1), out variant);
                id = id.Substring(0, mark);
            }
            // Schritte und Dielen in Varianten ("step0" ..., "knarz0" ...), damit nichts stur wiederholt.
            if (id.StartsWith("knarz")) return Clip(id, Board(rng));
            if (id.StartsWith("step") && id != "steps_hall") return Clip(id, Footfall(rng));
            switch (id)
            {
                case "music_tension": return Loop(id, MusicSynth.Tension());
                case "music_dread": return Loop(id, MusicSynth.Dread());
                case "music_panic": return Loop(id, MusicSynth.Panic());
                case "music_heart": return Loop(id, MusicSynth.Heart());
                // Schreckschläge bis knapp an die Aussteuerungsgrenze (0,85 x 1,15), aber nicht darüber.
                case "hit": return Clip(id, MusicSynth.Hit(variant), 1.15f);
                case "screech": return Clip(id, MusicSynth.Screech(variant), 1.05f);
                case "riser": return Clip(id, MusicSynth.Riser(), 1.05f);
                case "drop": return Clip(id, MusicSynth.Drop(variant), 1.1f);
                case "scream": return Clip(id, MusicSynth.Scream(variant), 1.17f);
                case "glass": return Clip(id, MusicSynth.Glass(variant), 1.15f);
                case "whisper": return Clip(id, MusicSynth.Whisper(variant), 0.55f);
                case "breath": return Clip(id, MusicSynth.Breath(variant), 0.6f);
                case "rain": return Loop(id, Rain(rng, 6f));
                case "rauschen": return Loop(id, Static(rng, 3f));
                case "traeger": return Loop(id, Carrier(4f));
                case "peep": return Loop(id, Stairwell(rng, 5f));
                case "car_pass": return Clip(id, CarPass(rng), 0.5f);
                case "tape": return Clip(id, TapeStart(rng), 0.7f);
                case "miner_fan": return Loop(id, MinerFan(rng, 4f));
                case "engine": return Loop(id, Engine(rng, 4f));
                case "coin": return Clip(id, Tones(0.28f, (1318f, 0f), (1760f, 0.07f)), 0.5f);
                case "fan": return Loop(id, Fan(rng, 4f));
                case "wind": return Loop(id, Wind(rng, 12f));
                case "drone": return Loop(id, Drone(rng, 8f));
                case "vibrate": return Clip(id, Vibrate(rng));
                case "notify": return Clip(id, Tones(0.45f, (880f, 0f), (1318f, 0.11f)));
                case "mail": return Clip(id, Tones(0.6f, (660f, 0f), (990f, 0.14f)));
                case "knock": return Clip(id, Knock(rng, variant));
                case "steps_hall": return Clip(id, HallSteps(rng));
                case "door_lock":
                case "lever": return Clip(id, Clicks(rng, 0.45f, 0f, 0.16f)); // "lever": Hebel, Riegel, Ventile
                case "switch": return Clip(id, Clicks(rng, 0.1f, 0f));
                case "click": return Clip(id, Clicks(rng, 0.05f, 0f), 0.4f);
                case "key": return Clip(id, Step(rng, 0.045f, 0.5f), 0.5f);
                case "creak": return Clip(id, Boards(rng, 2 + variant % 3));
                case "sting": return Clip(id, Sting(rng));
                case "tap": return Clip(id, Tap(rng), 0.7f);
                case "keys": return Clip(id, Keys(rng), 0.6f);
                case "door_open": return Clip(id, Creak(rng, 1.8f - variant * 0.35f, 28f + variant * 9f, 75f - variant * 13f, 0.7f + variant * 0.14f), 0.8f);
                case "siren": return Clip(id, Siren(), 0.55f);
                case "alarm": return Clip(id, Tones(1.3f, (740f, 0f), (554f, 0.22f), (740f, 0.5f), (554f, 0.72f)), 0.7f);
                case "error": return Clip(id, Tones(0.35f, (220f, 0f), (185f, 0.1f)));
                default:
                    Debug.LogWarning($"Unbekannter Sound '{id}'.");
                    return null;
            }
        }

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        /// <summary>Ein Sender daneben: Rauschen mit Knacken.</summary>
        static float[] Static(System.Random r, float seconds)
        {
            var data = new float[(int)(Rate * seconds)];
            float low = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, noise = Noise(r);
                low += (noise - low) * 0.12f;
                float crackle = r.NextDouble() < 0.0004 ? Noise(r) * 0.9f : 0;
                data[i] = (noise - low) * 0.22f * (0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 3f * t)) + crackle;
            }
            return data;
        }

        /// <summary>Das Signal: ein ruhiger Ton in Morse-Schüben (nahtlos: nur ganze Schwingungen).</summary>
        static float[] Carrier(float seconds)
        {
            var data = new float[(int)(Rate * seconds)];
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, beat = t % 1f;
                bool on = beat < 0.12f || (beat > 0.22f && beat < 0.34f) || (beat > 0.46f && beat < 0.8f);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 587f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 294f * t) * 0.12f) * (on ? 1f : 0.15f);
            }
            return data;
        }

        /// <summary>Ein Lüfter am Anschlag: Rauschen und ein hohes Pfeifen (nahtlos wiederholbar).</summary>
        static float[] MinerFan(System.Random r, float seconds)
        {
            var data = new float[(int)(Rate * seconds)];
            float low = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate;
                low += (Noise(r) - low) * 0.22f;
                float whine = Mathf.Sin(2f * Mathf.PI * 620f * t) * 0.035f + Mathf.Sin(2f * Mathf.PI * 1240.5f * t) * 0.015f;
                float wobble = 1f + 0.12f * Mathf.Sin(2f * Mathf.PI * 0.75f * t);
                data[i] = (low * 0.55f + whine) * wobble;
            }
            return data;
        }

        /// <summary>Ein alter Motor im Leerlauf, dazu Reifen auf nasser Straße (nahtlos: nur ganze Schwingungen).</summary>
        static float[] Engine(System.Random r, float seconds)
        {
            var data = new float[(int)(Rate * seconds)];
            float low = 0, road = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, noise = Noise(r);
                low += (noise - low) * 0.02f;
                road += (noise - road) * 0.18f;
                float motor = Mathf.Sin(2f * Mathf.PI * 46f * t) * 0.3f + Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.14f
                    + Mathf.Sin(2f * Mathf.PI * 23f * t) * 0.12f + Mathf.Sin(2f * Mathf.PI * 138.5f * t) * 0.05f;
                data[i] = (motor + low * 1.4f + road * 0.16f) * 0.6f;
            }
            return data;
        }

        /// <summary>Die Taste rastet ein, der Motor läuft an, dann rauscht das Band.</summary>
        static float[] TapeStart(System.Random r)
        {
            const float seconds = 1.6f;
            var data = new float[(int)(Rate * seconds)];
            float low = 0, phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, noise = Noise(r);
                low += (noise - low) * 0.35f;
                float clunk = noise * Mathf.Exp(-t * 90f) + (t > 0.09f ? low * Mathf.Exp(-(t - 0.09f) * 60f) : 0);
                // Der Motor kommt auf Drehzahl.
                phase += 2f * Mathf.PI * Mathf.Lerp(40f, 118f, Mathf.Clamp01(t * 2.2f)) / Rate;
                float motor = (Mathf.Sin(phase) * 0.12f + Mathf.Sin(phase * 3f) * 0.04f) * Mathf.Clamp01((t - 0.1f) * 4f);
                float hiss = (noise - low) * 0.12f * Mathf.Clamp01((t - 0.3f) * 3f);
                data[i] = (clunk + motor + hiss) * Mathf.Clamp01((seconds - t) * 3f);
            }
            return data;
        }

        /// <summary>Das Ohr an der Tür: Luftzug im Treppenhaus und das Brummen der Leitungen.</summary>
        static float[] Stairwell(System.Random r, float seconds)
        {
            var data = new float[(int)(Rate * seconds)];
            float low = 0, lower = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)Rate, noise = Noise(r);
                low += (noise - low) * 0.12f;
                lower += (low - lower) * 0.02f;
                // Ganze Schwingungen je Schleife, sonst knackt es am Übergang.
                float breath = 0.75f + 0.25f * Mathf.Sin(t * 2f * Mathf.PI / seconds * 2f);
                float hum = Mathf.Sin(t * 2f * Mathf.PI * 50f) * 0.035f + Mathf.Sin(t * 2f * Mathf.PI * 100f) * 0.012f;
                data[i] = (low - lower) * 0.5f * breath + noise * 0.015f + hum;
            }
            return data;
        }

        /// <summary>Ein Auto auf nasser Straße: Reifenrauschen, das anschwillt und vergeht, darunter der Motor.</summary>
        static float[] CarPass(System.Random r)
        {
            const float seconds = 7f;
            var data = new float[(int)(Rate * seconds)];
            float low = 0, phase = 0;
            for (int i = 0; i < data.Length; i++)
            {
                float k = i / (float)data.Length;
                float near = Mathf.Exp(-Mathf.Pow((k - 0.5f) * 5f, 2));
                low += (Noise(r) - low) * (0.03f + 0.16f * near);
                // Vorbeifahrt: die Tonhöhe fällt.
                phase += 2f * Mathf.PI * Mathf.Lerp(78f, 62f, Mathf.SmoothStep(0.35f, 0.65f, k)) / Rate;
                float engine = Mathf.Sin(phase) * 0.18f + Mathf.Sin(phase * 2f) * 0.07f;
                float edge = Mathf.Clamp01(k * 10f) * Mathf.Clamp01((1 - k) * 10f);
                data[i] = (low + engine * 0.5f) * near * edge;
            }
            return data;
        }

        static AudioClip Clip(string id, float[] data, float gain = 1f)
        {
            float peak = 0.0001f;
            foreach (var s in data) peak = Mathf.Max(peak, Mathf.Abs(s));
            for (int i = 0; i < data.Length; i++) data[i] = data[i] / peak * 0.85f * gain;
            var clip = AudioClip.Create(id, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Blendet das Ende in den Anfang, damit die Schleife nicht knackt.</summary>
        static AudioClip Loop(string id, float[] data)
        {
            int fade = Rate / 2;
            var result = new float[data.Length - fade];
            Array.Copy(data, result, result.Length);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                result[i] = data[i] * k + data[result.Length + i] * (1f - k);
            }
            return Clip(id, result);
        }

        static float[] Buffer(float seconds) => new float[(int)(seconds * Rate)];

        /// <summary>
        /// Regen hinter geschlossenem Fenster: dumpf, ohne Zischen, mit langsam schwellenden Böen
        /// und vereinzelten weichen Tropfen an der Scheibe (keine Pieptöne).
        /// </summary>
        static float[] Rain(System.Random r, float seconds)
        {
            var d = Buffer(seconds);
            float soft = 0, softer = 0, body = 0, drop = 0, tick = 0;
            float period = seconds - 0.5f; // so lang ist die Schleife nach dem Überblenden
            for (int i = 0; i < d.Length; i++)
            {
                float n = Noise(r), phase = 2 * Mathf.PI * i / (Rate * period);
                soft += 0.11f * (n - soft);
                softer += 0.11f * (soft - softer);
                body += 0.012f * (n - body);
                float swell = 1f + 0.16f * Mathf.Sin(phase) + 0.09f * Mathf.Sin(phase * 3f + 1.7f);
                if (r.NextDouble() < 0.00022) drop = 0.25f + (float)r.NextDouble() * 0.35f;
                drop *= 0.99f;
                tick += 0.16f * (Noise(r) * drop - tick);
                d[i] = (softer * 1.3f + body * 1.1f) * swell + tick * 0.5f;
            }
            return d;
        }

        static float[] Fan(System.Random r, float seconds)
        {
            var d = Buffer(seconds);
            float brown = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                brown = Mathf.Clamp(brown * 0.995f + Noise(r) * 0.03f, -1, 1);
                d[i] = brown * 0.8f + Mathf.Sin(2 * Mathf.PI * 100 * t) * 0.07f + Mathf.Sin(2 * Mathf.PI * 213 * t) * 0.025f;
            }
            return d;
        }

        /// <summary>Sturm am Berg: Rauschen, das anschwillt und in zwei Tönen pfeift.</summary>
        static float[] Wind(System.Random r, float seconds)
        {
            var d = Buffer(seconds);
            float low = 0, band = 0, high = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float k = i / (float)d.Length, noise = Noise(r);
                // Ganze Schwingungen über die Länge, damit die Schleife nicht springt.
                float gust = 0.6f + 0.25f * Mathf.Sin(2 * Mathf.PI * k * 2) + 0.15f * Mathf.Sin(2 * Mathf.PI * k * 5 + 1.3f);
                low += (noise - low) * 0.02f;
                float pitch = 0.05f + 0.035f * gust;
                high = noise - band * 0.12f - low;
                band += high * pitch;
                low += band * pitch * 0.2f;
                d[i] = Mathf.Clamp((low * 1.6f + band * 0.09f) * gust, -1, 1);
            }
            return d;
        }

        static float[] Drone(System.Random r, float seconds)
        {
            var d = Buffer(seconds);
            float brown = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                brown = Mathf.Clamp(brown * 0.997f + Noise(r) * 0.015f, -1, 1);
                d[i] = Mathf.Sin(2 * Mathf.PI * 55f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 58.25f * t) * 0.4f
                       + Mathf.Sin(2 * Mathf.PI * 164.5f * t) * 0.08f * (0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 0.25f * t))
                       + brown * 0.3f;
            }
            return d;
        }

        static float[] Vibrate(System.Random r)
        {
            var d = Buffer(0.95f);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                bool on = t < 0.35f || (t > 0.55f && t < 0.9f);
                if (!on) continue;
                float square = Mathf.Sin(2 * Mathf.PI * 165 * t) > 0 ? 1 : -1;
                d[i] = square * 0.35f + Mathf.Sin(2 * Mathf.PI * 82 * t) * 0.5f + Noise(r) * 0.15f;
            }
            return d;
        }

        static float[] Tones(float seconds, params (float freq, float start)[] notes)
        {
            var d = Buffer(seconds);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                foreach (var (freq, start) in notes)
                {
                    if (t < start) continue;
                    float local = t - start;
                    d[i] += Mathf.Sin(2 * Mathf.PI * freq * local) * Mathf.Exp(-local * 11f);
                }
            }
            return d;
        }

        static float[] Knock(System.Random r, int variant)
        {
            var d = Buffer(1.5f);
            // Dreimal ruhig, zweimal schwer, hastig, oder mit Pause vor dem letzten.
            float[][] patterns =
            {
                new[] { 0f, 0.34f, 0.66f }, new[] { 0f, 0.55f }, new[] { 0f, 0.17f, 0.33f, 0.5f }, new[] { 0f, 0.28f, 1.05f }
            };
            float[] hits = patterns[variant % patterns.Length];
            float body = 92f - variant * 8f;
            float low = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                low += 0.12f * (Noise(r) - low);
                foreach (var h in hits)
                {
                    if (t < h) continue;
                    float local = t - h;
                    float env = Mathf.Exp(-local * 22f);
                    d[i] += (Mathf.Sin(2 * Mathf.PI * body * local) + Mathf.Sin(2 * Mathf.PI * body * 2.03f * local) * 0.4f + low * 2.2f) * env;
                }
            }
            return d;
        }

        static float[] Step(System.Random r, float seconds, float brightness)
        {
            var d = Buffer(seconds);
            float low = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                low += brightness * (Noise(r) - low);
                d[i] = low * Mathf.Exp(-t * 4f / seconds) * Mathf.Clamp01(t * 400f);
            }
            return d;
        }

        static float[] HallSteps(System.Random r)
        {
            var d = Buffer(3.6f);
            var step = Step(r, 0.28f, 0.05f);
            var board = Board(r);
            float loudest = 0.0001f;
            foreach (var v in board) loudest = Mathf.Max(loudest, Mathf.Abs(v));
            float gait = 0.46f + (float)r.NextDouble() * 0.22f;
            for (int s = 0; s < 6; s++)
            {
                int offset = (int)(s * Mathf.Min(gait, 0.56f) * Rate);
                float gain = 0.35f + s * 0.13f; // kommt näher
                for (int i = 0; i < step.Length && offset + i < d.Length; i++) d[offset + i] += step[i] * gain;
                if (s % 2 == 0) continue;
                for (int i = 0; i < board.Length && offset + i < d.Length; i++)
                    d[offset + i] += board[i] / loudest * 0.09f * gain; // eine Diele gibt nach
            }
            return d;
        }

        static float[] Clicks(System.Random r, float seconds, params float[] times)
        {
            var d = Buffer(seconds);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                foreach (var c in times)
                {
                    if (t < c) continue;
                    float local = t - c;
                    d[i] += (Noise(r) * 0.6f + Mathf.Sin(2 * Mathf.PI * 2100 * local) * 0.4f) * Mathf.Exp(-local * 140f);
                }
            }
            return d;
        }

        /// <summary>Gedämpftes Aufsetzen auf Socken: tief und weich, kein Klacken.</summary>
        static float[] Footfall(System.Random r)
        {
            var d = Buffer(0.2f);
            float low = 0, lower = 0, pitch = 55f + r.Next(20);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                low += 0.035f * (Noise(r) - low);
                lower += 0.035f * (low - lower);
                float attack = Mathf.SmoothStep(0, 1, t / 0.025f);
                d[i] = (lower * 4f + Mathf.Sin(2 * Mathf.PI * pitch * t) * 0.12f) * attack * Mathf.Exp(-t * 26f);
            }
            return d;
        }

        /// <summary>
        /// Eine alte Diele unter Gewicht: ein dumpfer Tritt aufs Holz und ein paar trockene, unregelmäßige
        /// Knackser. Bewusst keine tiefe, gleichmäßige Pulsfolge – die klingt wie eine Stimme.
        /// </summary>
        static float[] Board(System.Random r)
        {
            float seconds = 0.3f + (float)r.NextDouble() * 0.28f;
            var d = Buffer(seconds);
            float wood = 190f + r.Next(90);
            // Die Biegung des Bretts: kurz, tief, unauffällig.
            Ring(d, 0f, wood * 0.52f, 34f, 0.5f);

            int cracks = 4 + r.Next(6);
            float at = 0.015f;
            for (int c = 0; c < cracks && at < seconds - 0.08f; c++)
            {
                float k = at / seconds;
                float gain = (0.25f + (float)r.NextDouble() * 0.75f) * (1f - k * 0.6f);
                float bend = 1f + ((float)r.NextDouble() - 0.5f) * 0.16f;
                // Holz klingt "unharmonisch": Teiltöne in krummen Verhältnissen, die schnell abklingen.
                Ring(d, at, wood * bend, 55f, gain);
                Ring(d, at, wood * bend * 2.41f, 80f, gain * 0.6f);
                Ring(d, at, wood * bend * 4.13f, 130f, gain * 0.35f);
                Snap(r, d, at, gain * 0.45f);
                at += 0.012f + (float)(r.NextDouble() * r.NextDouble()) * 0.11f;
            }
            return d;
        }

        /// <summary>Mehrere Dielen nacheinander: jemand verlagert das Gewicht.</summary>
        static float[] Boards(System.Random r, int count)
        {
            var d = Buffer(0.3f * count + 0.5f);
            float at = 0;
            for (int b = 0; b < count; b++)
            {
                var board = Board(r);
                int offset = (int)(at * Rate);
                float gain = 1f - b * 0.18f;
                for (int i = 0; i < board.Length && offset + i < d.Length; i++) d[offset + i] += board[i] * gain;
                at += 0.16f + (float)r.NextDouble() * 0.16f;
            }
            return d;
        }

        /// <summary>Ein angeschlagener, abklingender Ton.</summary>
        static void Ring(float[] d, float start, float freq, float decay, float gain)
        {
            for (int i = (int)(start * Rate); i < d.Length; i++)
            {
                float t = i / (float)Rate - start;
                float fade = Mathf.Exp(-t * decay);
                if (fade < 0.002f) break;
                d[i] += Mathf.Sin(2 * Mathf.PI * freq * t) * fade * Mathf.Clamp01(t * 1500f) * gain;
            }
        }

        /// <summary>Ein winziger trockener Bruch (wenige Millisekunden Rauschen).</summary>
        static void Snap(System.Random r, float[] d, float start, float gain)
        {
            float low = 0;
            int from = (int)(start * Rate);
            for (int i = from; i < d.Length && i < from + Rate / 200; i++)
            {
                low += 0.45f * (Noise(r) - low);
                d[i] += low * gain * Mathf.Exp(-(i - from) / (Rate * 0.0012f));
            }
        }

        /// <summary>
        /// Knarren von Holz entsteht durch Haften und Rutschen: eine Folge unregelmäßiger Stöße
        /// ("from" bis "to" je Sekunde) regt ein paar Resonanzen des Holzes an.
        /// </summary>
        static float[] Creak(System.Random r, float seconds, float from, float to, float tone)
        {
            var d = Buffer(seconds);
            var pulses = new float[d.Length];
            for (int i = 0; i < pulses.Length;)
            {
                float k = i / (float)pulses.Length;
                pulses[i] = Mathf.Sin(Mathf.PI * k) * (0.5f + 0.5f * (float)r.NextDouble());
                float rate = Mathf.Lerp(from, to, k) * (1f + Noise(r) * 0.18f);
                i += Mathf.Max(1, (int)(Rate / rate));
            }

            foreach (var (freq, width, gain) in new[] { (290f, 45f, 1f), (640f, 80f, 0.6f), (1180f, 160f, 0.25f) })
            {
                float radius = Mathf.Exp(-Mathf.PI * width / Rate);
                float a1 = 2f * radius * Mathf.Cos(2f * Mathf.PI * freq * tone / Rate), a2 = -radius * radius;
                float y1 = 0, y2 = 0;
                for (int i = 0; i < d.Length; i++)
                {
                    float y = pulses[i] + a1 * y1 + a2 * y2;
                    y2 = y1;
                    y1 = y;
                    d[i] += y * gain * (1f - radius) * 20f;
                }
            }
            // Ende weich auslaufen lassen
            int tail = Mathf.Min(d.Length, Rate / 25);
            for (int i = 0; i < tail; i++) d[d.Length - 1 - i] *= i / (float)tail;
            return d;
        }

        /// <summary>Fingernagel an der Scheibe: drei kurze, helle Schläge.</summary>
        static float[] Tap(System.Random r)
        {
            var d = Buffer(1.1f);
            foreach (float hit in new[] { 0f, 0.28f, 0.74f })
                for (int i = (int)(hit * Rate); i < d.Length; i++)
                {
                    float local = i / (float)Rate - hit;
                    d[i] += (Mathf.Sin(2 * Mathf.PI * 1850f * local) + Mathf.Sin(2 * Mathf.PI * 2930f * local) * 0.5f
                             + Noise(r) * 0.3f) * Mathf.Exp(-local * 90f);
                }
            return d;
        }

        /// <summary>Ein Schlüsselbund, der am Schloss sucht.</summary>
        static float[] Keys(System.Random r)
        {
            var d = Buffer(2.2f);
            for (int k = 0; k < 26; k++)
            {
                float start = (float)r.NextDouble() * 1.9f, freq = 2400f + r.Next(3600), gain = 0.3f + (float)r.NextDouble();
                for (int i = (int)(start * Rate); i < d.Length && i < (start + 0.12f) * Rate; i++)
                {
                    float local = i / (float)Rate - start;
                    d[i] += Mathf.Sin(2 * Mathf.PI * freq * local) * Mathf.Exp(-local * 60f) * gain;
                }
            }
            return d;
        }

        /// <summary>Martinshorn, erst fern, dann näher.</summary>
        static float[] Siren()
        {
            var d = Buffer(9f);
            double phase = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float freq = t % 1.5f < 0.75f ? 450f : 600f;
                phase += 2 * System.Math.PI * freq / Rate;
                float near = Mathf.Clamp01(t / 6f) * Mathf.Clamp01((9f - t) * 1.5f);
                d[i] = (float)(System.Math.Sin(phase) + System.Math.Sin(phase * 2) * 0.35 + System.Math.Sin(phase * 3) * 0.15)
                       * (0.15f + near * near * 0.85f);
            }
            return d;
        }

        static float[] Sting(System.Random r)
        {
            var d = Buffer(2.6f);
            float[] freqs = { 311f, 329.6f, 466f, 493.9f, 987f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 6f) * Mathf.Exp(-t * 1.6f);
                foreach (var f in freqs) d[i] += Mathf.Sin(2 * Mathf.PI * f * t + Mathf.Sin(t * 31f) * 0.6f) * env * 0.18f;
                d[i] += Mathf.Sin(2 * Mathf.PI * 41f * t) * env * 0.6f + Noise(r) * env * 0.04f;
            }
            return d;
        }
    }
}
