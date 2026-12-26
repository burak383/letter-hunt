using System;

namespace LetterHunt
{
    /// <summary>Bütün müzik ve efektleri matematikle üretir; ses dosyası ve telif derdi yoktur.</summary>
    public static class Synth
    {
        public const int Rate = 22050;

        static float Note(int semitoneFromA4) { return 440f * (float)Math.Pow(2, semitoneFromA4 / 12.0); }

        static void Add(float[] buf, float start, float len, float hz, float vol, int voice)
        {
            int s = (int)(start * Rate), n = (int)(len * Rate);
            double ph = 0, step = hz / Rate;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, sec = i / (float)Rate, v, env;
                ph += step;
                double w = ph * 2 * Math.PI;
                switch (voice)
                {
                    case 0: // marimba
                        env = (float)Math.Exp(-sec * 6.5f);
                        v = (float)(Math.Sin(w) + 0.35 * Math.Sin(w * 4) * Math.Exp(-sec * 22));
                        break;
                    case 1: // yumuşak bas
                        env = Math.Min(1f, i / 200f) * (1f - t) * 1.2f;
                        v = (float)(Math.Sin(w) + 0.3 * Math.Sin(w * 2) + 0.12 * Math.Sin(w * 3));
                        break;
                    case 2: // yaylı altlık
                        env = Math.Min(1f, t * 5f) * Math.Min(1f, (1f - t) * 4f);
                        v = (float)(Math.Sin(w) + 0.5 * Math.Sin(w * 1.004) + 0.25 * Math.Sin(w * 2.003)) * 0.6f;
                        break;
                    default: // flüt
                        env = Math.Min(1f, i / 700f) * Math.Min(1f, (1f - t) * 5f);
                        v = (float)(Math.Sin(w + 0.25 * Math.Sin(sec * 34)) + 0.15 * Math.Sin(w * 2));
                        break;
                }
                buf[(s + i) % buf.Length] += v * env * vol; // kuyruk başa sarar, döngü kesintisiz olur
            }
        }

