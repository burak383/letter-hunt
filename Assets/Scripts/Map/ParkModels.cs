using UnityEngine;

namespace LetterHunt
{
    /// <summary>Eğlence Parkı: çadırlar, oyun tezgâhları, çalı labirenti, atlıkarınca, dönme dolap.</summary>
    public static partial class ModelFactory
    {
        static readonly Paint[] Candy = { Shiny(0xF2473F), Shiny(0x2F8DF5), Shiny(0xFFC928), Shiny(0x4FC95A), Shiny(0xC74BE0), Shiny(0xFF7FB2), Shiny(0x2FC9C0) };
        static readonly Paint Cream = new Paint(C(0xE6DCC8), C(0xFFFBF0)), HedgeP = L(0x1B5A34, 0x6FBF4A), WoodLight = G(0x9C6B42, 0xD9A56E);

        static float ParkBare(ForestLayout map, Vector2 p)
        {
            float wob = (Noise(p.x * 0.8f, p.y * 0.8f + 20) - 0.5f) * 0.7f, d = Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y)) + wob;
            float b = Mathf.Max(Smooth(2.9f, 2.2f, d), Smooth(8f, 7.2f, p.magnitude + wob));
            foreach (var s in map.Spinners) b = Mathf.Max(b, Smooth(s.Radius + 1.7f, s.Radius + 1f, (p - s.Pos).magnitude));
            foreach (var s in map.Stations) b = Mathf.Max(b, Smooth(3f, 2.2f, (p - s).magnitude + wob));
            foreach (var s in map.Passages) b = Mathf.Max(b, Smooth(2.4f, 1.7f, (p - s).magnitude));
            foreach (var r in map.Roofs) if (Mathf.Abs(p.x - r.Pos.x) < r.Half.x && Mathf.Abs(p.y - r.Pos.y) < r.Half.y) b = 1f;
            if (p.x > 9f && p.x < 33f && p.y > -12f && p.y < 12f) b = Mathf.Max(b, 0.9f);
            return b;
        }

        static Color ParkGround(ForestLayout map, Vector2 p, float n, float fine)
        {
            var g = Color.Lerp(GrassA, GrassB, n);
            float bare = ParkBare(map, p);
            Color path = Color.Lerp(C(0xE7C9A0), C(0xF3DDB9), fine);
            if (p.x > 9f && p.x < 33f && p.y > -12f && p.y < 12f && Mathf.Abs(p.y) > 2.4f) path = Color.Lerp(C(0xC9A468), C(0xDDBB80), fine);
            else if (p.magnitude < 7.6f)
            {
                float a = Mathf.Repeat(Mathf.Atan2(p.y, p.x) / 6.2832f * 16f, 2f);
                path = Color.Lerp(a < 1f ? C(0xF08A7A) : C(0xFFF1DC), path, 0.25f); // sirk yıldızı
            }
            return Color.Lerp(g, path, bare);
        }

        static bool AddParkProp(MeshKit k, Vector3 p, Obstacle o, float detail)
        {
            switch (o.Kind)
            {
                case Prop.Tent: AddTent(k, p, o.Radius, o.Variant); return true;
                case Prop.Booth: AddBooth(k, p, o); return true;
                case Prop.Hedge:
                {
                    bool h = o.Half.x > o.Half.y;
                    float len = h ? o.Half.x : o.Half.y;
                    var ax = h ? Vector3.right : Vector3.forward;
                    k.Box(p + Vector3.up * 1.15f, new Vector3(h ? len : 0.3f, 1.15f, h ? 0.3f : len), new Paint(HedgeP.Lo, Color.Lerp(HedgeP.Lo, HedgeP.Hi, 0.5f)));
                    var rng = new System.Random(o.Variant);
                    int n = Mathf.RoundToInt(len * 2f / 1.0f);
                    for (int i = 0; i < n; i++) k.Foliage(p + ax * (-len + (i + 0.5f) * 2f * len / n) + Vector3.up * 1.3f, new Vector3(h ? 0.7f : 0.42f, 1.3f, h ? 0.42f : 0.7f), HedgeP, (int)(75 * detail), 0.15f, rng);
                    if (o.Variant % 3 == 0) for (int i = 0; i < 6; i++) k.Ball(p + ax * F(rng, -len, len) + new Vector3(h ? 0 : 0.46f, F(rng, 0.5f, 2.2f), h ? -0.46f : 0), Vector3.one * 0.08f, Candy[rng.Next(Candy.Length)], 7);
                    return true;
                }
                case Prop.Pillar:
                    k.Tube(p, p + Vector3.up * 5f, 0.55f, 0.45f, Cream, 16, false);
                    for (int i = 0; i < 8; i++) { float a = i * 0.7854f; k.Box(p + new Vector3(Mathf.Cos(a) * 0.52f, 2.2f, Mathf.Sin(a) * 0.52f), new Vector3(0.1f, 0.7f, 0.1f), Buckle); }
                    return true;
                case Prop.Wall:
                {
                    bool h = o.Half.x > o.Half.y;
                    float len = h ? o.Half.x : o.Half.y, t = h ? o.Half.y : o.Half.x;
                    int n = Mathf.Max(1, Mathf.RoundToInt(len * 2f / 0.7f));
                    for (int i = 0; i < n; i++)
                    {
                        float a = -len + (i + 0.5f) * 2f * len / n;
                        k.Box(p + (h ? new Vector3(a, o.Height / 2, 0) : new Vector3(0, o.Height / 2, a)), new Vector3(h ? len / n : t, o.Height / 2, h ? t : len / n), i % 2 == 0 ? CanvasRed : Cream);
                    }
                    k.Box(p + Vector3.up * o.Height, new Vector3(o.Half.x + 0.05f, 0.1f, o.Half.y + 0.05f), Buckle);
                    return true;
                }
                case Prop.Post:
                    var bal = Candy[o.Variant % Candy.Length];
                    k.Tube(p, p + Vector3.up * 0.3f, 0.22f, 0.15f, Cream, 10);
                    for (int i = 0; i < 9; i++) k.Tube(p + Vector3.up * (0.3f + i * 0.45f), p + Vector3.up * (0.75f + i * 0.45f), 0.085f, 0.085f, i % 2 == 0 ? CanvasRed : Cream, 9, false);
                    k.Ball(p + Vector3.up * 4.5f, Vector3.one * 0.28f, Glow, 14);
                    for (int i = 0; i < 3; i++)
                    {
                        float a = o.Variant + i * 2.1f; var q = p + new Vector3(Mathf.Cos(a) * 0.4f, 3.2f + i * 0.35f, Mathf.Sin(a) * 0.4f);
                        k.Capsule(p + Vector3.up * 2f, q, 0.01f, Cream, 4).Ball(q + Vector3.up * 0.25f, new Vector3(0.23f, 0.29f, 0.23f), Candy[(o.Variant + i) % Candy.Length], 12);
                    }
                    return true;
                case Prop.Log: // park bankı
                {
                    bool h = o.Half.x > o.Half.y;
                    Vector3 D(float a, float y, float b) { return h ? new Vector3(a, y, b) : new Vector3(b, y, a); }
                    for (int i = -1; i <= 1; i++) k.Box(p + D(0, 0.45f, i * 0.2f), D(1.35f, 0.04f, 0.085f), WoodLight);
                    for (int i = 0; i < 2; i++) k.Box(p + D(0, 0.62f + i * 0.17f, 0.32f), D(1.35f, 0.06f, 0.03f), WoodLight);
                    for (int s = -1; s <= 1; s += 2) k.Box(p + D(s * 1.1f, 0.22f, 0), D(0.05f, 0.22f, 0.28f), Steel).Box(p + D(s * 1.1f, 0.6f, 0.34f), D(0.05f, 0.26f, 0.03f), Steel);
                    return true;
                }
            }
            return false;
        }

        static void AddTent(MeshKit k, Vector3 p, float r, int v)
        {
            var c = Candy[v % Candy.Length];
            const int n = 14;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.28318f / n, b = (i + 1) * 6.28318f / n, m = (a + b) / 2;
                Vector3 d0 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), d1 = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), o = new Vector3(Mathf.Cos(m), 0, Mathf.Sin(m));
                var paint = i % 2 == 0 ? c : Cream;
                k.Quad(p + d0 * r, p + d1 * r, p + d1 * r * 0.97f + Vector3.up * 2.4f, p + d0 * r * 0.97f + Vector3.up * 2.4f, o, paint, 0f, 1f);
                Vector3 e0 = p + d0 * (r + 0.4f) + Vector3.up * 2.3f, e1 = p + d1 * (r + 0.4f) + Vector3.up * 2.3f, t = p + Vector3.up * 4.7f, q0 = Vector3.Lerp(e0, t, 0.45f) + Vector3.down * 0.35f, q1 = Vector3.Lerp(e1, t, 0.45f) + Vector3.down * 0.35f;
                k.Quad(e0, e1, q1, q0, o + Vector3.up, paint, 0f, 0.5f).Quad(q0, q1, t, t, o + Vector3.up, paint, 0.5f, 1f);
                k.Ball(p + o * (r + 0.4f) + Vector3.up * 2.2f, new Vector3(0.24f, 0.2f, 0.24f), i % 2 == 0 ? Cream : c, 8);
            }
            var top = p + Vector3.up * 4.7f;
            k.Tube(top, top + Vector3.up * 0.8f, 0.04f, 0.04f, Buckle, 6).Ball(top + Vector3.up * 0.8f, Vector3.one * 0.09f, Buckle, 8);
            k.Quad(top + Vector3.up * 0.4f, top + new Vector3(0.7f, 0.55f, 0), top + new Vector3(0.7f, 0.6f, 0), top + Vector3.up * 0.78f, Vector3.back, c, 0f, 1f).Quad(top + Vector3.up * 0.4f, top + new Vector3(0.7f, 0.55f, 0), top + new Vector3(0.7f, 0.6f, 0), top + Vector3.up * 0.78f, Vector3.forward, c, 0f, 1f);
        }

        static void AddBooth(MeshKit k, Vector3 p, Obstacle o)
        {
            bool wide = o.Half.x > o.Half.y;
            float a = wide ? o.Half.x : o.Half.y, b = wide ? o.Half.y : o.Half.x;
            System.Func<float, float, float, Vector3> at = (x, y, z) => p + (wide ? new Vector3(x, y, z) : new Vector3(z, y, x));
            System.Func<float, float, float, Vector3> dim = (x, y, z) => wide ? new Vector3(x, y, z) : new Vector3(z, y, x);
            var c = Candy[o.Variant % Candy.Length]; var c2 = Candy[(o.Variant + 2) % Candy.Length];
            k.Box(at(0, 0.5f, 0), dim(a, 0.5f, b), c).Box(at(0, 1.04f, 0), dim(a + 0.08f, 0.05f, b + 0.08f), WoodLight).Box(at(0, 1.7f, 0), dim(a * 0.96f, 0.65f, 0.05f), Cream);
            for (int s = -1; s <= 1; s += 2)
                for (int e = -1; e <= 1; e += 2) k.Tube(at(s * a * 0.94f, 1f, e * b * 0.92f), at(s * a * 0.94f, 2.4f, e * b * 0.92f), 0.055f, 0.055f, Cream, 7, false);
            for (int e = -1; e <= 1; e += 2)
            {
                for (int i = 0; i < 6; i++)
                {
                    float x0 = -a - 0.15f + i * (2 * a + 0.3f) / 6f, x1 = x0 + (2 * a + 0.3f) / 6f;
                    k.Quad(at(x0, 2.25f, e * (b + 0.35f)), at(x1, 2.25f, e * (b + 0.35f)), at(x1, 2.85f, 0), at(x0, 2.85f, 0), Vector3.up, i % 2 == 0 ? c : Cream, 0f, 1f);
                }
                for (int i = 0; i < 4; i++) // ödül oyuncaklar
                {
                    var q = at(-a * 0.7f + i * a * 0.47f, 1.26f, e * b * 0.45f); var t = Candy[(o.Variant + i) % Candy.Length];
                    k.Ball(q, new Vector3(0.15f, 0.17f, 0.15f), t, 10).Ball(q + Vector3.up * 0.23f, Vector3.one * 0.12f, t, 10).Ball(q + new Vector3(0.08f, 0.33f, 0), Vector3.one * 0.05f, t, 7).Ball(q + new Vector3(-0.08f, 0.33f, 0), Vector3.one * 0.05f, t, 7);
                }
                for (int i = 0; i < 5; i++) k.Ball(at(-a * 0.8f + i * a * 0.4f, 0.55f, e * (b + 0.01f)), dim(0.17f, 0.17f, 0.03f), i % 2 == 0 ? Cream : c2, 10);
            }
        }

        static void AddBalloonPile(MeshKit k, Bush b, int i)
        {
            var rng = new System.Random(i * 13 + 5);
            var p = new Vector3(b.Pos.x, 0, b.Pos.y);
            for (int j = 0; j < 30; j++)
            {
                float a = j * 0.6283f + (j / 10) * 0.3f, y = 0.32f + (j / 10) * 0.48f, r = b.Radius * (0.98f - (j / 10) * 0.1f), s = F(rng, 0.3f, 0.4f);
                k.Ball(p + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(s, s * 1.12f, s), Candy[rng.Next(Candy.Length)], 12);
            }
        }

        static void AddParkRoof(MeshKit k, Vector3 p, Roofed r)
        {
            float hx = r.Half.x + 0.4f, hz = r.Half.y + 0.4f;
            if (r.Cave) // korku tüneli
            {
                int n = 12;
                for (int i = 0; i < n; i++)
                {
                    float x0 = -hx + i * 2 * hx / n, x1 = x0 + 2 * hx / n;
                    for (int j = 0; j < 8; j++)
                    {
                        float a = j * Mathf.PI / 8, b = a + Mathf.PI / 8;
                        k.Quad(p + new Vector3(x0, 3f + Mathf.Sin(a) * 1.3f, Mathf.Cos(a) * hz), p + new Vector3(x1, 3f + Mathf.Sin(a) * 1.3f, Mathf.Cos(a) * hz), p + new Vector3(x1, 3f + Mathf.Sin(b) * 1.3f, Mathf.Cos(b) * hz), p + new Vector3(x0, 3f + Mathf.Sin(b) * 1.3f, Mathf.Cos(b) * hz), new Vector3(0, Mathf.Sin(a + 0.2f), Mathf.Cos(a + 0.2f)), i % 2 == 0 ? Shiny(0x5B3AA8) : Shiny(0x2B2148), 0.2f, 1f);
                    }
                }
                for (int s = -1; s <= 1; s += 2) // girişteki sevimli hayalet yüzü
                {
                    var f = p + new Vector3(s * (hx + 0.05f), 3.7f, 0);
                    k.Ball(f, new Vector3(0.25f, 0.95f, 1.0f), Cream, 18);
                    for (int e = -1; e <= 1; e += 2) k.Ball(f + new Vector3(s * 0.2f, 0.18f, e * 0.36f), new Vector3(0.08f, 0.24f, 0.17f), Pupil, 12);
                    k.Ball(f + new Vector3(s * 0.21f, -0.35f, 0), new Vector3(0.07f, 0.2f, 0.3f), Throat, 12);
                }
                return;
            }
            var top = p + Vector3.up * 6f;
            Vector3[] q = { p + new Vector3(-hx, 2.95f, -hz), p + new Vector3(hx, 2.95f, -hz), p + new Vector3(hx, 2.95f, hz), p + new Vector3(-hx, 2.95f, hz) };
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 6; j++)
                {
                    Vector3 a = Vector3.Lerp(q[i], q[(i + 1) % 4], j / 6f), b = Vector3.Lerp(q[i], q[(i + 1) % 4], (j + 1) / 6f), o = (a + b) / 2 - p;
                    k.Quad(a, b, top, top, new Vector3(o.x, 3f, o.z), j % 2 == 0 ? CanvasRed : Cream, 0f, 1f).Quad(a, b, top, top, new Vector3(-o.x, -3f, -o.z), Cream, 0f, 1f);
                    k.Ball((a + b) / 2 + Vector3.down * 0.05f, Vector3.one * 0.2f, j % 2 == 0 ? Cream : Buckle, 8);
                }
            k.Tube(top, top + Vector3.up * 1f, 0.05f, 0.05f, Buckle, 6).Ball(top + Vector3.up, Vector3.one * 0.16f, Buckle, 10);
        }

        public static MeshKit CarouselModel(Spinner s)
        {
            var k = new MeshKit();
            float r = s.Radius;
            k.Tube(Vector3.zero, Vector3.up * 0.05f, r, r, Buckle, 28);
            const int n = 16;
            for (int i = 0; i < n; i++)
            {
                float a = i * 6.28318f / n, b = (i + 1) * 6.28318f / n;
                Vector3 d0 = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), d1 = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), u = Vector3.up;
                k.Quad(d0 * 0.5f + u * 0.06f, d1 * 0.5f + u * 0.06f, d1 * r * 0.95f + u * 0.06f, d0 * r * 0.95f + u * 0.06f, u, i % 2 == 0 ? Cream : Candy[(i / 2) % Candy.Length], 1f, 1f);
                k.Quad(d0 * (r + 0.3f) + u * 4f, d1 * (r + 0.3f) + u * 4f, u * 5.6f, u * 5.6f, (d0 + d1) + u * 2, i % 2 == 0 ? Cream : CanvasRed, 0f, 1f).Quad(d0 * (r + 0.3f) + u * 4f, d1 * (r + 0.3f) + u * 4f, u * 5.6f, u * 5.6f, -(d0 + d1) - u * 2, Cream, 0f, 1f);
                k.Ball((d0 + d1).normalized * (r + 0.3f) + u * 3.92f, Vector3.one * 0.17f, i % 2 == 0 ? Glow : Buckle, 8);
            }
            for (int i = 0; i < 6; i++) // küçük atlar (yüksekte, çarpışmaz)
            {
                float a = i * 1.0472f; Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), f = new Vector3(d.z, 0, -d.x) * Mathf.Sign(s.Omega), p = d * r * 0.72f + Vector3.up * (2.35f + (i % 2) * 0.25f);
                var c = Candy[i % Candy.Length];
                k.Tube(d * r * 0.72f + Vector3.up * 1.9f, d * r * 0.72f + Vector3.up * 4.4f, 0.03f, 0.03f, Buckle, 6, false);
                k.Capsule(p - f * 0.28f, p + f * 0.28f, 0.17f, c, 10).Capsule(p + f * 0.32f + Vector3.up * 0.08f, p + f * 0.46f + Vector3.up * 0.4f, 0.1f, c, 8).Ball(p + f * 0.56f + Vector3.up * 0.42f, Vector3.one * 0.12f, c, 8).Ball(p - f * 0.48f, Vector3.one * 0.1f, Buckle, 7);
                for (int l = 0; l < 4; l++) k.Capsule(p + f * ((l & 1) * 0.5f - 0.25f) + d * ((l >> 1) * 0.16f - 0.08f), p + f * ((l & 1) * 0.7f - 0.35f) + d * ((l >> 1) * 0.16f - 0.08f) + Vector3.down * 0.35f, 0.045f, Cream, 6);
            }
            return k;
        }

        public static MeshKit WheelModel()
        {
            var k = new MeshKit();
            for (int e = -1; e <= 1; e += 2)
                for (int i = 0; i < 40; i++)
                {
                    float a = i * 0.15708f, b = a + 0.15708f;
                    k.Capsule(new Vector3(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 15f, e * 1.3f), new Vector3(Mathf.Cos(b) * 15f, Mathf.Sin(b) * 15f, e * 1.3f), 0.2f, i % 2 == 0 ? CanvasRed : Cream, 7);
                    if (i % 4 == 0) k.Tube(new Vector3(0, 0, e * 1.3f), new Vector3(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 15f, e * 1.3f), 0.13f, 0.1f, Cream, 6, false);
                    if (i % 2 == 0) k.Ball(new Vector3(Mathf.Cos(a) * 15.3f, Mathf.Sin(a) * 15.3f, e * 1.35f), Vector3.one * 0.3f, Glow, 8);
                }
            k.Tube(new Vector3(0, 0, -2f), new Vector3(0, 0, 2f), 0.9f, 0.9f, Buckle, 16);
            return k;
        }

        public static MeshKit WheelCabin(int i)
        {
            var c = Candy[i % Candy.Length];
            var k = new MeshKit().Ball(new Vector3(0, -1.9f, 0), new Vector3(1.25f, 0.75f, 1.15f), c, 14).Ball(new Vector3(0, -0.55f, 0), new Vector3(1.4f, 0.45f, 1.25f), c, 14);
            for (int s = 0; s < 4; s++) k.Tube(new Vector3((s & 1) * 2f - 1f, -1.8f, (s >> 1) * 1.8f - 0.9f), new Vector3((s & 1) * 2f - 1f, -0.5f, (s >> 1) * 1.8f - 0.9f), 0.06f, 0.06f, Cream, 6, false);
            return k;
        }

        static void AddParkEdge(MeshKit k, float detail)
        {
            float h = ForestLayout.Half;
            var rng = new System.Random(77);
            for (int side = 0; side < 4; side++)
            {
                bool x = side < 2; float s = side % 2 == 0 ? 1f : -1f;
                System.Func<float, float, float, Vector3> at = (a, y, d) => x ? new Vector3(a, y, s * (h + d)) : new Vector3(s * (h + d), y, a);
                for (float a = -h; a < h; a += 0.75f) k.Box(at(a + 0.37f, 0.6f, 0.15f), x ? new Vector3(0.22f, 0.6f, 0.05f) : new Vector3(0.05f, 0.6f, 0.22f), Mathf.RoundToInt(a / 0.75f) % 2 == 0 ? Candy[side] : Cream);
                k.Box(at(0, 0.85f, 0.2f), x ? new Vector3(h, 0.07f, 0.05f) : new Vector3(0.05f, 0.07f, h), Cream);
                for (int i = 0; i < 12; i++) // bayrak ipleri
                {
                    float a0 = -h + i * h / 6f; k.Tube(at(a0, 0, 0.4f), at(a0, 4.2f, 0.4f), 0.09f, 0.07f, Cream, 7, false);
                    for (int f = 0; f < 6; f++) { float t = (f + 0.5f) / 6f, y = 4.1f - Mathf.Sin(t * Mathf.PI) * 0.8f; k.Tube(at(a0 + t * h / 6f, y, 0.4f), at(a0 + t * h / 6f, y - 0.55f, 0.4f), 0.2f, 0f, Candy[(i + f) % Candy.Length], 4); }
                }
                for (int i = 0; i < 11; i++) AddTree(k, at(-h - 2f + i * (2 * h + 4f) / 10f + F(rng, -1f, 1f), 0, F(rng, 3f, 6f)), 0.42f, rng.Next(1000), detail * 0.55f);
                for (int i = 0; i < 3; i++) AddTent(k, at(-h * 0.66f + i * h * 0.66f, 0, F(rng, 12f, 15f)), 4.6f, rng.Next(1000));
            }
            // Dönme dolabın ayakları
            for (int e = -1; e <= 1; e += 2) for (int s = -1; s <= 1; s += 2) k.Tube(new Vector3(-6f + s * 8f, 0, 58f + e * 2.4f), new Vector3(-6f, 19f, 58f + e * 1.9f), 0.5f, 0.35f, Shiny(0x2F8DF5), 10, false);
            // Lunapark treni rayı
            var prev = Vector3.zero;
            for (int i = 0; i <= 90; i++)
            {
                float a = i * 6.28318f / 90; var c = new Vector3(56f + Mathf.Cos(a) * 9f, 9f + 5.5f * Mathf.Sin(a * 3f) + 2f * Mathf.Cos(a * 2f), Mathf.Sin(a) * 30f);
                if (i > 0) for (int s = -1; s <= 1; s += 2) k.Capsule(prev + Vector3.right * s * 0.6f, c + Vector3.right * s * 0.6f, 0.13f, CanvasRed, 6);
                if (i % 5 == 0) k.Tube(new Vector3(c.x, 0, c.z), c, 0.16f, 0.13f, Cream, 6, false);
                prev = c;
            }
        }

        // ------------------------------------------------------------ YENİ GÖREV VE TUZAK MODELLERİ
        public static readonly Color[] TaskColors = { C(0x4DF0FF), C(0xFF8A3D), C(0xFFD93D), C(0xFF6FD8), C(0x7DFF8A) };
        public static readonly string[] TaskNames = { "Kristal", "Kablo", "Şifre", "Zamanlama", "Pil taşıma" };

        public static MeshKit SnareModel()
        {
            var k = new MeshKit();
            for (int i = 0; i < 12; i++)
            {
                float a = i * 0.5236f, b = a + 0.5236f; Vector3 p = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), q = new Vector3(Mathf.Cos(b), 0, Mathf.Sin(b)), u = Vector3.up * 0.06f;
                k.Capsule(p * 0.9f + u, q * 0.9f + u, 0.045f, CanvasRed, 6).Capsule(p * 0.55f + u, q * 0.55f + u, 0.022f, Cream, 5).Capsule(u, p * 0.9f + u, 0.022f, Cream, 5);
            }
            return k;
        }

        public static MeshKit BatteryModel()
        {
            return new MeshKit().Tube(Vector3.zero, Vector3.up * 0.55f, 0.2f, 0.2f, Shiny(0x4FC95A), 14).Tube(Vector3.up * 0.4f, Vector3.up * 0.56f, 0.205f, 0.205f, Black, 14).Tube(Vector3.up * 0.55f, Vector3.up * 0.63f, 0.08f, 0.08f, Metal, 10)
                .Box(new Vector3(0, 0.22f, -0.19f), new Vector3(0.09f, 0.025f, 0.03f), Tooth).Box(new Vector3(0, 0.22f, -0.19f), new Vector3(0.025f, 0.09f, 0.03f), Tooth);
        }

        public static MeshKit GateModel()
        {
            var k = new MeshKit(); var g = Paint.Flat(C(0x8BFF9A));
            for (int i = 0; i < 16; i++) { float a = i * 0.19635f, b = a + 0.19635f; k.Capsule(new Vector3(Mathf.Cos(a) * 1.7f, 0.6f + Mathf.Sin(a) * 2.6f, 0), new Vector3(Mathf.Cos(b) * 1.7f, 0.6f + Mathf.Sin(b) * 2.6f, 0), 0.2f, i % 2 == 0 ? Shiny(0x3FCF5A) : Tooth, 10); }
            for (int s = -1; s <= 1; s += 2) k.Tube(new Vector3(s * 1.7f, 0, 0), new Vector3(s * 1.7f, 0.7f, 0), 0.32f, 0.22f, StoneBase, 10);
            k.Tube(Vector3.up * 0.02f, Vector3.up * 0.06f, GameConfig.GateRange, GameConfig.GateRange, g, 28).Tube(new Vector3(0, 3.4f, 0), new Vector3(0, 28f, 0), 0.14f, 0.14f, g, 6, false);
            return k;
        }
    }
}
