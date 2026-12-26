using UnityEngine;

namespace LetterHunt
{
    /// <summary>Güçlendirme kutusu, gizli geçit, tuzak ve ayak izi modelleri.</summary>
    public static partial class ModelFactory
    {
        public static readonly Color[] ItemColors = { Color.white, C(0xFFC928), C(0x4FD44A), C(0xF2473F), C(0xB65CF5), C(0xB9C3D6), C(0x5FD8FF), C(0xFF7ADB), C(0xFF9A3C) };
        public static readonly string[] ItemNames = { "", "HIZ", "ENERJİ", "TUZAK", "SAHTE HARF", "DUMAN", "KALKAN", "IŞINLANMA", "ZIPLATICI" };

        /// <summary>Haritada dönen güçlendirme kutusu.</summary>
        public static MeshKit ItemBoxModel()
        {
            var k = new MeshKit();
            var body = Shiny(0x3FA9F5); var band = Shiny(0xFFC928);
            const float h = 0.3f;
            k.Box(Vector3.zero, Vector3.one * h, body);
            for (int a = 0; a < 3; a++)
            {
                var v = new Vector3(a == 0 ? h + 0.015f : 0.075f, a == 1 ? h + 0.015f : 0.075f, a == 2 ? h + 0.015f : 0.075f);
                k.Box(Vector3.zero, v, band);
            }
            for (int i = 0; i < 8; i++) k.Ball(new Vector3((i & 1) == 0 ? -h : h, (i & 2) == 0 ? -h : h, (i & 4) == 0 ? -h : h), Vector3.one * 0.075f, band, 10);
            return k;
        }

        /// <summary>Gizli geçit: taş halkalı, mor ışıklı oyuk ve çevresinde mantarlar.</summary>
        public static MeshKit PassageModel(int pair)
        {
            var k = new MeshKit();
            Paint glow = pair == 0 ? G(0x4B1FA8, 0xB07BFF) : G(0x0E6F8A, 0x6BF0E0), cap = pair == 0 ? Shiny(0x9A5CF0) : Shiny(0x2FC9C0);
            k.Tube(Vector3.zero, Vector3.up * 0.05f, 0.95f, 0.9f, G(0x120A24, 0x1E1038), 20);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 0.62f, r = 0.8f * (1f - i / 27f), b = a + 0.62f, q = 0.8f * (1f - (i + 1) / 27f);
                k.Capsule(new Vector3(Mathf.Cos(a) * r, 0.07f, Mathf.Sin(a) * r), new Vector3(Mathf.Cos(b) * q, 0.07f, Mathf.Sin(b) * q), 0.035f, glow, 6);
            }
            for (int i = 0; i < 11; i++)
            {
                float a = i * 6.2832f / 11;
                k.Ball(new Vector3(Mathf.Cos(a), 0.1f, Mathf.Sin(a)) * 1.02f, new Vector3(0.27f, 0.2f, 0.25f), i % 3 == 0 ? RockWarm : RockP, 8, true, 0.1f, i);
            }
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.2566f + 0.4f, h = 0.32f + 0.12f * (i % 3);
                var p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.35f;
                k.Tube(p, p + Vector3.up * h, 0.06f, 0.05f, G(0xD9CDB4, 0xFFF7E6), 8, false).Ball(p + Vector3.up * h, new Vector3(0.19f, 0.13f, 0.19f), cap, 12);
                k.Ball(p + new Vector3(0.07f, h + 0.09f, 0.07f), Vector3.one * 0.035f, Glow, 6).Ball(p + new Vector3(-0.09f, h + 0.07f, 0.03f), Vector3.one * 0.03f, Glow, 6);
            }
            return k;
        }

        public static MeshKit ShieldModel()
        {
            var k = new MeshKit(); var c = Shiny(0x5FD8FF);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.6283f, y = 0.95f + (i % 2 == 0 ? 0.25f : -0.25f);
                k.Ball(new Vector3(Mathf.Cos(a) * 0.95f, y, Mathf.Sin(a) * 0.95f), Vector3.one * 0.1f, c, 8);
            }
            return k;
        }

        public static MeshKit PadModel()
        {
            var k = new MeshKit();
            k.Tube(Vector3.zero, Vector3.up * 0.1f, 0.85f, 0.8f, Shiny(0x3A3450), 20).Tube(Vector3.up * 0.1f, Vector3.up * 0.17f, 0.68f, 0.62f, Shiny(0xFF9A3C), 20);
            for (int i = 0; i < 3; i++) k.Tube(new Vector3(0, 0.17f, -0.3f + i * 0.28f), new Vector3(0, 0.19f, -0.08f + i * 0.28f), 0.16f, 0f, Glow, 3);
            return k;
        }

        /// <summary>Duman bombasının bulutu: üst üste binen gri toplar.</summary>
        public static MeshKit SmokeModel()
        {
            var k = new MeshKit(); var rng = new System.Random(5);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 2.39996f, r = 2.7f * Mathf.Sqrt((i + 0.5f) / 26f), s = 0.75f + 0.55f * (float)rng.NextDouble();
                k.Ball(new Vector3(Mathf.Cos(a) * r, 0.5f + 1.5f * (float)rng.NextDouble(), Mathf.Sin(a) * r), Vector3.one * s, G(0x9AA5B8, 0xE6ECF5), 8, true, 0.12f, i);
            }
            return k;
        }

        public static MeshKit CubeModel(Color c) { return new MeshKit().Box(Vector3.zero, Vector3.one * 0.5f, Paint.Flat(c)); }

        public static MeshKit TrapModel()
        {
            var k = new MeshKit();
            var goo = Shiny(0x7DE03A);
            k.Ball(Vector3.up * 0.03f, new Vector3(0.85f, 0.06f, 0.85f), goo, 18);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.8976f, r = 0.72f + 0.12f * (i % 2);
                k.Ball(new Vector3(Mathf.Cos(a) * r, 0.03f, Mathf.Sin(a) * r), new Vector3(0.24f, 0.05f, 0.24f), goo, 10);
                k.Ball(new Vector3(Mathf.Cos(a) * r * 0.5f, 0.08f, Mathf.Sin(a) * r * 0.5f), Vector3.one * (0.05f + 0.02f * (i % 3)), goo, 8);
            }
            return k;
        }

        public static MeshKit TrackModel()
        {
            Paint p = Paint.Flat(C(0xFFE07A));
            return new MeshKit().Ball(new Vector3(-0.13f, 0.04f, 0.12f), new Vector3(0.075f, 0.018f, 0.14f), p, 8).Ball(new Vector3(0.13f, 0.04f, -0.12f), new Vector3(0.075f, 0.018f, 0.14f), p, 8);
        }

        public static MeshKit RingModel(Color c)
        {
            var k = new MeshKit();
            for (int i = 0; i < 48; i++)
            {
                float a = i * 0.1309f, b = a + 0.1309f;
                k.Quad(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), new Vector3(Mathf.Cos(b) * 0.94f, 0.012f, Mathf.Sin(b) * 0.94f), new Vector3(Mathf.Cos(a) * 0.94f, 0.012f, Mathf.Sin(a) * 0.94f), Vector3.up, Paint.Flat(c), 0f, 1f);
            }
            return k;
        }
    }
}
