using UnityEngine;

namespace LetterHunt
{
    /// <summary>Gizemli Orman'ın görünümü: çimen, çiçek, ağaç, kütük ev, dağlar.</summary>
    public static partial class ModelFactory
    {
        static Paint G(int lo, int hi) { return new Paint(C(lo), C(hi)); }
        static Paint L(int lo, int hi) { return new Paint(C(lo), C(hi), true); }

        static readonly Paint Bark = G(0x4A3226, 0x755039), BarkRoot = G(0x33231B, 0x4A3226), BarkTop = G(0x755039, 0x5A3D2C), LogWood = G(0x4A3024, 0x76503A), LogEnd = G(0xA9794E, 0xC99A66), Plank = G(0x6B4630, 0x8D6243),
            FenceWood = G(0x4B3527, 0x85624A), RockP = G(0x4F5E70, 0x9FB0BC), RockWarm = G(0x5A5F6C, 0xB4B5B0), MossP = G(0x3F7A35, 0x8CC34A), StoneBase = G(0x59616F, 0x8E98A3),
            TileA = G(0xC9441F, 0xF07A35), TileB = G(0xB83A1C, 0xE2662B), Glow = Paint.Flat(C(0xFFD98A)), Frame = G(0x3A261C, 0x5C3F2D),
            IronP = G(0x2C3444, 0x4B566B), GoldP = G(0xD89A1E, 0xFFD75A), CanvasRed = G(0xB8322B, 0xF0594A);
        static readonly Paint[] Canopy = { L(0x17502F, 0x6CC24A), L(0x1B5A34, 0x86CC4B), L(0x14492F, 0x55AE4C), L(0x245F2C, 0x9AD24F) };
        static readonly Paint Cypress = L(0x123F2C, 0x4FA24A);
        static readonly Paint[] GrassP = { L(0x2E8B35, 0x8FD94B), L(0x379A38, 0xA8E455), L(0x25803A, 0x6FCB4C) };
        static readonly Paint StemP = L(0x2A7A33, 0x5DB544);
        static readonly Paint[] Petals = { L(0xE85C94, 0xFF9CC0), L(0xE9EDF2, 0xFFFFFF), L(0x35B9D6, 0x8BEBF5), L(0xF2B21D, 0xFFE05A), L(0xE64A4A, 0xFF8A70) };
        static readonly Paint FlowerHeart = L(0xF0A818, 0xFFD23F);

        /// <summary>Çimen/yaprak yoğunluğu; grafik ayarından gelir.</summary>
        public static float Detail = 1f;

        static float F(System.Random r, float a, float b) { return a + (float)r.NextDouble() * (b - a); }

        // ------------------------------------------------------------ ZEMİN
        static float Hash(int x, int y)
        {
            unchecked { int h = x * 374761393 + y * 668265263; h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        }

        /// <summary>0..1 arası yumuşak gürültü.</summary>
        public static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
        }

        static float Smooth(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }

        /// <summary>Noktanın ne kadar patika olduğu: 0 çimen, 1 kum.</summary>
        public static float PathAt(ForestLayout map, Vector2 p)
        {
            float wob = (Noise(p.x * 0.9f + 40, p.y * 0.9f) - 0.5f) * 0.9f;
            float best = Smooth(6.3f, 5.2f, p.magnitude + wob);
            foreach (var s in map.Stations)
            {
                float len = s.magnitude;
                var dir = s / len;
                float along = Vector2.Dot(p, dir);
                if (along < 0f || along > len + 1.5f) continue;
                float lat = Mathf.Abs(p.x * -dir.y + p.y * dir.x - Mathf.Sin(along * 0.32f) * 1.6f * Mathf.Clamp01((len - along) / 6f)) + wob;
                best = Mathf.Max(best, Smooth(1.55f, 0.85f, lat));
            }
            foreach (var g in map.Passages) best = Mathf.Max(best, Smooth(2.3f, 1.5f, (p - g).magnitude + wob));
            foreach (var r in map.Roofs)
                if (Mathf.Abs(p.x - r.Pos.x) < r.Half.x && Mathf.Abs(p.y - r.Pos.y) < r.Half.y) best = 1f;
            return best;
        }

        static readonly Color GrassA = C(0x33873A), GrassB = C(0x63B344), SandA = C(0xC9A468), SandB = C(0xE8CC92);

