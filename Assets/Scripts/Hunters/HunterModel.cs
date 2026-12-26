using UnityEngine;

namespace LetterHunt
{
    /// <summary>İki avcının 3D tarifi: iri başlı, baykuş kulaklı kapüşonu olan orman bekçileri.</summary>
    public static partial class ModelFactory
    {
        public static readonly Color HunterCoat = C(0x4B2E83), HunterTrim = C(0xE8483F);

        struct Outfit { public Paint Hood, Coat, Scarf, Hair, Eye; }
        static readonly Outfit[] Outfits =
        {
            new Outfit { Hood = G(0x3C2472, 0x7A4FC4), Coat = G(0x2B1C52, 0x55379A), Scarf = G(0xC22F2F, 0xFF6A4A), Hair = G(0xC9CFE0, 0xFFFFFF), Eye = Shiny(0xF2A81D) },
            new Outfit { Hood = G(0x0E5A5C, 0x22A79A), Coat = G(0x0B3F48, 0x1C7F80), Scarf = G(0xD9820F, 0xFFC23C), Hair = G(0x5A2A18, 0xA8552A), Eye = Shiny(0x5FC43A) },
            new Outfit { Hood = G(0x7A1420, 0xD93A3A), Coat = G(0x4F0F18, 0x9E2630), Scarf = G(0xD9A21A, 0xFFE07A), Hair = G(0x1C1A22, 0x4A4452), Eye = Shiny(0xF2D21D) },
            new Outfit { Hood = G(0x5AA7D6, 0xDDF4FF), Coat = G(0x3C7FB8, 0x9CD6F5), Scarf = G(0x3A4FB0, 0x7F97F5), Hair = G(0x8FB9D9, 0xF2FBFF), Eye = Shiny(0x35B9F0) },
            new Outfit { Hood = G(0xB07A12, 0xFFD75A), Coat = G(0x7C5210, 0xD9A02E), Scarf = G(0xB8322B, 0xF0594A), Hair = G(0x5A2A18, 0x9C4A24), Eye = Shiny(0xE8483F) },
            new Outfit { Hood = G(0x12131C, 0x3A3F55), Coat = G(0x0C0D14, 0x2A2D3E), Scarf = G(0x5B2AA8, 0xB07BFF), Hair = G(0xBFC6DA, 0xFFFFFF), Eye = Shiny(0xB65CF5) }
        };
        public static readonly string[] OutfitNames = { "Varsayılan", "Kızıl", "Buz", "Altın", "Gece" };
        public static readonly int[] OutfitLevels = { 1, 2, 4, 6, 8 };
        static readonly Paint Skin = G(0xE39A6C, 0xFFD0A3), Leather = G(0x4A2D1C, 0x8B5A36), Metal = new Paint(C(0x8F98AA), C(0xE6ECF5)) { Gloss = true }, Buckle = new Paint(C(0xD08A14), C(0xFFD95E)) { Gloss = true };

        public static Paint HunterSleeve(int v) { return Outfits[v].Coat; }
        public static Paint HunterBoot { get { return Leather; } }

        public static MeshKit HunterBody(int variant)
        {
            var o = Outfits[variant];
            var k = new MeshKit();
            // Gövde: kısa ve toplu
            k.Tube(new Vector3(0, 0.52f, 0), new Vector3(0, 0.8f, 0), 0.4f, 0.31f, o.Coat, 18);
            k.Tube(new Vector3(0, 0.78f, 0), new Vector3(0, 1.16f, 0), 0.31f, 0.27f, o.Coat, 18);
            k.Tube(new Vector3(0, 0.74f, 0), new Vector3(0, 0.84f, 0), 0.345f, 0.335f, Leather, 18);
            k.Box(new Vector3(0, 0.79f, 0.34f), new Vector3(0.085f, 0.07f, 0.025f), Buckle).Box(new Vector3(0, 0.79f, 0.355f), new Vector3(0.045f, 0.035f, 0.022f), Leather);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Ball(new Vector3(s * 0.25f, 0.71f, 0.22f), new Vector3(0.085f, 0.095f, 0.06f), Leather, 10); // kemer çantaları
                k.Ball(new Vector3(s * 0.31f, 1.1f, 0), new Vector3(0.17f, 0.12f, 0.18f), Metal, 14);           // omuzluk
                k.Ball(new Vector3(s * 0.31f, 1.05f, 0), new Vector3(0.185f, 0.05f, 0.195f), Buckle, 14);
            }
            // Çapraz kayış
            k.Capsule(new Vector3(-0.24f, 1.1f, 0.2f), new Vector3(0.0f, 0.96f, 0.315f), 0.032f, Leather, 8).Capsule(new Vector3(0.0f, 0.96f, 0.315f), new Vector3(0.24f, 0.82f, 0.27f), 0.032f, Leather, 8);