        static void Drum(float[] buf, float start, int kind, float vol, Random rng)
        {
            int s = (int)(start * Rate), n = (int)((kind == 0 ? 0.2f : kind == 1 ? 0.14f : 0.05f) * Rate);
            double ph = 0; float low = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n, v;
                if (kind == 0) { ph += (45 + 90 * Math.Exp(-t * 7)) / Rate; v = (float)Math.Sin(ph * 2 * Math.PI) * (1 - t); }
                else { float r = (float)rng.NextDouble() * 2 - 1; low += (r - low) * 0.35f; v = (kind == 1 ? low * 1.6f : r - low) * (1 - t) * (1 - t); }
                buf[(s + i) % buf.Length] += v * vol;
            }
        }

        // Harita havası: tempo, dizi (major/minor), akor yürüyüşü
        static readonly float[] Tempo = { 100, 84, 122, 134, 104 };
        static readonly int[][] Scale = { new[] { 0, 2, 4, 7, 9 }, new[] { 0, 3, 5, 7, 10 }, new[] { 0, 3, 5, 7, 10 }, new[] { 0, 2, 4, 7, 9 }, new[] { 0, 2, 4, 7, 9 } };
        static readonly int[][] Chords = { new[] { 0, 9, 5, 7 }, new[] { 0, 8, 3, 10 }, new[] { 0, 0, 5, 3 }, new[] { 0, 5, 7, 0 }, new[] { 0, 7, 9, 5 } };
        static readonly bool[] Minor = { false, true, true, false, false };

        /// <param name="mood">0 orman, 1 şehir, 2 fabrika, 3 park, 4 menü</param>
        public static float[] Song(int mood)
        {
            float beat = 60f / Tempo[mood];
            const int bars = 16;
            var buf = new float[(int)(bars * 4 * beat * Rate)];
            var rng = new Random(100 + mood);
            int root = mood == 1 ? -9 : mood == 2 ? -12 : mood == 3 ? -7 : -9, last = 4;
            var motif = new int[8]; for (int i = 0; i < 8; i++) motif[i] = rng.Next(5) - 2;
            for (int bar = 0; bar < bars; bar++)
            {
                int ch = Chords[mood][bar % 4];
                float t0 = bar * 4 * beat;
                bool min = Minor[mood] ? ch == 0 || ch == 5 : ch == 9;
                int third = min ? 3 : 4;
                foreach (int iv in new[] { 0, third, 7 }) Add(buf, t0, 4 * beat, Note(root + ch + iv - (ch > 6 ? 12 : 0)), 0.045f, 2);
                for (int b = 0; b < 4; b++)
                {
                    float t = t0 + b * beat;
                    int bass = root + ch - 24 + (b == 2 ? 7 : 0);
                    if (mood == 3) { if (b % 2 == 0) Add(buf, t, beat * 0.8f, Note(bass + 12), 0.2f, 1); else foreach (int iv in new[] { 0, third, 7 }) Add(buf, t, beat * 0.4f, Note(root + ch + iv), 0.05f, 0); }
                    else if (b % 2 == 0 || mood == 2) Add(buf, t, beat * 0.95f, Note(bass + (mood == 2 ? 12 : 12)), 0.2f, 1);
                    if (bar >= 2 || mood >= 2)
                    {
                        if (b % 2 == 0) Drum(buf, t, 0, 0.32f, rng); else Drum(buf, t, 1, 0.13f, rng);
                        Drum(buf, t + beat / 2, 2, 0.06f, rng);
                        if (mood == 2) { Drum(buf, t + beat * 0.25f, 2, 0.05f, rng); Drum(buf, t + beat * 0.75f, 2, 0.05f, rng); }
                    }
                    for (int h = 0; h < 2; h++)
                    {
                        if (rng.NextDouble() < (mood == 1 ? 0.45 : 0.25)) continue;
                        last = Math.Max(0, Math.Min(11, last + motif[(b * 2 + h + (bar % 4 == 3 ? 1 : 0)) % 8] + (last > 8 ? -1 : last < 3 ? 1 : 0)));
                        int semi = root + 12 + Scale[mood][last % 5] + 12 * (last / 5) - 12;
                        Add(buf, t + h * beat / 2, beat * (mood == 1 ? 1.5f : 0.9f), Note(semi), mood == 1 ? 0.09f : 0.15f, mood == 1 || mood == 3 && bar % 8 >= 4 ? 3 : 0);
                    }
                }
            }
            Normalize(buf, 0.62f);
            return buf;
        }

        static void Normalize(float[] b, float peak)
        {
            float m = 1e-5f;
            foreach (var v in b) m = Math.Max(m, Math.Abs(v));
            for (int i = 0; i < b.Length; i++) b[i] *= peak / m;
        }

        /// <summary>Kısa melodi: iyi/kötü haber, düdük, kazanma.</summary>
        public static float[] Jingle(float each, params int[] hz)
        {
            var b = new float[(int)((each * hz.Length + 0.35f) * Rate)];
            for (int i = 0; i < hz.Length; i++) Add(b, i * each, Math.Min(0.33f, each * 2.5f), hz[i], 0.5f, 0);
            Normalize(b, 0.5f);
            return b;
        }

        public static float[] Noise(float len, float lowpass, float hzFrom, float hzTo, float tone)
        {
            var b = new float[(int)(len * Rate)];
            var rng = new Random(9);
            float low = 0; double ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)b.Length;
                low += ((float)rng.NextDouble() * 2 - 1 - low) * lowpass;
                ph += (hzFrom + (hzTo - hzFrom) * t) / Rate;
                b[i] = (low * (1 - tone) * 2f + (float)Math.Sin(ph * 2 * Math.PI) * tone) * Math.Min(1, t * 25) * (1 - t) * (1 - t);
            }
            Normalize(b, 0.5f);
            return b;
        }

        public static float[] Heart()
        {
            var b = new float[(int)(0.42f * Rate)];
            var rng = new Random(1);
            Drum(b, 0f, 0, 0.9f, rng); Drum(b, 0.17f, 0, 0.6f, rng);
            Normalize(b, 0.8f);
            return b;
        }
    }
}