        public static Color GroundColor(ForestLayout map, Vector2 p)
        {
            if (map.Kind != MapKind.Forest) return UrbanGround(map, p);
            float n = Noise(p.x * 0.13f, p.y * 0.13f) * 0.65f + Noise(p.x * 0.7f + 9, p.y * 0.7f) * 0.35f;
            var g = Color.Lerp(GrassA, GrassB, n);
            float path = PathAt(map, p);
            if (path > 0f) g = Color.Lerp(g, Color.Lerp(SandA, SandB, Noise(p.x * 1.7f, p.y * 1.7f)), path);
            // Nesnelerin dibinde yumuşak gölge
            float d = 9f;
            var near = map.Near(p);
            for (int i = 0; i < near.Count; i++) d = Mathf.Min(d, near[i].Distance(p));
            float ao = 1f - 0.34f * (1f - Mathf.Clamp01(d / 0.9f));
            return new Color(g.r * ao, g.g * ao, g.b * ao, 1f);
        }

        /// <summary>Bir bölgenin çimen ve çiçekleri. density: 1 bilgisayar, telefonda daha az.</summary>
        public static void AddMeadow(MeshKit k, ForestLayout map, float x0, float y0, float size, float density, int seed)
        {
            var rng = new System.Random(seed);
            int tufts = (int)(size * size * 7.5f * density);
            for (int i = 0; i < tufts; i++)
            {
                var p = new Vector2(x0 + F(rng, 0, size), y0 + F(rng, 0, size));
                float path = BareAt(map, p);
                if (path > 0.25f || Inside(map, p, 0.02f)) continue;
                float lush = Noise(p.x * 0.16f + 77, p.y * 0.16f);
                float h = (0.17f + 0.32f * lush) * (1f - path) * F(rng, 0.75f, 1.2f);
                var paint = GrassP[Mathf.Min(2, (int)(Noise(p.x * 0.11f, p.y * 0.11f + 31) * 3f))];
                var o = new Vector3(p.x, 0f, p.y);
                for (int b = 0; b < 4; b++)
                {
                    float a = F(rng, 0, 6.283f), lean = F(rng, 0.15f, 0.55f) * h;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    k.Blade(o + new Vector3(F(rng, -0.14f, 0.14f), 0, F(rng, -0.14f, 0.14f)), new Vector3(-s, 0, c) * 0.032f, new Vector3(c * lean, h * F(rng, 0.8f, 1.25f), s * lean), paint);
                }
            }
            // Çiçekler öbek öbek, her öbek tek renk
            int patches = (int)(size * size * 0.075f);
            for (int i = 0; i < patches; i++)
            {
                var c = new Vector2(x0 + F(rng, 0, size), y0 + F(rng, 0, size));
                var petal = Petals[rng.Next(Petals.Length)];
                int n = (int)(rng.Next(26, 58) * density);
                float r = F(rng, 0.8f, 1.9f);
                for (int j = 0; j < n; j++)
                {
                    float a = F(rng, 0, 6.283f), q = r * Mathf.Sqrt((float)rng.NextDouble());
                    var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * q;
                    if (Mathf.Abs(p.x) > ForestLayout.Half || Mathf.Abs(p.y) > ForestLayout.Half || BareAt(map, p) > 0.2f || Inside(map, p, 0.05f)) continue;
                    AddFlower(k, new Vector3(p.x, 0, p.y), F(rng, 0.34f, 0.6f), F(rng, 0.085f, 0.135f), petal, rng);
                }
            }
        }

        static bool Inside(ForestLayout map, Vector2 p, float gap)
        {
            var near = map.Near(p);
            for (int i = 0; i < near.Count; i++) if (near[i].Distance(p) < gap) return true;
            return false;
        }

        static void AddFlower(MeshKit k, Vector3 p, float h, float r, Paint petal, System.Random rng)
        {
            float a = F(rng, 0, 6.283f);
            var tip = new Vector3(Mathf.Cos(a) * 0.07f, h, Mathf.Sin(a) * 0.07f);
            k.Blade(p, new Vector3(0.012f, 0, 0), tip, StemP);
            var up = new Vector3(Mathf.Cos(a) * 0.45f, 1f, Mathf.Sin(a) * 0.45f).normalized;
            var u = Vector3.Cross(up, Vector3.forward).normalized;
            var w = Vector3.Cross(up, u);
            for (int i = 0; i < 5; i++)
            {
                float t = i * 1.2566f;
                var d = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                k.Leaf(p + tip + d * r * 0.75f + up * 0.012f, d * r * 0.75f, Vector3.Cross(up, d) * r * 0.5f, Vector3.up, petal, 0.35f + 0.13f * i);
            }
            k.Leaf(p + tip + up * 0.026f, u * r * 0.36f, w * r * 0.36f, Vector3.up, FlowerHeart, 0.8f);
        }