            // Pelerin: arkadan bakınca avcıyı hemen tanıtır
            const int n = 9;
            for (int i = 0; i < n; i++)
            {
                float a0 = Mathf.Lerp(-1.25f, 1.25f, i / (float)n), a1 = Mathf.Lerp(-1.25f, 1.25f, (i + 1f) / n);
                float r1 = 0.33f, r2 = 0.56f + (i % 2) * 0.03f, y2 = 0.42f + (i % 2) * 0.07f;
                Vector3 p0 = new Vector3(Mathf.Sin(a0) * r1, 1.16f, -Mathf.Cos(a0) * r1), p1 = new Vector3(Mathf.Sin(a1) * r1, 1.16f, -Mathf.Cos(a1) * r1);
                Vector3 q0 = new Vector3(Mathf.Sin(a0) * r2, y2, -Mathf.Cos(a0) * r2 - 0.05f), q1 = new Vector3(Mathf.Sin(a1) * r2, y2, -Mathf.Cos(a1) * r2 - 0.05f);
                var d = new Vector3(Mathf.Sin((a0 + a1) / 2), 0, -Mathf.Cos((a0 + a1) / 2));
                k.Quad(q0, q1, p1, p0, d, o.Hood, 0f, 0.8f).Quad(q0, q1, p1, p0, -d, o.Scarf, 0f, 0.7f);
            }
            // Atkı ve uçları
            for (int i = 0; i < 16; i++)
            {
                float a = i * 0.3927f, b = a + 0.3927f;
                k.Capsule(new Vector3(Mathf.Cos(a) * 0.27f, 1.2f, Mathf.Sin(a) * 0.27f), new Vector3(Mathf.Cos(b) * 0.27f, 1.2f, Mathf.Sin(b) * 0.27f), 0.085f, o.Scarf, 8);
            }
            k.Capsule(new Vector3(0.16f, 1.16f, -0.28f), new Vector3(0.26f, 0.95f, -0.62f), 0.07f, o.Scarf, 8).Capsule(new Vector3(0.26f, 0.95f, -0.62f), new Vector3(0.2f, 0.82f, -0.86f), 0.055f, o.Scarf, 8);

            // Sırtta sarılı ağ ruloları taşıyan sadak
            Vector3 qa = new Vector3(0.16f, 0.72f, -0.5f), qb = new Vector3(-0.2f, 1.34f, -0.52f);
            k.Tube(qa, qb, 0.115f, 0.14f, Leather, 12).Tube(Vector3.Lerp(qa, qb, 0.8f), Vector3.Lerp(qa, qb, 0.92f), 0.15f, 0.152f, Buckle, 12);
            for (int i = -1; i <= 1; i++)
            {
                var e = qb + new Vector3(-0.09f + i * 0.055f, 0.2f + 0.03f * i, i * 0.04f);
                k.Tube(qb + new Vector3(i * 0.05f, -0.05f, i * 0.04f), e, 0.03f, 0.03f, Horn, 7).Ball(e, Vector3.one * 0.055f, i == 0 ? o.Scarf : Glove, 8);
            }

