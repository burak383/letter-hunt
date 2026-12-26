using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>26 harf karakterinin 3D tarifi: gövde, yüz, kol, bacak, aksesuar.</summary>
    public static partial class ModelFactory
    {
        public const float LetterWidth = 0.98f, LetterHeight = 1.18f, Stroke = 0.225f, LegHeight = 0.4f;

        // Her harf 0..1 kutusunda çizgiler. "|" yeni çizgi, "~" köşeleri yumuşatılmış eğri demek.
        static readonly string[] Shapes =
        {
            "0,0 .5,1 1,0|.2,.34 .8,.34",
            "0,0 0,1|~0,1 .55,1 .9,.96 .9,.56 .55,.52 0,.52|~0,.52 .6,.52 1.03,.48 1.03,.02 .6,0 0,0",
            "~1,.84 .82,1 .3,1.04 0,.8 0,.2 .3,-.04 .82,0 1,.16",
            "0,0 0,1|~0,1 .5,1 1,.96 1,.04 .5,0 0,0",
            ".9,1 0,1 0,0 .9,0|0,.5 .74,.5",
            ".9,1 0,1 0,0|0,.5 .74,.5",
            "~1,.86 .82,1 .3,1.04 0,.8 0,.2 .3,-.04 .85,-.02 1,.18|1,.16 1,.44 .62,.44",
            "0,0 0,1|1,0 1,1|0,.5 1,.5",
            ".5,0 .5,1|.16,1 .84,1|.16,0 .84,0",
            "~.88,1 .88,.6 .9,.02 .5,-.04 .1,-.02 .04,.3|.55,1 1.05,1",
            "0,0 0,1|.92,1 0,.42|.3,.6 .96,0",
            "0,1 0,0 .88,0",
            "0,0 0,1 .5,.4 1,1 1,0",
            "0,0 0,1 1,0 1,1",
            "~.5,1 .9,1 1.04,.5 .9,0 .5,0|~.5,0 .1,0 -.04,.5 .1,1 .5,1",
            "0,0 0,1|~0,1 .55,1 .98,.98 .98,.48 .55,.45 0,.45",
            "~.5,1 .9,1 1.04,.5 .9,0 .5,0|~.5,0 .1,0 -.04,.5 .1,1 .5,1|.62,.3 1.04,-.08",
            "0,0 0,1|~0,1 .55,1 .98,.98 .98,.48 .55,.46 0,.46|.45,.46 .98,0",
            "~.96,.84 .82,1.02 .2,1.04 -.02,.82 .08,.54 .5,.5 .92,.46 1.02,.18 .8,-.04 .18,-.02 .04,.16",
            "0,1 1,1|.5,1 .5,0",
            "~0,1 0,.5 0,.04 .5,-.06 1,.04 1,.5 1,1",
            "0,1 .5,0 1,1",
            "0,1 .24,0 .5,.6 .76,0 1,1",
            "0,0 1,1|0,1 1,0",
            "0,1 .5,.46 1,1|.5,.46 .5,0",
            "0,1 1,1 0,0 1,0"
        };

        // Yüz: göz x, göz y, gözlerin yarı aralığı, ağız x, ağız y (hepsi 0..1 kutusunda)
        static readonly float[] Face =
        {
            .5f,.74f,.17f,.5f,.36f,   .38f,.97f,.19f,.42f,.52f,  .42f,.98f,.19f,.5f,.0f,    .38f,.98f,.19f,.45f,.0f,  .35f,.98f,.19f,.38f,.5f,
            .35f,.98f,.19f,.36f,.5f,  .42f,.98f,.19f,.45f,.0f,   0f+.5f,.8f,.5f,.5f,.5f,    .5f,.97f,.19f,.5f,.5f,    .84f,.86f,.18f,.46f,.0f,
            .06f,.82f,.17f,.1f,.44f,  .03f,.82f,.17f,.42f,.0f,   .5f,.86f,.5f,.5f,.42f,     .5f,.82f,.48f,.5f,.5f,    .5f,.98f,.2f,.5f,.0f,
            .38f,.98f,.19f,.4f,.46f,  .5f,.98f,.2f,.45f,.0f,     .38f,.98f,.19f,.36f,.47f,  .48f,.99f,.2f,.5f,.5f,    .5f,.98f,.2f,.5f,.56f,
            .5f,.82f,.5f,.5f,.0f,     .5f,.86f,.42f,.5f,.1f,     .5f,.86f,.46f,.5f,.52f,    .5f,.84f,.33f,.5f,.48f,   .5f,.86f,.36f,.5f,.42f,  .5f,.98f,.2f,.5f,.03f
        };

        static Color C(int hex) { return new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f); }
        static Paint Shiny(int hex)
        {
            Paint p = C(hex);
            p.Gloss = true;
            return p;
        }

        static readonly int[] BodyHex = { 0xF2473F, 0xFF8A1F, 0xFFC928, 0x6CC832, 0x18B79E, 0x2F8DF5, 0x7457F0, 0xC74BE0, 0xFF5E9C, 0x35C6EE };
        static readonly int[] LimbHex = { 0x2F8DF5, 0x7457F0, 0xF2473F, 0xFF5E9C, 0xFF8A1F, 0xFFC928, 0x6CC832, 0x35C6EE, 0x18B79E, 0xF2473F };
        static readonly int[] ShoeHex = { 0xFFC928, 0x18B79E, 0x2F8DF5, 0x7457F0, 0xF4F1E8, 0xF2473F, 0xFF8A1F, 0xFFC928, 0x7457F0, 0xFF8A1F };
        static int Look(char l) { return ModelLetters.Index(l) * 7 % 10; }
        public static Color LetterColor(char l) { return C(BodyHex[Look(l)]); }
        public static Paint LimbPaint(char l) { return Shiny(LimbHex[Look(l)]); }
        public static Paint ShoePaint(char l) { return Shiny(ShoeHex[Look(l)]); }

        static readonly Color White = C(0xFFFFFF), Ink = C(0x1B1B2A);
        static readonly Paint EyeWhite = new Paint(C(0xDCE4EE), C(0xFFFFFF)) { Gloss = true }, Pupil = new Paint(C(0x12121E), C(0x2A2A3C)) { Gloss = true },
            Spark = Paint.Flat(C(0xFFFFFF)), Tooth = new Paint(C(0xE9E4D8), C(0xFFFFFF)) { Gloss = true }, Throat = G(0x3A0D18, 0x5E1526), Tongue = Shiny(0xF0607A),
            Glove = new Paint(C(0xCFD6E2), C(0xFFFFFF)), Horn = G(0xD9A860, 0xFFF0C8);

        public static Paint GlovePaint { get { return Glove; } }

        static Vector3 P(float x, float y) { return new Vector3((x - 0.5f) * LetterWidth, LegHeight + Stroke + y * LetterHeight, 0f); }

        static List<Vector2> Points(string line)
        {
            bool curve = line[0] == '~';
            var pts = new List<Vector2>();
            foreach (var s in (curve ? line.Substring(1) : line).Split(' '))
            {
                var xy = s.Split(',');
                pts.Add(new Vector2(float.Parse(xy[0], CultureInfo.InvariantCulture), float.Parse(xy[1], CultureInfo.InvariantCulture)));
            }
            for (int it = 0; curve && it < 3; it++)
            {
                var o = new List<Vector2> { pts[0] }; // Chaikin köşe yumuşatma
                for (int i = 0; i + 1 < pts.Count; i++)
                {
                    if (i > 0) o.Add(pts[i] * 0.75f + pts[i + 1] * 0.25f);
                    if (i + 2 < pts.Count) o.Add(pts[i] * 0.25f + pts[i + 1] * 0.75f);
                }
                o.Add(pts[pts.Count - 1]);
                pts = o;
            }
            return pts;
        }

        /// <summary>Harfin y yüksekliğindeki sol/sağ kenarı; kol ve bacaklar buraya takılır.</summary>
        public static float Edge(char letter, float y, float band, int side)
        {
            float best = side < 0 ? 9f : -9f;
            foreach (var line in Shapes[ModelLetters.Base(letter) - 'A'].Split('|'))
            {
                var pts = Points(line);
                for (int i = 0; i + 1 < pts.Count; i++)
                    for (int k = 0; k <= 10; k++)
                    {
                        var p = pts[i] + (pts[i + 1] - pts[i]) * (k / 10f);
                        if (Mathf.Abs(p.y - y) > band) continue;
                        best = side < 0 ? Mathf.Min(best, p.x) : Mathf.Max(best, p.x);
                    }
            }
            return (Mathf.Clamp(best, -0.05f, 1.05f) - 0.5f) * LetterWidth;
        }

        /// <param name="hat">Kostüm şapkası (0: harfin kendi aksesuarı).</param>
        public static MeshKit LetterBody(char letter, int hat = 0)
        {
            var k = new MeshKit();
            int look = Look(letter), id = ModelLetters.Base(letter) - 'A';
            var skin = Shiny(BodyHex[look]);
            // Renk geçişi parça parça değil, bütün harf boyunca aksın diye en sonda yeniden hesaplanır
            foreach (var line in Shapes[id].Split('|'))
            {
                var pts = Points(line);
                for (int i = 0; i < pts.Count; i++)
                {
                    var p = P(pts[i].x, pts[i].y);
                    k.Ball(p, Vector3.one * Stroke, skin, 16);
                    if (i > 0) k.Tube(P(pts[i - 1].x, pts[i - 1].y), p, Stroke, Stroke, skin, 16, false);
                }
            }
            for (int i = 0; i < k.Uvs.Count; i++) k.Uvs[i] = new Vector2(0.5f, Mathf.Clamp01((k.Verts[i].y - LegHeight) / (LetterHeight + Stroke * 2f)));

            AddMark(k, letter, skin);
            AddFace(k, id, look, skin, hat, ModelLetters.HasTopMark(letter));
            return k;
        }

        /// <summary>Ç ve Ş'nin çengeli, İ/Ö/Ü'nün noktaları, Ğ'nin yumuşatma işareti.</summary>
        static void AddMark(MeshKit k, char letter, Paint skin)
        {
            const float y = 1.38f, r = 0.125f;
            switch (letter)
            {
                case 'İ': k.Ball(P(0.5f, y), Vector3.one * r * 1.15f, skin, 14); break;
                case 'Ö': case 'Ü':
                    for (int s = -1; s <= 1; s += 2) k.Ball(P(0.5f + s * 0.25f, y), Vector3.one * r, skin, 14);
                    break;
                case 'Ğ':
                    for (int i = 0; i < 8; i++)
                    {
                        float a = -1f + i * 0.25f, b = a + 0.25f;
                        k.Capsule(P(0.5f + a * 0.27f, y - 0.05f + a * a * 0.12f), P(0.5f + b * 0.27f, y - 0.05f + b * b * 0.12f), 0.075f, skin, 10);
                    }
                    break;
                case 'Ç': case 'Ş':
                    k.Capsule(P(0.5f, -0.12f), P(0.56f, -0.27f), 0.075f, skin, 10).Capsule(P(0.56f, -0.27f), P(0.42f, -0.36f), 0.07f, skin, 10);
                    break;
            }
        }

        static void AddFace(MeshKit k, int id, int look, Paint skin, int hat, bool marked)
        {
            float ex = Face[id * 5], ey = Face[id * 5 + 1], sp = Face[id * 5 + 2] * LetterWidth;
            var eye = P(ex, ey);
            float z = Stroke * 0.72f;
            bool wide = sp > 0.3f;
            int mood = id % 4;
            var brow = new Paint(C(0x2A1C22), C(0x4A333A));
            var lid = new Paint(skin.Lo, Color.Lerp(skin.Lo, skin.Hi, 0.7f)) { Gloss = true };
            for (int s = -1; s <= 1; s += 2)
            {
                float r = wide ? 0.185f : 0.175f + (id % 3 == 1 && s > 0 ? 0.025f : 0f);
                var c = eye + new Vector3(s * sp, 0.02f, z);
                k.Ball(c, new Vector3(r, r * 1.12f, r * 0.8f), EyeWhite, 16);
                var look3 = new Vector3(-s * (wide ? 0.035f : 0.02f), mood == 2 ? 0.03f : -0.01f, 0f);
                k.Ball(c + look3 + new Vector3(0, 0, r * 0.62f), new Vector3(r * 0.5f, r * 0.62f, r * 0.26f), Pupil, 14);
                k.Ball(c + look3 + new Vector3(0.028f, 0.045f, r * 0.84f), Vector3.one * r * 0.15f, Spark, 8);
                // Göz kapağı: ruh haline göre açıklığı değişir
                if (mood != 2)
                {
                    float drop = mood == 1 ? 0.55f : 0.8f;
                    k.Ball(c + new Vector3(0, r * drop, -0.012f), new Vector3(r * 1.08f, r * 0.6f, r * 0.88f), lid, 14);
                }
                float tilt = mood == 0 ? 0.07f : mood == 1 ? -0.035f : mood == 2 ? 0.02f : (s > 0 ? 0.07f : -0.02f);
                var b = c + new Vector3(0, r * 1.38f + (mood == 2 ? 0.05f : 0f), 0.03f);
                k.Capsule(b + new Vector3(-s * r * 0.75f, tilt, 0), b + new Vector3(s * r * 0.75f, -tilt * 0.4f, -0.02f), 0.036f, brow, 8);
            }

            var m = P(Face[id * 5 + 3], Face[id * 5 + 4]);
            float mz = Stroke * 0.88f;
            bool narrow = "IKTVXY".IndexOf((char)('A' + id)) >= 0;
            float w = narrow ? 0.17f : 0.235f;
            m += new Vector3(0, 0, mz);
            var lip = new Paint(skin.Lo * 0.75f, skin.Lo) { Gloss = true };
            switch (mood)
            {
                case 0: // kahkaha: ağız açık, üst dişler, dil
                    k.Ball(m, new Vector3(w * 1.13f, 0.165f, 0.06f), lip, 18);
                    k.Ball(m + new Vector3(0, 0, 0.022f), new Vector3(w, 0.135f, 0.055f), Throat, 18);
                    k.Ball(m + new Vector3(0, 0.072f, 0.045f), new Vector3(w * 0.78f, 0.045f, 0.045f), Tooth, 14);
                    k.Ball(m + new Vector3(0, -0.075f, 0.045f), new Vector3(w * 0.55f, 0.05f, 0.042f), Tongue, 12);
                    break;
                case 1: // sırıtış: iki sıra diş
                    k.Ball(m, new Vector3(w * 1.15f, 0.13f, 0.06f), lip, 18);
                    k.Ball(m + new Vector3(0, 0, 0.022f), new Vector3(w, 0.1f, 0.055f), Throat, 18);
                    for (int i = -2; i <= 2; i++)
                        for (int r = -1; r <= 1; r += 2)
                            k.Ball(m + new Vector3(i * w * 0.34f, r * 0.036f, 0.062f - Mathf.Abs(i) * 0.012f), new Vector3(w * 0.165f, 0.036f, 0.022f), Tooth, 8);
                    break;
                case 2: // şaşkın: yuvarlak ağız, iki sivri diş
                    k.Ball(m, new Vector3(0.15f, 0.16f, 0.06f), lip, 16);
                    k.Ball(m + new Vector3(0, 0, 0.022f), new Vector3(0.115f, 0.125f, 0.055f), Throat, 16);
                    for (int s = -1; s <= 1; s += 2)
                        k.Tube(m + new Vector3(s * 0.05f, 0.1f, 0.065f), m + new Vector3(s * 0.045f, 0.02f, 0.085f), 0.03f, 0f, Tooth, 8);
                    break;
                default: // çarpık gülüş, tek diş
                    var pr = m + new Vector3(-w * 0.95f, -0.01f, 0.03f);
                    for (int i = 1; i <= 8; i++)
                    {
                        float t = i / 8f, a = -0.95f + 1.9f * t;
                        var q = m + new Vector3(a * w, (a * a - 0.9f) * 0.085f + t * 0.05f, 0.045f - a * a * 0.02f);
                        k.Capsule(pr, q, 0.026f, Throat, 8);
                        pr = q;
                    }
                    k.Box(m + new Vector3(w * 0.28f, -0.075f, 0.062f), new Vector3(0.038f, 0.04f, 0.016f), Tooth);
                    break;
            }
            for (int s = -1; s <= 1 && !narrow; s += 2) // yanaklar
                k.Ball(m + new Vector3(s * (w + 0.09f), 0.07f, -0.035f), new Vector3(0.06f, 0.045f, 0.035f), new Paint(Color.Lerp(skin.Hi, C(0xFF5570), 0.5f), Color.Lerp(skin.Hi, C(0xFF7A8C), 0.5f)), 10);

            // Harfe kişilik veren aksesuar
            float tx = wide ? ex - Face[id * 5 + 2] : ex;
            var top = P(tx, 1f) + new Vector3(0, Stroke * 0.85f, -0.03f);
            var acc = Shiny(ShoeHex[look]);
            if (hat > 0) { AddHat(k, marked ? top + Vector3.up * 0.42f : top, hat); return; }
            if (marked) return; // harfin noktası ya da şapkası zaten tepede
            switch (id % 6)
            {
                case 0: // antenler
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var tip = top + new Vector3(s * 0.17f, 0.3f, -0.03f);
                        k.Tube(top + new Vector3(s * 0.07f, -0.03f, 0), tip, 0.024f, 0.018f, skin, 7).Ball(tip, Vector3.one * 0.062f, acc, 10);
                    }
                    break;
                case 1: // pervaneli şapka
                    k.Ball(top + Vector3.up * 0.03f, new Vector3(0.23f, 0.17f, 0.23f), acc, 16);
                    k.Ball(top + new Vector3(0, 0.05f, 0.2f), new Vector3(0.18f, 0.022f, 0.2f), acc, 14);
                    k.Tube(top + Vector3.up * 0.15f, top + Vector3.up * 0.28f, 0.017f, 0.017f, Ink, 6);
                    k.Ball(top + new Vector3(0.09f, 0.28f, 0), new Vector3(0.1f, 0.014f, 0.036f), Shiny(0xF2473F), 10).Ball(top + new Vector3(-0.09f, 0.28f, 0), new Vector3(0.1f, 0.014f, 0.036f), Shiny(0xFFC928), 10);
                    break;
                case 2: // boynuzlar
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var j = top + new Vector3(s * 0.17f, 0.1f, 0);
                        k.Tube(top + new Vector3(s * 0.11f, -0.08f, 0), j, 0.07f, 0.05f, Horn, 10, false).Tube(j, j + new Vector3(s * 0.015f, 0.14f, 0), 0.05f, 0f, Horn, 10, false);
                    }
                    break;
                case 3: // saç tutamı
                    for (int i = -2; i <= 2; i++)
                        k.Tube(top + new Vector3(i * 0.055f, -0.06f, 0), top + new Vector3(i * 0.12f, 0.24f - Mathf.Abs(i) * 0.045f, -0.05f), 0.055f, 0f, acc, 8, false);
                    break;
                case 4: // papyon kurdele
                    for (int s = -1; s <= 1; s += 2) k.Ball(top + new Vector3(s * 0.12f, 0.05f, 0.04f), new Vector3(0.12f, 0.085f, 0.055f), acc, 12);
                    k.Ball(top + new Vector3(0, 0.05f, 0.06f), Vector3.one * 0.05f, Shiny(0xF4F1E8), 10);
                    break;
                default: // filiz
                    k.Tube(top + Vector3.down * 0.05f, top + Vector3.up * 0.14f, 0.022f, 0.018f, Shiny(0x4FA83A), 7);
                    for (int s = -1; s <= 1; s += 2) k.Ball(top + new Vector3(s * 0.09f, 0.17f, 0), new Vector3(0.1f, 0.028f, 0.052f), Shiny(0x6CC832), 10);
                    break;
            }
        }

        public static readonly string[] HatNames = { "Varsayılan", "Taç", "Kovboy", "Kulaklık", "Parti", "Silindir", "Korsan" };
        public static readonly int[] HatLevels = { 1, 2, 3, 4, 5, 7, 9 };

        static void AddHat(MeshKit k, Vector3 t, int hat)
        {
            Paint gold = Shiny(0xFFC928), red = Shiny(0xE8433A), dark = Shiny(0x2A2438), brown = G(0x6E4224, 0xB47743);
            t += Vector3.up * 0.02f;
            switch (hat)
            {
                case 1:
                    k.Tube(t + Vector3.down * 0.04f, t + Vector3.up * 0.1f, 0.2f, 0.215f, gold, 16);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 1.0472f; var p = t + new Vector3(Mathf.Cos(a) * 0.19f, 0.09f, Mathf.Sin(a) * 0.19f);
                        k.Tube(p, p + Vector3.up * 0.16f, 0.06f, 0f, gold, 8).Ball(p + Vector3.up * 0.16f, Vector3.one * 0.032f, i % 2 == 0 ? red : Shiny(0x35B9F0), 8);
                    }
                    break;
                case 2:
                    k.Ball(t + Vector3.up * 0.02f, new Vector3(0.42f, 0.035f, 0.32f), brown, 18).Tube(t, t + Vector3.up * 0.2f, 0.2f, 0.17f, brown, 14).Ball(t + Vector3.up * 0.2f, new Vector3(0.17f, 0.06f, 0.17f), brown, 14).Tube(t + Vector3.up * 0.03f, t + Vector3.up * 0.08f, 0.21f, 0.205f, red, 14);
                    break;
                case 3:
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i * 0.314159f, b = a + 0.314159f;
                        k.Capsule(t + new Vector3(Mathf.Cos(a) * 0.36f, -0.22f + Mathf.Sin(a) * 0.36f, 0), t + new Vector3(Mathf.Cos(b) * 0.36f, -0.22f + Mathf.Sin(b) * 0.36f, 0), 0.036f, dark, 8);
                    }
                    for (int s = -1; s <= 1; s += 2) k.Ball(t + new Vector3(s * 0.36f, -0.25f, 0), new Vector3(0.09f, 0.15f, 0.14f), red, 12).Ball(t + new Vector3(s * 0.41f, -0.25f, 0), new Vector3(0.05f, 0.09f, 0.08f), gold, 10);
                    break;
                case 4:
                    k.Tube(t + Vector3.down * 0.04f, t + Vector3.up * 0.42f, 0.2f, 0f, Shiny(0xFF5E9C), 14);
                    for (int i = 0; i < 9; i++) { float y = 0.04f + i * 0.034f, a = i * 2.2f, rr = 0.2f * (1f - (y + 0.04f) / 0.46f); k.Ball(t + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr), Vector3.one * 0.032f, i % 2 == 0 ? gold : Shiny(0x35C6EE), 8); }
                    k.Ball(t + Vector3.up * 0.43f, Vector3.one * 0.07f, gold, 10);
                    break;
                case 5:
                    k.Tube(t, t + Vector3.up * 0.03f, 0.32f, 0.32f, dark, 18).Tube(t, t + Vector3.up * 0.38f, 0.19f, 0.21f, dark, 16).Tube(t + Vector3.up * 0.04f, t + Vector3.up * 0.11f, 0.2f, 0.2f, Shiny(0x7457F0), 16);
                    break;
                default:
                    k.Ball(t + Vector3.up * 0.02f, new Vector3(0.24f, 0.17f, 0.22f), red, 14);
                    for (int i = 0; i < 6; i++) k.Ball(t + new Vector3(Mathf.Cos(i * 1.9f) * 0.17f, 0.09f, Mathf.Sin(i * 1.9f) * 0.17f), Vector3.one * 0.032f, Tooth, 8);
                    k.Capsule(t + new Vector3(0.2f, 0f, -0.08f), t + new Vector3(0.36f, -0.12f, -0.14f), 0.045f, red, 8).Capsule(t + new Vector3(0.2f, 0.02f, -0.08f), t + new Vector3(0.38f, 0f, -0.14f), 0.04f, red, 8);
                    break;
            }
        }

        /// <summary>Bacak: kalça (0,0,0), aşağı doğru; ucunda iri spor ayakkabı.</summary>
        public static MeshKit Leg(Paint limb, Paint shoe, float len, float r)
        {
            var k = new MeshKit();
            k.Tube(new Vector3(0, 0.12f, 0), new Vector3(0, -len + 0.12f, 0), r, r, limb, 10, false);
            k.Tube(new Vector3(0, -len + 0.14f, 0), new Vector3(0, -len + 0.21f, 0), r * 1.35f, r * 1.35f, Glove, 10);
            k.Ball(new Vector3(0, -len + 0.1f, 0.07f), new Vector3(r * 1.9f, 0.1f, r * 2.9f), shoe, 14);
            k.Ball(new Vector3(0, -len + 0.045f, 0.075f), new Vector3(r * 2.0f, 0.045f, r * 3.05f), Glove, 14);
            return k;
        }

        /// <summary>Kol: omuz (0,0,0), aşağı doğru; ucunda dört parmaklı eldiven.</summary>
        public static MeshKit Arm(Paint limb, Paint hand, float len, float r, float side)
        {
            var k = new MeshKit();
            var elbow = new Vector3(side * len * 0.26f, -len * 0.48f, -0.02f);
            var wrist = new Vector3(side * len * 0.2f, -len, 0.06f);
            k.Capsule(Vector3.zero, elbow, r, limb, 10).Capsule(elbow, wrist, r, limb, 10);
            k.Ball(wrist, Vector3.one * r * 1.45f, hand, 10);
            var palm = wrist + new Vector3(0, -r * 1.5f, 0.02f);
            k.Ball(palm, new Vector3(r * 1.35f, r * 1.6f, r * 1.7f), hand, 12);
            for (int i = -1; i <= 1; i++) k.Capsule(palm + new Vector3(0, -r, i * r * 0.95f), palm + new Vector3(0, -r * 2.5f, i * r * 1.25f), r * 0.55f, hand, 8);
            k.Capsule(palm + new Vector3(-side * r * 0.4f, 0, r * 1.3f), palm + new Vector3(-side * r * 0.9f, -r * 0.9f, r * 2.2f), r * 0.5f, hand, 8);
            return k;
        }

        public static MeshKit Crystal(Color c)
        {
            return new MeshKit().Tube(Vector3.zero, Vector3.up * 0.45f, 0.26f, 0f, c, 6, false, true).Tube(Vector3.zero, Vector3.down * 0.4f, 0.26f, 0f, c, 6, false, true);
        }

        public static readonly Color TaskOpenColor = C(0x4DF0FF), TaskDoneColor = C(0x8BE04E), TaskClosedColor = C(0x6A6F7D), GhostColor = C(0xCFEFFF);
    }
}