        // ------------------------------------------------------------ AĞAÇLAR
        public static void AddTree(MeshKit k, Vector3 p, float radius, int variant, float detail)
        {
            var rng = new System.Random(variant * 31 + 7);
            float s = F(rng, 0.92f, 1.22f);
            if (variant % 5 == 0)
            {
                // Uzun, ince servi
                k.Tube(p, p + Vector3.up * 3.4f, radius * 0.8f, radius * 0.5f, Bark, 7, false);
                for (int i = 0; i < 5; i++)
                {
                    float r = (1.12f - i * 0.19f) * s;
                    k.Foliage(p + new Vector3(F(rng, -0.1f, 0.1f), (3.9f + i * 1.15f) * s, F(rng, -0.1f, 0.1f)), new Vector3(r, 1.15f, r), Cypress, (int)((110 - i * 13) * detail), 0.19f, rng, i * 0.1f, 0.6f + i * 0.1f);
                }
                return;
            }
            var paint = Canopy[variant % Canopy.Length];
            float bend = F(rng, 0, 6.283f);
            var mid = p + new Vector3(Mathf.Cos(bend) * 0.14f, 2.2f * s, Mathf.Sin(bend) * 0.14f);
            var top = p + new Vector3(Mathf.Cos(bend) * 0.35f, 4.4f * s, Mathf.Sin(bend) * 0.35f);
            k.Tube(p, p + Vector3.up * 0.35f, radius * 1.5f, radius * 0.95f, BarkRoot, 9, false); // kök boğazı
            k.Tube(p + Vector3.up * 0.3f, mid, radius * 0.95f, radius * 0.68f, Bark, 8, false);
            k.Tube(mid, top, radius * 0.68f, radius * 0.4f, BarkTop, 8, false);
            // Yandan yayılan dallar, her birinin ucunda bir yaprak kümesi
            int arms = 4 + rng.Next(2);
            for (int i = 0; i < arms; i++)
            {
                float a = bend + i * 6.283f / arms + F(rng, -0.3f, 0.3f), reach = F(rng, 1.05f, 1.6f) * s;
                var from = Vector3.Lerp(mid, top, 0.55f + 0.1f * (i % 3));
                var end = p + new Vector3(Mathf.Cos(a) * reach, (4.35f + (i % 2) * 0.75f) * s, Mathf.Sin(a) * reach);
                k.Tube(from, end, radius * 0.32f, radius * 0.14f, BarkTop, 5, false);
                float r = F(rng, 0.95f, 1.25f) * s;
                k.Foliage(end + Vector3.up * 0.25f, new Vector3(r, r * 0.68f, r), paint, (int)(125 * detail), 0.195f, rng, 0f, 0.82f);
            }
            k.Foliage(top + Vector3.up * 1.3f * s, new Vector3(1.4f, 0.98f, 1.4f) * s, paint, (int)(165 * detail), 0.2f, rng, 0.2f, 1f);
        }

        public static void AddBush(MeshKit k, Bush b, int i, float detail, MapKind kind = MapKind.Forest)
        {
            if (kind == MapKind.Factory) { AddJunkPile(k, b, i); return; }
            if (kind == MapKind.Park && i % 2 == 0) { AddBalloonPile(k, b, i); return; }
            var rng = new System.Random(i * 17 + 3);
            var p = new Vector3(b.Pos.x, 0, b.Pos.y);
            var c = Canopy[(i + 1) % Canopy.Length];
            bool bloom = i % 3 == 0;
            var petal = Petals[i / 3 % Petals.Length];
            // Ortası boş, çevresi yaprak: içindeki harf dışarıdan zor görünür
            for (int j = 0; j < 7; j++)
            {
                float a = j * 0.8976f + i;
                var o = p + new Vector3(Mathf.Cos(a) * b.Radius * 0.74f, F(rng, 0.62f, 0.8f), Mathf.Sin(a) * b.Radius * 0.74f);
                var r = new Vector3(0.68f, F(rng, 0.85f, 1.1f), 0.68f);
                k.Foliage(o, r, c, (int)(85 * detail), 0.135f, rng);
                if (!bloom) continue;
                for (int f = 0; f < 7; f++)
                {
                    float t = F(rng, 0, 6.283f), y = F(rng, 0.05f, 0.95f), q = Mathf.Sqrt(1 - y * y);
                    var d = new Vector3(Mathf.Cos(t) * q, y, Mathf.Sin(t) * q);
                    var u = Vector3.Cross(d, Vector3.forward).normalized;
                    var w = Vector3.Cross(d, u);
                    var fp = o + new Vector3(d.x * r.x, d.y * r.y, d.z * r.z) * 1.12f;
                    k.Leaf(fp, u * 0.12f, w * 0.05f, d, petal, 0.9f).Leaf(fp + d * 0.01f, w * 0.12f, u * 0.05f, d, petal, 0.6f);
                }
            }
        }