            // Kafa (gövdeye göre iri)
            var h = new Vector3(0, 1.68f, 0.03f);
            k.Ball(h, new Vector3(0.41f, 0.385f, 0.375f), Skin, 20);
            k.Ball(h + new Vector3(0, 0.05f, -0.085f), new Vector3(0.485f, 0.47f, 0.42f), o.Hood, 20);      // kapüşon
            var prev = Vector3.zero;
            for (int i = 0; i <= 20; i++) // yüzü çevreleyen kalın kenar
            {
                float a = i * 6.28318f / 20;
                var p = h + new Vector3(Mathf.Cos(a) * 0.4f, 0.02f + Mathf.Sin(a) * 0.4f, 0.17f - 0.05f * Mathf.Sin(a));
                if (i > 0) k.Capsule(prev, p, 0.07f, o.Hood, 8);
                prev = p;
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Baykuş kulakları
                var e0 = h + new Vector3(s * 0.27f, 0.36f, -0.06f);
                k.Tube(e0, e0 + new Vector3(s * 0.15f, 0.31f, -0.04f), 0.145f, 0f, o.Hood, 10, false).Tube(e0 + new Vector3(0, 0.02f, 0.06f), e0 + new Vector3(s * 0.12f, 0.23f, 0.03f), 0.085f, 0f, o.Scarf, 8, false);
                // Gözler ve çatık kaşlar
                var c = h + new Vector3(s * 0.15f, 0.0f, 0.335f);
                k.Ball(c, new Vector3(0.095f, 0.125f, 0.05f), EyeWhite, 14);
                k.Ball(c + new Vector3(-s * 0.018f, -0.01f, 0.032f), new Vector3(0.062f, 0.085f, 0.03f), o.Eye, 12);
                k.Ball(c + new Vector3(-s * 0.02f, -0.01f, 0.052f), new Vector3(0.034f, 0.055f, 0.018f), Pupil, 10);
                k.Ball(c + new Vector3(0.012f, 0.035f, 0.07f), Vector3.one * 0.018f, Spark, 6);
                k.Capsule(h + new Vector3(s * 0.05f, 0.105f, 0.4f), h + new Vector3(s * 0.25f, 0.19f, 0.32f), 0.032f, o.Hair, 8);
                k.Ball(h + new Vector3(s * 0.24f, -0.12f, 0.285f), new Vector3(0.06f, 0.035f, 0.03f), G(0xF07F6A, 0xFF9C86), 8);
            }
            k.Ball(h + new Vector3(0, -0.075f, 0.385f), new Vector3(0.04f, 0.032f, 0.035f), Skin, 8);
            k.Capsule(h + new Vector3(-0.07f, -0.185f, 0.335f), h + new Vector3(0.05f, -0.18f, 0.335f), 0.014f, Throat, 6).Capsule(h + new Vector3(0.05f, -0.18f, 0.335f), h + new Vector3(0.1f, -0.15f, 0.32f), 0.014f, Throat, 6);
            // Alına dökülen perçem
            for (int i = -2; i <= 2; i++)
                k.Tube(h + new Vector3(i * 0.09f, 0.36f, 0.2f), h + new Vector3(i * 0.11f + 0.05f, 0.17f + Mathf.Abs(i) * 0.02f, 0.39f - Mathf.Abs(i) * 0.03f), 0.085f, 0f, o.Hair, 8, false);
            // Alındaki koruyucu gözlük
            for (int s = -1; s <= 1; s += 2)
                k.Tube(h + new Vector3(s * 0.14f, 0.36f, 0.24f), h + new Vector3(s * 0.145f, 0.4f, 0.33f), 0.1f, 0.095f, Buckle, 14).Tube(h + new Vector3(s * 0.145f, 0.4f, 0.325f), h + new Vector3(s * 0.146f, 0.404f, 0.338f), 0.075f, 0.075f, Shiny(0x7FE3F5), 14);
            return k;
        }

        /// <summary>Avcının kepçesi; sap başlangıcı (0,0,0), ileri doğru.</summary>
        public static MeshKit Net()
        {
            var k = new MeshKit();
            Paint net = Paint.Flat(C(0xF6F1E2));
            k.Tube(new Vector3(0, 0, -0.4f), new Vector3(0, 0, 0.95f), 0.042f, 0.042f, Leather, 9);
            for (int i = 0; i < 3; i++) k.Tube(new Vector3(0, 0, -0.12f + i * 0.1f), new Vector3(0, 0, -0.07f + i * 0.1f), 0.055f, 0.055f, Buckle, 9);
            const int n = 16; const float r = 0.4f;
            var c = new Vector3(0, 0, 0.95f + r);
            var tip = c + new Vector3(0, -0.62f, 0);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                Vector3 p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, q = c + new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)) * r;
                k.Capsule(p, q, 0.045f, Buckle, 8);
                k.Tube(p, tip, 0.012f, 0.012f, net, 4, false);
                for (int j = 1; j <= 3; j++) k.Tube(Vector3.Lerp(p, tip, j * 0.24f), Vector3.Lerp(q, tip, j * 0.24f), 0.012f, 0.012f, net, 4, false);
            }
            return k;
        }
    }
}