        // ------------------------------------------------------------ YAPILAR VE KAYALAR
        public static void AddProp(MeshKit k, Obstacle o, float detail)
        {
            var p = new Vector3(o.Pos.x, 0, o.Pos.y);
            if (AddUrbanProp(k, p, o, detail)) return;
            switch (o.Kind)
            {
                case Prop.Tree: AddTree(k, p, o.Radius, o.Variant, detail); break;
                case Prop.Rock: AddRock(k, p, o.Radius, o.Height, o.Variant); break;
                case Prop.Log:
                    bool h = o.Half.x > o.Half.y;
                    float len = h ? o.Half.x : o.Half.y;
                    var ax = h ? Vector3.right : Vector3.forward;
                    if (((int)(o.Pos.x * 10) & 1) == 0) { AddFence(k, p - ax * len, p + ax * len, 0.92f); break; }
                    var c = p + Vector3.up * 0.4f;
                    k.Tube(c - ax * len, c + ax * len, 0.4f, 0.37f, LogWood, 12, false);
                    k.Tube(c - ax * (len + 0.01f), c + ax * (len + 0.01f), 0.33f, 0.31f, LogEnd, 12);
                    k.Ball(c + Vector3.up * 0.3f, h ? new Vector3(0.75f, 0.17f, 0.3f) : new Vector3(0.3f, 0.17f, 0.75f), MossP, 9);
                    break;
                case Prop.Wall: AddLogWall(k, p, o); break;
                case Prop.Cage: AddCage(k, p, o.Radius); break;
                case Prop.Station:
                    k.Tube(p, p + Vector3.up * 0.3f, 0.66f, 0.56f, StoneBase, 9, true, true);
                    k.Tube(p + Vector3.up * 0.3f, p + Vector3.up * 0.9f, 0.3f, 0.26f, RockP, 8, false, true);
                    k.Tube(p + Vector3.up * 0.9f, p + Vector3.up * 1.05f, 0.3f, 0.42f, StoneBase, 9, true, true);
                    for (int i = 0; i < 5; i++)
                        k.Ball(p + new Vector3(Mathf.Cos(i * 1.2566f) * 0.62f, 0.12f, Mathf.Sin(i * 1.2566f) * 0.62f), new Vector3(0.19f, 0.16f, 0.19f), i % 2 == 0 ? MossP : RockWarm, 7, true, 0.1f, i);
                    break;
            }
        }

        static void AddRock(MeshKit k, Vector3 p, float r, float h, int v)
        {
            var paint = v % 2 == 0 ? RockP : RockWarm;
            k.Ball(p + Vector3.up * h * 0.36f, new Vector3(r * 1.05f, h * 0.64f, r * 1.05f), paint, 11, true, 0.09f, v);
            float a = v * 1.7f;
            k.Ball(p + new Vector3(Mathf.Cos(a) * r * 0.75f, h * 0.16f, Mathf.Sin(a) * r * 0.75f), new Vector3(r * 0.5f, h * 0.34f, r * 0.5f), paint, 9, true, 0.1f, v + 5);
            if (v % 3 != 0) k.Ball(p + Vector3.up * h * 0.84f, new Vector3(r * 0.62f, h * 0.18f, r * 0.62f), MossP, 10, false, 0.06f, v);
        }

        /// <summary>Hafif çarpık, elle çakılmış gibi duran ahşap çit.</summary>
        static void AddFence(MeshKit k, Vector3 a, Vector3 b, float height)
        {
            var d = b - a;
            int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 1.7f));
            for (int i = 0; i <= n; i++)
            {
                var p = a + d * ((float)i / n);
                float j = Hash((int)(p.x * 9), (int)(p.z * 9)) - 0.5f;
                k.Tube(p, p + new Vector3(j * 0.16f, height * (1.05f + j * 0.18f), -j * 0.12f), 0.105f, 0.085f, FenceWood, 6, true, true);
                if (i == n) break;
                var q = a + d * ((i + 1f) / n);
                float m = Hash((int)(q.x * 7), (int)(q.z * 5)) - 0.5f;
                k.Tube(p + Vector3.up * height * (0.82f + j * 0.12f), q + Vector3.up * height * (0.82f + m * 0.14f), 0.06f, 0.055f, FenceWood, 5, true, true);
                k.Tube(p + Vector3.up * height * (0.42f - m * 0.12f), q + Vector3.up * height * (0.42f + j * 0.14f), 0.06f, 0.055f, FenceWood, 5, true, true);
            }
        }

        static void AddLogWall(MeshKit k, Vector3 p, Obstacle o)
        {
            bool h = o.Half.x > o.Half.y;
            float len = h ? o.Half.x : o.Half.y;
            Vector3 ax = h ? Vector3.right : Vector3.forward, nr = h ? Vector3.forward : Vector3.right;
            k.Box(p + Vector3.up * 0.16f, new Vector3(o.Half.x + 0.1f, 0.16f, o.Half.y + 0.1f), StoneBase);
            const int rows = 8;
            float r = (o.Height - 0.3f) / rows * 0.5f;
            for (int i = 0; i < rows; i++)
            {
                float over = h ? 0.0f : 0.22f;
                var c = p + Vector3.up * (0.32f + r + i * r * 2f);
                k.Tube(c - ax * (len + over), c + ax * (len + over), r * 1.12f, r * 1.12f, i % 2 == 0 ? LogWood : Plank, 9, false);
                k.Tube(c - ax * (len + over + 0.01f), c + ax * (len + over + 0.01f), r * 0.98f, r * 0.98f, LogEnd, 9);
            }
            if (len < 1f) return;
            // Işıklı pencere (iki yüzde de görünür)
            var w = p + Vector3.up * 1.65f;
            Vector3 Dim(float a, float y, float t) { return h ? new Vector3(a, y, t) : new Vector3(t, y, a); }
            k.Box(w, Dim(0.5f, 0.46f, 0.27f), Frame);
            k.Box(w, Dim(0.4f, 0.36f, 0.285f), Glow);
            k.Box(w, Dim(0.035f, 0.38f, 0.3f), Frame);
            k.Box(w, Dim(0.42f, 0.035f, 0.3f), Frame);
            k.Box(w + Vector3.down * 0.5f, Dim(0.58f, 0.05f, 0.36f), Plank);
        }

        static void AddCage(MeshKit k, Vector3 p, float radius)
        {
            k.Tube(p, p + Vector3.up * 0.25f, radius + 0.08f, radius, StoneBase, 24);
            k.Tube(p + Vector3.up * 3.25f, p + Vector3.up * 3.5f, radius + 0.05f, radius + 0.05f, IronP, 24);
            k.Tube(p + Vector3.up * 3.5f, p + Vector3.up * 4.9f, radius * 1.08f, 0f, CanvasRed, 14, false, true);
            k.Ball(p + Vector3.up * 4.95f, Vector3.one * 0.24f, GoldP, 12);
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI * 2f / 18;
                var q = p + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (radius - 0.12f);
                k.Tube(q + Vector3.up * 0.2f, q + Vector3.up * 3.35f, 0.06f, 0.06f, IronP, 6, false);
            }
        }

        public static MeshKit RoofModel(Roofed r)
        {
            var k = new MeshKit();
            var p = new Vector3(r.Pos.x, 0, r.Pos.y);
            if (r.Style != MapKind.Forest) { AddUrbanRoof(k, p, r); return k; }
            if (r.Cave)
            {
                for (int i = 0; i <= 4; i++)
                {
                    var c = p + new Vector3(-r.Half.x + i * r.Half.x / 2f, 3.3f, 0);
                    k.Ball(c, new Vector3(2.0f, 0.9f, 3.2f), i % 2 == 0 ? RockP : RockWarm, 12, true, 0.08f, i + 40);
                    k.Ball(c + Vector3.up * 0.55f, new Vector3(1.5f, 0.45f, 2.1f), MossP, 10, false, 0.05f, i);
                }
                return k;
            }
            // Turuncu kiremitli çatı
            float hx = r.Half.x + 0.55f, hz = r.Half.y + 0.65f, rise = 2.35f;
            var b = p + Vector3.up * 2.9f;
            k.Gable(b, hx - 0.25f, hz - 0.1f, rise - 0.12f, Plank, LogWood);
            int rows = Mathf.RoundToInt(hz * 2.1f), cols = Mathf.RoundToInt(hx * 2f / 0.46f);
            float sl = Mathf.Sqrt(hz * hz + rise * rise);
            for (int s = -1; s <= 1; s += 2)
            {
                var down = new Vector3(0, -rise, s * hz) / sl;
                var nrm = new Vector3(0, hz, s * rise) / sl;
                for (int y = 0; y < rows; y++)
                    for (int x = 0; x < cols; x++)
                    {
                        float v = Hash(x * 3 + y * 17, y + s * 5);
                        var c = b + Vector3.up * rise + down * ((y + 0.15f) * sl / rows) + new Vector3(-hx + (x + (y % 2 == 0 ? 0.5f : 0.85f)) * 2f * hx / (cols + 0.35f), 0, 0) + nrm * (0.03f + v * 0.03f);
                        k.Tube(c + down * (sl / rows * 1.22f) + nrm * 0.05f, c, 0.25f, 0.2f, v < 0.5f ? TileA : TileB, 7, true);
                    }
                // Alın tahtaları
                for (int e = -1; e <= 1; e += 2)
                    k.Tube(b + new Vector3(e * hx, rise + 0.08f, 0), b + new Vector3(e * hx, -0.12f, s * (hz + 0.1f)), 0.1f, 0.1f, Frame, 6);
            }
            k.Tube(b + new Vector3(-hx - 0.1f, rise + 0.12f, 0), b + new Vector3(hx + 0.1f, rise + 0.12f, 0), 0.17f, 0.17f, TileB, 9);
            // Baca
            var ch = b + new Vector3(hx * 0.5f, rise * 0.75f, hz * 0.35f);
            k.Box(ch, new Vector3(0.32f, 0.85f, 0.32f), StoneBase);
            k.Box(ch + Vector3.up * 0.88f, new Vector3(0.4f, 0.09f, 0.4f), RockWarm);
            return k;
        }

        // ------------------------------------------------------------ UFUK
        /// <summary>Oyun alanının dışı: çit, sık orman, tepeler ve mavi dağlar. Oyuncular buraya giremez.</summary>
        public static void AddBackdrop(MeshKit k, float detail, MapKind kind = MapKind.Forest)
        {
            float h = ForestLayout.Half;
            if (kind != MapKind.Forest) { AddUrbanEdge(k, detail, kind); AddFar(k); return; }
            AddFence(k, new Vector3(-h, 0, -h), new Vector3(h, 0, -h), 1.25f); AddFence(k, new Vector3(-h, 0, h), new Vector3(h, 0, h), 1.25f);
            AddFence(k, new Vector3(-h, 0, -h), new Vector3(-h, 0, h), 1.25f); AddFence(k, new Vector3(h, 0, -h), new Vector3(h, 0, h), 1.25f);
            var rng = new System.Random(11);
            for (int side = 0; side < 4; side++)
                for (int i = 0; i < 17; i++)
                {
                    float t = -h - 3f + i * (2 * h + 6f) / 16f + F(rng, -1.2f, 1.2f), d = h + 2.6f + F(rng, 0f, 7f);
                    var p = side == 0 ? new Vector3(t, 0, d) : side == 1 ? new Vector3(t, 0, -d) : side == 2 ? new Vector3(d, 0, t) : new Vector3(-d, 0, t);
                    AddTree(k, p, F(rng, 0.36f, 0.5f), rng.Next(1000), detail * 0.6f);
                }
            AddFar(k);
        }

        static void AddFar(MeshKit k)
        {
            var rng = new System.Random(21);
            Paint hillA = G(0x2F7D38, 0x5FA844), hillB = G(0x286F3E, 0x4F9A48), far = G(0x1F5A40, 0x3F8450);
            for (int i = 0; i < 26; i++)
            {
                float a = i * 6.283f / 26 + F(rng, -0.08f, 0.08f), d = F(rng, 74f, 92f), w = F(rng, 15f, 24f);
                k.Ball(new Vector3(Mathf.Cos(a) * d, -2f, Mathf.Sin(a) * d), new Vector3(w, F(rng, 6f, 11f), w), i % 2 == 0 ? hillA : hillB, 18);
                // Tepelerin üstünde uzaktan ağaç gibi duran kümeler
                for (int j = 0; j < 5; j++)
                {
                    float b = a + F(rng, -0.13f, 0.13f), e = d + F(rng, -11f, 1f);
                    var q = new Vector3(Mathf.Cos(b) * e, F(rng, 4.5f, 7f), Mathf.Sin(b) * e);
                    k.Tube(new Vector3(q.x, 0, q.z), q, 0.4f, 0.3f, Bark, 5, false);
                    k.Ball(q + Vector3.up * 1.5f, new Vector3(F(rng, 2f, 3.2f), F(rng, 1.7f, 2.8f), F(rng, 2f, 3.2f)), far, 9, true, 0.12f, i * 5 + j);
                }
            }
            Paint near = G(0x2F6E93, 0x4C80A6), mount = G(0x4583AE, 0x5E94BE);
            for (int i = 0; i < 34; i++)
            {
                bool back = i % 2 == 0;
                float a = i * 6.283f / 34 + F(rng, -0.07f, 0.07f), d = back ? F(rng, 215f, 240f) : F(rng, 165f, 185f);
                float w = F(rng, 50f, 74f), y = back ? F(rng, 58f, 88f) : F(rng, 28f, 46f);
                AddPeak(k, new Vector3(Mathf.Cos(a) * d, -4f, Mathf.Sin(a) * d), w, y, back ? mount : near, i);
            }
        }

        static void AddPeak(MeshKit k, Vector3 p, float w, float h, Paint c, int seed)
        {
            const int seg = 11, rings = 5;
            var ring = new Vector3[rings + 1, seg];
            for (int y = 0; y <= rings; y++)
                for (int x = 0; x < seg; x++)
                {
                    float t = (float)y / rings, a = x * 6.283f / seg;
                    float r = w * Mathf.Pow(1f - t, 1.05f) * (0.78f + 0.44f * Hash(x + seed * 13, y / 2 + seed));
                    ring[y, x] = p + new Vector3(Mathf.Cos(a) * r, h * t * (y == rings ? 1f : 0.9f + 0.2f * Hash(x + seed * 7, y + 3)), Mathf.Sin(a) * r);
                }
            for (int y = 0; y < rings; y++)
                for (int x = 0; x < seg; x++)
                {
                    int n = (x + 1) % seg;
                    float t0 = (float)y / rings, t1 = (y + 1f) / rings;
                    var o = (ring[y, x] + ring[y, n]) * 0.5f - p; o.y = w * 0.3f;
                    k.Quad(ring[y, x], ring[y, n], ring[y + 1, n], ring[y + 1, x], o, c, t0, t1);
                }
        }

        /// <summary>Panoramik gökyüzü: u yön, v yükseklik (0.5 ufuk).</summary>
        public static Color SkyColor(float u, float v)
        {
            float t = Mathf.Clamp01((v - 0.5f) * 2f);
            var c = Color.Lerp(C(0xCFEBF7), C(0x4FA9E8), Smooth(0f, 0.3f, t));
            c = Color.Lerp(c, C(0x2474CE), Smooth(0.25f, 0.95f, t));
            if (t <= 0.03f || t > 0.75f) return c;
            float x = u * 24f, y = t * 13f; // u=0 ile u=1 birleşsin diye kenarda harmanla
            float n = Cloud(x, y), seam = Smooth(0.9f, 1f, u);
            if (seam > 0f) n = Mathf.Lerp(n, Cloud(x - 24f, y), seam);
            return Color.Lerp(c, Color.white, Smooth(0.6f, 0.8f, n) * 0.8f * Smooth(0.03f, 0.14f, t) * Smooth(0.75f, 0.4f, t));
        }

        static float Cloud(float x, float y)
        {
            return Noise(x * 0.5f + 60, y * 0.9f) * 0.55f + Noise(x * 1.3f + 60, y * 2.1f + 5) * 0.28f + Noise(x * 3f + 90, y * 4.4f) * 0.17f;
        }
        public static readonly Color FogColor = C(0xB9DDF0);
    }
}
