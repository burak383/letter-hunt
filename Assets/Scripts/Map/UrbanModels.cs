using UnityEngine;

namespace LetterHunt
{
    /// <summary>Terk Edilmiş Şehir ve Eski Fabrika haritalarının modelleri.</summary>
    public static partial class ModelFactory
    {
        static readonly Paint[] Plaster = { G(0x7F93A0, 0xBFD0D6), G(0xA08D78, 0xDCCDB2), G(0x97685A, 0xD29B82), G(0x6F8C86, 0xAECBBF), G(0x8C7C93, 0xC7B6CB) };
        static readonly Paint Concrete = G(0x7C8790, 0xB4BDC2), ConcreteDark = G(0x5B656E, 0x8A959C), WinDark = new Paint(C(0x1F3342), C(0x4F7C94)) { Gloss = true }, Rust = G(0x7A3E22, 0xB8683A),
            Brick = G(0x8A4636, 0xC06F54), BrickDark = G(0x6E372C, 0x96523F), Steel = G(0x4A5568, 0x7C8AA0), Belt = G(0x23262E, 0x343843), Yellow = G(0xE0A21A, 0xFFD24A), Black = Paint.Flat(C(0x23252C)),
            RedPaint = Shiny(0xE2463C), Cardboard = G(0x9A6B3F, 0xD6A66C), CardDark = G(0x7E5430, 0xB07F4C), Tape = G(0xD9C08A, 0xF0DDB0), Tyre = G(0x17181D, 0x2E3038), Acid = Shiny(0x9BE82E);
        static readonly Paint[] CarPaint = { Shiny(0x3E8FC4), Shiny(0xD9573F), Shiny(0xE3B23C), Shiny(0x5FA777), Shiny(0xC9CED3) };
        static readonly Paint[] MachinePaint = { Shiny(0x2C6FD1), Shiny(0xE5533D), Shiny(0x26A879), Shiny(0xF0B429), Shiny(0x8A5CD6), Shiny(0xE98AA8) };

        // ------------------------------------------------------------ ZEMİN
        static float Line(float v, float step, float width)
        {
            float m = Mathf.Abs(v / step - Mathf.Round(v / step)) * step;
            return 1f - Smooth(width * 0.5f, width, m);
        }

        /// <summary>Çimen bitmeyen yerler: 0 yemyeşil, 1 çıplak.</summary>
        static float BareAt(ForestLayout map, Vector2 p)
        {
            if (map.Kind == MapKind.Forest) return PathAt(map, p);
            if (map.Kind == MapKind.Park) return ParkBare(map, p);
            foreach (var r in map.Roofs) if (Mathf.Abs(p.x - r.Pos.x) < r.Half.x && Mathf.Abs(p.y - r.Pos.y) < r.Half.y) return 1f;
            foreach (var g in map.Passages) if ((p - g).magnitude < 1.9f) return 1f;
            float n = Noise(p.x * 0.14f + 5, p.y * 0.14f + 8) * 0.75f + Noise(p.x * 0.6f, p.y * 0.6f) * 0.25f;
            float road = Smooth(4.6f, 3.4f, Mathf.Min(Mathf.Abs(p.x), Mathf.Abs(p.y))), plaza = Smooth(7.5f, 6f, p.magnitude);
            return Mathf.Clamp01(1f - Smooth(0.42f, 0.56f, n) + Mathf.Max(road * 0.93f, plaza));
        }

        static readonly Color Asphalt = C(0x565E69), AsphaltLight = C(0x6D7680), Paving = C(0xA9AFAE), PavingB = C(0x969D9E), FloorA = C(0x545C6B), FloorB = C(0x646D7D), Chalk = C(0xE9E4D4), LineYellow = C(0xF0B92E);

        static Color UrbanGround(ForestLayout map, Vector2 p)
        {
            float n = Noise(p.x * 0.5f, p.y * 0.5f), fine = Noise(p.x * 2.3f, p.y * 2.3f), half = ForestLayout.Half;
            Color c;
            float ax = Mathf.Abs(p.x), ay = Mathf.Abs(p.y);
            if (map.Kind == MapKind.Park) c = ParkGround(map, p, n, fine);
            else if (map.Kind == MapKind.City)
            {
                float d = Mathf.Min(ax, ay);
                bool road = d < 3.6f && p.magnitude > 7f;
                if (road)
                {
                    c = Color.Lerp(Asphalt, AsphaltLight, n * 0.7f + fine * 0.3f);
                    float along = ax < ay ? p.y : p.x;
                    if (d < 0.14f && Mathf.Repeat(along, 3.2f) < 1.7f) c = Color.Lerp(c, Chalk, 0.8f);
                    if (d > 3.2f) c = Color.Lerp(c, Chalk, 0.55f); // kaldırım taşı
                }
                else
                {
                    c = Color.Lerp(PavingB, Paving, Hash(Mathf.FloorToInt(p.x / 1.6f), Mathf.FloorToInt(p.y / 1.6f)) * 0.7f + fine * 0.3f);
                    c = Color.Lerp(c, new Color(0.42f, 0.45f, 0.46f), Mathf.Max(Line(p.x, 1.6f, 0.16f), Line(p.y, 1.6f, 0.16f)) * 0.55f);
                }
                float green = 1f - BareAt(map, p);
                if (ax > half + 0.6f || ay > half + 0.6f) green = 1f;
                c = Color.Lerp(c, Color.Lerp(GrassA, GrassB, n), Smooth(0.05f, 0.5f, green));
            }
            else
            {
                c = Color.Lerp(FloorA, FloorB, Hash(Mathf.FloorToInt(p.x / 4f), Mathf.FloorToInt(p.y / 4f)) * 0.6f + n * 0.4f);
                c = Color.Lerp(c, new Color(0.2f, 0.22f, 0.27f), Mathf.Max(Line(p.x, 4f, 0.22f), Line(p.y, 4f, 0.22f)) * 0.7f);
                c = Color.Lerp(c, new Color(0.24f, 0.2f, 0.18f), Smooth(0.68f, 0.85f, Noise(p.x * 0.28f + 3, p.y * 0.28f + 9)) * 0.55f); // yağ lekeleri
                float r = p.magnitude;
                if (r > 5.6f && r < 6.3f) c = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * 10f, 2f) < 1f ? LineYellow : C(0x2A2C33);
                float d = Mathf.Min(ax, ay);
                if (r > 6.5f && d > 2.5f && d < 2.8f && Mathf.Max(ax, ay) < half - 1f) c = Color.Lerp(c, LineYellow, 0.85f);
                foreach (var h in map.Hazards)
                {
                    float q = (p - h.Pos).magnitude - h.Radius;
                    if (q > 0.15f && q < 0.65f) c = Mathf.Repeat((p.x + p.y) * 1.4f, 2f) < 1f ? LineYellow : C(0x2A2C33);
                }
                if (ax > half + 0.4f || ay > half + 0.4f) c = Color.Lerp(GrassA, GrassB, n);
            }
            float near = 9f;
            foreach (var o in map.Near(p)) near = Mathf.Min(near, o.Distance(p));
            float ao = 1f - 0.36f * (1f - Mathf.Clamp01(near / 1f));
            return new Color(c.r * ao, c.g * ao, c.b * ao, 1f);
        }

        // ------------------------------------------------------------ NESNELER
        /// <summary>Şehir/fabrika görünümü olan nesneyi çizer; ormanla ortaksa false döner.</summary>
        static bool AddUrbanProp(MeshKit k, Vector3 p, Obstacle o, float detail)
        {
            bool city = o.Style == MapKind.City;
            if (o.Style == MapKind.Forest) return false;
            if (o.Style == MapKind.Park) return AddParkProp(k, p, o, detail);
            switch (o.Kind)
            {
                case Prop.Building: AddBuilding(k, p, o.Half, o.Height, o.Variant, detail, true); return true;
                case Prop.Car: AddCar(k, p, o); return true;
                case Prop.Machine: AddMachine(k, p, o); return true;
                case Prop.Tank: AddTank(k, p, o); return true;
                case Prop.Crate: AddCrates(k, p, o); return true;
                case Prop.Wall: AddUrbanWall(k, p, o, city); return true;
                case Prop.Post: if (city) AddLamp(k, p, o.Variant); else AddColumn(k, p, o); return true;
                case Prop.Log: AddBarrier(k, p, o, city); return true;
                case Prop.Rock: AddRubble(k, p, o); return true;
            }
            return false;
        }

        static void Ivy(MeshKit k, Vector3 c, Vector3 r, int seed, float detail)
        {
            var rng = new System.Random(seed);
            k.Foliage(c, r, Canopy[seed % Canopy.Length], (int)(46 * detail * Mathf.Max(1f, Mathf.Max(r.x, r.z))), 0.17f, rng);
        }

        static void AddBuilding(MeshKit k, Vector3 p, Vector2 half, float height, int v, float detail, bool ivy)
        {
            var wall = Plaster[v % Plaster.Length];
            float hx = half.x, hz = half.y;
            k.Box(p + Vector3.up * height * 0.5f, new Vector3(hx, height * 0.5f, hz), wall);
            k.Box(p + Vector3.up * 0.3f, new Vector3(hx + 0.08f, 0.3f, hz + 0.08f), ConcreteDark);
            k.Box(p + Vector3.up * (height + 0.05f), new Vector3(hx + 0.18f, 0.16f, hz + 0.18f), Concrete);
            k.Box(p + Vector3.up * 3.05f, new Vector3(hx + 0.12f, 0.1f, hz + 0.12f), Concrete);
            int floors = Mathf.Max(1, (int)((height - 3.3f) / 1.9f));
            for (int side = 0; side < 4; side++)
            {
                bool alongX = side < 2;
                float sgn = side % 2 == 0 ? 1f : -1f, len = alongX ? hx : hz, dep = alongX ? hz : hx;
                System.Func<float, float, float, Vector3> at = (a, y, d) => p + (alongX ? new Vector3(a, y, sgn * (dep + d)) : new Vector3(sgn * (dep + d), y, a));
                System.Func<float, float, float, Vector3> dim = (a, y, d) => alongX ? new Vector3(a, y, d) : new Vector3(d, y, a);
                int cols = Mathf.Max(2, Mathf.RoundToInt(len * 2f / 1.75f));
                for (int f = 0; f < floors; f++)
                    for (int i = 0; i < cols; i++)
                    {
                        float a = -len + (i + 0.5f) * 2f * len / cols, y = 4.15f + f * 1.9f, h = Hash(v + i * 7 + f * 13, side * 5 + 3);
                        k.Box(at(a, y, 0f), dim(0.5f, 0.64f, 0.06f), Concrete);
                        k.Box(at(a, y, 0.03f), dim(0.4f, 0.54f, 0.06f), h > 0.86f ? Glow : WinDark);
                        k.Box(at(a, y, 0.06f), dim(0.4f, 0.03f, 0.05f), Concrete);
                        if (h < 0.16f) k.Box(at(a, y - 0.05f, 0.08f), dim(0.46f, 0.09f, 0.04f), Plank).Box(at(a + 0.04f, y + 0.25f, 0.08f), dim(0.46f, 0.08f, 0.04f), Plank); // tahtayla kapatılmış
                    }
                // Zemin kat: kepenk ya da vitrin, üstünde çizgili tente
                float w = len * 0.62f;
                if ((v + side) % 2 == 0)
                {
                    var shutter = side < 2 ? Shiny(0x3C86C8) : Shiny(0xC95B45);
                    k.Box(at(0, 1.35f, 0.02f), dim(w, 1.05f, 0.05f), shutter);
                    for (int i = 0; i < 6; i++) k.Box(at(0, 0.45f + i * 0.34f, 0.07f), dim(w, 0.04f, 0.03f), ConcreteDark);
                }
                else
                {
                    k.Box(at(0, 1.35f, 0.02f), dim(w, 1.0f, 0.05f), WinDark);
                    for (int i = 0; i < 6; i++)
                    {
                        float a = -w + (i + 0.5f) * w / 3f;
                        k.Quad(at(a - w / 6f, 2.4f, 0.75f), at(a + w / 6f, 2.4f, 0.75f), at(a + w / 6f, 2.85f, 0.05f), at(a - w / 6f, 2.85f, 0.05f), Vector3.up, i % 2 == 0 ? CanvasRed : Tooth, 0f, 1f);
                    }
                }
                if (!ivy) continue;
                for (int i = 0; i < 3; i++) // duvardan sarkan sarmaşık
                {
                    float h = Hash(v * 3 + i, side * 11);
                    if (h < 0.35f) continue;
                    float a = (h * 2f - 1.2f) * len * 0.8f, y = height - 0.6f - i * 1.1f;
                    Ivy(k, at(a, y, 0.02f), dim(0.75f + h * 0.5f, 0.85f, 0.2f), v + i * 7 + side, detail);
                }
            }
            if (ivy)
            {
                Ivy(k, p + new Vector3(hx * 0.4f, height + 0.25f, -hz * 0.3f), new Vector3(hx * 0.55f, 0.4f, hz * 0.5f), v, detail);
                // Çatıdaki su deposu
                var t = p + new Vector3(-hx * 0.4f, height + 0.15f, hz * 0.35f);
                for (int i = 0; i < 4; i++) k.Tube(t + new Vector3((i & 1) * 1f - 0.5f, 0, (i >> 1) * 1f - 0.5f), t + new Vector3((i & 1) * 0.9f - 0.45f, 0.8f, (i >> 1) * 0.9f - 0.45f), 0.06f, 0.06f, Steel, 5, false);
                k.Tube(t + Vector3.up * 0.8f, t + Vector3.up * 1.9f, 0.72f, 0.72f, Rust, 12).Tube(t + Vector3.up * 1.9f, t + Vector3.up * 2.35f, 0.8f, 0f, ConcreteDark, 12);
            }
        }

        static void AddCar(MeshKit k, Vector3 p, Obstacle o)
        {
            bool h = o.Half.x > o.Half.y;
            System.Func<float, float, float, Vector3> at = (a, y, b) => p + (h ? new Vector3(a, y, b) : new Vector3(b, y, a));
            System.Func<float, float, float, Vector3> dim = (a, y, b) => h ? new Vector3(a, y, b) : new Vector3(b, y, a);
            var c = CarPaint[o.Variant % CarPaint.Length];
            k.Box(at(0, 0.5f, 0), dim(1.9f, 0.2f, 0.86f), c);
            k.Ball(at(1.45f, 0.58f, 0), dim(0.5f, 0.2f, 0.84f), c, 12).Ball(at(-1.45f, 0.58f, 0), dim(0.5f, 0.2f, 0.84f), c, 12);
            k.Box(at(-0.15f, 0.86f, 0), dim(0.95f, 0.2f, 0.74f), WinDark);
            k.Box(at(-0.15f, 1.07f, 0), dim(0.88f, 0.045f, 0.72f), c);
            for (int i = -1; i <= 1; i++) k.Box(at(-0.15f + i * 0.92f, 0.86f, 0), dim(0.05f, 0.22f, 0.76f), c);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int e = -1; e <= 1; e += 2)
                {
                    var w = at(e * 1.15f, 0.31f, s * 0.78f);
                    k.Tube(w - dim(0, 0, 0.13f), w + dim(0, 0, 0.13f), 0.31f, 0.31f, Tyre, 14).Tube(w - dim(0, 0, 0.145f), w + dim(0, 0, 0.145f), 0.16f, 0.16f, Metal, 10);
                }
                k.Ball(at(1.9f, 0.52f, s * 0.55f), Vector3.one * 0.11f, Glow, 8).Ball(at(-1.9f, 0.52f, s * 0.55f), Vector3.one * 0.09f, RedPaint, 8);
                k.Box(at(s * 1.95f, 0.36f, 0), dim(0.07f, 0.07f, 0.84f), Metal);
            }
            k.Ball(at(0.9f, 0.72f, 0.2f), dim(0.5f, 0.1f, 0.42f), Rust, 10);
            if (o.Variant % 2 == 0) k.Ball(at(-0.4f, 1.1f, -0.1f), dim(0.5f, 0.08f, 0.45f), MossP, 10);
        }

        static void AddLamp(MeshKit k, Vector3 p, int v)
        {
            float a = v * 1.57f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            k.Tube(p, p + Vector3.up * 0.5f, 0.2f, 0.13f, Steel, 10).Tube(p + Vector3.up * 0.5f, p + Vector3.up * 4.6f, 0.085f, 0.065f, Steel, 8, false);
            var top = p + Vector3.up * 4.6f;
            k.Capsule(top, top + d * 0.6f + Vector3.up * 0.35f, 0.06f, Steel, 8).Capsule(top + d * 0.6f + Vector3.up * 0.35f, top + d * 1.3f + Vector3.up * 0.3f, 0.055f, Steel, 8);
            k.Ball(top + d * 1.35f + Vector3.up * 0.28f, new Vector3(0.3f, 0.13f, 0.3f), Steel, 12).Ball(top + d * 1.35f + Vector3.up * 0.2f, new Vector3(0.22f, 0.12f, 0.22f), Glow, 12);
        }

        static void AddColumn(MeshKit k, Vector3 p, Obstacle o)
        {
            k.Box(p + Vector3.up * 0.15f, new Vector3(0.42f, 0.15f, 0.42f), ConcreteDark);
            k.Tube(p, p + Vector3.up * 7f, 0.24f, 0.24f, Steel, 10, false);
            for (int i = 0; i < 4; i++) k.Tube(p + Vector3.up * (0.35f + i * 0.3f), p + Vector3.up * (0.65f + i * 0.3f), 0.26f, 0.26f, i % 2 == 0 ? Yellow : Black, 12, false);
            // Sarkan sanayi lambası
            float a = o.Variant;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var j = p + Vector3.up * 6.2f;
            k.Capsule(j, j + d * 1.5f, 0.07f, Steel, 8).Tube(j + d * 1.5f, j + d * 1.5f + Vector3.down * 0.9f, 0.025f, 0.025f, Black, 6, false);
            var l = j + d * 1.5f + Vector3.down * 0.9f;
            k.Tube(l + Vector3.down * 0.35f, l, 0.5f, 0.12f, RedPaint, 14, false).Ball(l + Vector3.down * 0.35f, new Vector3(0.26f, 0.22f, 0.26f), Glow, 12);
        }

        static void AddBarrier(MeshKit k, Vector3 p, Obstacle o, bool city)
        {
            bool h = o.Half.x > o.Half.y;
            float len = h ? o.Half.x : o.Half.y;
            var ax = h ? Vector3.right : Vector3.forward;
            if (!city) // yatık borular
            {
                for (int i = -1; i <= 1; i += 2)
                {
                    var c = p + Vector3.up * 0.2f + (h ? Vector3.forward : Vector3.right) * i * 0.2f;
                    k.Tube(c - ax * len, c + ax * len, 0.2f, 0.2f, i < 0 ? Rust : Steel, 12).Tube(c - ax * (len + 0.01f), c + ax * (len + 0.01f), 0.14f, 0.14f, Black, 12);
                }
                var t = p + Vector3.up * 0.56f;
                k.Tube(t - ax * len * 0.95f, t + ax * len * 0.95f, 0.22f, 0.22f, Yellow, 12).Tube(t - ax * (len * 0.95f + 0.01f), t + ax * (len * 0.95f + 0.01f), 0.15f, 0.15f, Black, 12);
                return;
            }
            Vector3 D(float a, float y, float b) { return h ? new Vector3(a, y, b) : new Vector3(b, y, a); }
            k.Box(p + Vector3.up * 0.14f, D(len, 0.14f, 0.32f), ConcreteDark).Box(p + Vector3.up * 0.53f, D(len, 0.27f, 0.17f), Concrete);
            for (int i = 0; i < 6; i++) k.Box(p + ax * (-len + (i + 0.5f) * len / 3f) + Vector3.up * 0.6f, D(len / 6f, 0.11f, 0.18f), i % 2 == 0 ? RedPaint : Tooth);
        }

        static void AddRubble(MeshKit k, Vector3 p, Obstacle o)
        {
            var rng = new System.Random(o.Variant);
            k.Ball(p + Vector3.up * o.Height * 0.2f, new Vector3(o.Radius, o.Height * 0.55f, o.Radius), ConcreteDark, 9, true, 0.12f, o.Variant);
            for (int i = 0; i < 9; i++)
            {
                float a = F(rng, 0, 6.28f), r = o.Radius * F(rng, 0.2f, 0.85f), y = o.Height * (0.85f - r / o.Radius * 0.65f), s = F(rng, 0.2f, 0.42f);
                k.Box(p + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r), new Vector3(s, s * 0.6f, s * 0.8f), i % 3 == 0 ? Brick : i % 3 == 1 ? Concrete : Plaster[i % 5]);
            }
            for (int i = 0; i < 3; i++)
            {
                float a = F(rng, 0, 6.28f);
                k.Capsule(p + new Vector3(Mathf.Cos(a), 0.6f, Mathf.Sin(a)) * o.Radius * 0.5f, p + new Vector3(Mathf.Cos(a) * o.Radius * 0.8f, o.Height * 1.1f, Mathf.Sin(a) * o.Radius * 0.8f), 0.025f, Rust, 5);
            }
        }

        static void AddUrbanWall(MeshKit k, Vector3 p, Obstacle o, bool city)
        {
            bool h = o.Half.x > o.Half.y;
            float len = h ? o.Half.x : o.Half.y, th = h ? o.Half.y : o.Half.x;
            Vector3 D(float a, float y, float b) { return h ? new Vector3(a, y, b) : new Vector3(b, y, a); }
            k.Box(p + Vector3.up * 0.18f, D(len + 0.05f, 0.18f, th + 0.07f), ConcreteDark);
            if (city)
            {
                k.Box(p + Vector3.up * o.Height * 0.5f, D(len, o.Height * 0.5f, th), Brick);
                for (int r = 0; r < 7; r++) // tuğla sıraları
                    for (int i = 0; i < Mathf.CeilToInt(len * 1.4f); i++)
                    {
                        float a = -len + 0.45f + i * 0.95f + (r % 2) * 0.4f;
                        if (a > len - 0.3f || Hash(i * 3 + (int)(p.x * 5), r * 7 + (int)(p.z * 3)) < 0.45f) continue;
                        k.Box(p + D(a, 0.62f + r * 0.35f, 0), D(0.26f, 0.11f, th + 0.025f), BrickDark);
                    }
                k.Box(p + Vector3.up * (o.Height - 0.08f), D(len + 0.05f, 0.09f, th + 0.06f), Concrete);
                return;
            }
            k.Box(p + Vector3.up * o.Height * 0.5f, D(len, o.Height * 0.5f, th * 0.7f), Steel);
            for (float a = -len + 0.15f; a < len; a += 0.3f) k.Box(p + D(a, o.Height * 0.5f, 0), D(0.07f, o.Height * 0.48f, th), G(0x5B7FA0, 0x92B6CF)); // oluklu sac
            k.Box(p + Vector3.up * (o.Height - 0.1f), D(len + 0.04f, 0.1f, th + 0.05f), Yellow);
        }

        static void AddUrbanRoof(MeshKit k, Vector3 p, Roofed r)
        {
            float hx = r.Half.x + 0.3f, hz = r.Half.y + 0.3f;
            bool city = r.Style == MapKind.City;
            if (r.Style == MapKind.Park) { AddParkRoof(k, p, r); return; }
            if (r.Cave)
            {
                k.Box(p + Vector3.up * 3.15f, new Vector3(hx, 0.17f, hz), city ? Concrete : Steel);
                for (int i = 0; i <= 6; i++) k.Box(p + new Vector3(-hx + 0.2f + i * (hx - 0.2f) / 3f, 3.2f, 0), new Vector3(0.14f, 0.24f, hz + 0.08f), city ? ConcreteDark : Yellow);
                if (city) for (int i = 0; i < 4; i++) Ivy(k, p + new Vector3(-hx * 0.7f + i * hx * 0.47f, 3.45f, (i % 2 - 0.5f) * 1.6f), new Vector3(1.3f, 0.3f, 1.1f), i + 3, 1f);
                else for (int i = -1; i <= 1; i++) k.Tube(p + new Vector3(-hx, 3.75f, i * 0.95f), p + new Vector3(hx, 3.75f, i * 0.95f), 0.36f, 0.36f, MachinePaint[i + 1], 14);
                return;
            }
            if (city)
            {
                k.Box(p + Vector3.up * 3.1f, new Vector3(hx, 0.14f, hz), Concrete);
                for (int s = -1; s <= 1; s += 2) k.Box(p + new Vector3(0, 3.45f, s * hz), new Vector3(hx, 0.3f, 0.1f), Brick).Box(p + new Vector3(s * hx, 3.45f, 0), new Vector3(0.1f, 0.3f, hz), Brick);
                Ivy(k, p + new Vector3(-hx * 0.4f, 3.45f, hz * 0.2f), new Vector3(1.7f, 0.42f, 1.4f), 11, 1f);
                Ivy(k, p + new Vector3(hx * 0.8f, 3.3f, -hz), new Vector3(0.9f, 0.7f, 0.3f), 14, 1f);
                k.Box(p + new Vector3(hx * 0.4f, 3.7f, hz * 0.3f), new Vector3(0.55f, 0.45f, 0.55f), Steel).Tube(p + new Vector3(hx * 0.4f, 4.15f, hz * 0.3f), p + new Vector3(hx * 0.4f, 4.25f, hz * 0.3f), 0.4f, 0.4f, Black, 14);
                return;
            }
            // Fabrikada testere dişi çatı
            const int n = 3;
            for (int i = 0; i < n; i++)
            {
                float x0 = -hx + i * 2f * hx / n, x1 = x0 + 2f * hx / n;
                Vector3 a = p + new Vector3(x0, 3f, 0), b = p + new Vector3(x1, 3f, 0), t = p + new Vector3(x0 + 0.05f, 4.5f, 0), z = new Vector3(0, 0, hz);
                k.Quad(b - z, b + z, t + z, t - z, new Vector3(1, 1.5f, 0), G(0x3E7F8F, 0x66B7C4), 0f, 1f).Quad(b - z, b + z, t + z, t - z, new Vector3(-1, -1.5f, 0), Steel, 0f, 1f);
                k.Quad(a - z, a + z, t + z, t - z, Vector3.left, WinDark, 0f, 1f).Quad(a - z, a + z, t + z, t - z, Vector3.right, WinDark, 0f, 1f);
                for (int s = -1; s <= 1; s += 2) k.Quad(a + z * s, b + z * s, t + z * s, t + z * s, new Vector3(0, 0, s), Steel, 0f, 1f);
                k.Tube(t - z, t + z, 0.08f, 0.08f, Yellow, 7);
            }
        }

        // ------------------------------------------------------------ FABRİKA
        static void AddMachine(MeshKit k, Vector3 p, Obstacle o)
        {
            bool wide = o.Half.x > o.Half.y;
            float a = wide ? o.Half.x : o.Half.y, b = wide ? o.Half.y : o.Half.x, h = o.Height;
            System.Func<float, float, float, Vector3> at = (x, y, z) => p + (wide ? new Vector3(x, y, z) : new Vector3(z, y, x));
            System.Func<float, float, float, Vector3> dim = (x, y, z) => wide ? new Vector3(x, y, z) : new Vector3(z, y, x);
            var c = MachinePaint[o.Variant % MachinePaint.Length]; var c2 = MachinePaint[(o.Variant + 3) % MachinePaint.Length];
            k.Box(at(0, 0.14f, 0), dim(a, 0.14f, b), ConcreteDark);
            k.Box(at(0, h * 0.36f, 0), dim(a * 0.94f, h * 0.28f, b * 0.92f), c);
            k.Box(at(0, h * 0.66f, 0), dim(a * 0.97f, 0.06f, b * 0.96f), Yellow);
            k.Capsule(at(-a * 0.55f, h * 0.78f, 0), at(a * 0.2f, h * 0.78f, 0), h * 0.17f, c, 16);
            k.Tube(at(a * 0.62f, h * 0.66f, 0), at(a * 0.62f, h * 1.0f, 0), 0.34f, 0.5f, c2, 14, true); // huni
            k.Tube(at(-a * 0.7f, h * 0.8f, 0), at(-a * 0.7f, h * 1.25f, 0), 0.12f, 0.12f, Metal, 10).Ball(at(-a * 0.7f, h * 1.27f, 0), Vector3.one * 0.17f, RedPaint, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                var g = at(-a * 0.45f, h * 0.42f, s * b * 0.93f);
                k.Box(g, dim(a * 0.36f, h * 0.15f, 0.05f), Steel);
                for (int i = 0; i < 3; i++) k.Ball(at(-a * 0.45f + (i - 1) * a * 0.2f, h * 0.46f, s * b * 0.97f), Vector3.one * 0.075f, i == 0 ? RedPaint : i == 1 ? Yellow : Acid, 8);
                k.Box(at(-a * 0.45f, h * 0.35f, s * b * 0.965f), dim(a * 0.26f, 0.05f, 0.03f), Glow);
            }
        }

        public static MeshKit GearModel(int v)
        {
            var k = new MeshKit();
            var c = v % 2 == 0 ? Metal : Buckle;
            const float r = 0.42f;
            k.Tube(new Vector3(0, 0, -0.07f), new Vector3(0, 0, 0.07f), r, r, c, 20).Tube(new Vector3(0, 0, -0.1f), new Vector3(0, 0, 0.1f), 0.15f, 0.15f, RedPaint, 12);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 0.62832f;
                var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                k.Tube(d * r * 0.95f, d * (r + 0.13f), 0.085f, 0.06f, c, 6);
                if (i % 2 == 0) k.Ball(d * r * 0.62f - new Vector3(0, 0, 0.06f), new Vector3(0.07f, 0.07f, 0.03f), Black, 8);
            }
            return k;
        }

        static void AddTank(MeshKit k, Vector3 p, Obstacle o)
        {
            float r = o.Radius, h = o.Height;
            var c = MachinePaint[(o.Variant + 1) % MachinePaint.Length];
            k.Tube(p, p + Vector3.up * 0.25f, r * 1.02f, r * 1.02f, ConcreteDark, 18);
            k.Tube(p + Vector3.up * 0.2f, p + Vector3.up * (h - r * 0.4f), r * 0.95f, r * 0.95f, c, 20, false).Ball(p + Vector3.up * (h - r * 0.4f), new Vector3(r * 0.95f, r * 0.5f, r * 0.95f), c, 20);
            for (int i = 1; i <= 3; i++) k.Tube(p + Vector3.up * (h * i * 0.24f - 0.05f), p + Vector3.up * (h * i * 0.24f + 0.05f), r * 0.99f, r * 0.99f, i == 2 ? Yellow : Metal, 20, false);
            float a = o.Variant * 0.7f;
            var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            var pipe = p + d * r * 1.0f;
            k.Capsule(pipe + Vector3.up * 0.3f, pipe + Vector3.up * (h * 0.8f), 0.11f, Metal, 10).Capsule(pipe + Vector3.up * (h * 0.8f), p + Vector3.up * (h + 0.05f), 0.11f, Metal, 10);
            var va = pipe + Vector3.up * 1.2f + d * 0.16f;
            for (int i = 0; i < 10; i++) // vana
            {
                float t = i * 0.62832f, q = t + 0.62832f;
                var u = Vector3.Cross(Vector3.up, d);
                k.Capsule(va + (u * Mathf.Cos(t) + Vector3.up * Mathf.Sin(t)) * 0.22f, va + (u * Mathf.Cos(q) + Vector3.up * Mathf.Sin(q)) * 0.22f, 0.035f, RedPaint, 6);
            }
        }

        static void AddCrates(MeshKit k, Vector3 p, Obstacle o)
        {
            int levels = o.Height > 1.2f ? 2 : 1;
            for (int l = 0; l < levels; l++)
            {
                float s = l == 0 ? 0.82f : 0.68f, y = l == 0 ? 0.475f : 0.95f + 0.45f, hh = l == 0 ? 0.475f : 0.45f;
                var c = p + new Vector3(l * 0.08f, y, -l * 0.06f);
                k.Box(c, new Vector3(s, hh, s) * 0.95f, LogEnd);
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? -1 : 1, z = (i & 2) == 0 ? -1 : 1;
                    k.Box(c + new Vector3(x * s * 0.92f, 0, z * s * 0.92f), new Vector3(0.09f, hh, 0.09f), Plank);
                }
                for (int t = -1; t <= 1; t += 2)
                {
                    k.Box(c + new Vector3(0, t * hh * 0.84f, 0), new Vector3(s, 0.075f, s), Plank);
                    k.Capsule(c + new Vector3(-s * 0.8f, -hh * 0.7f, t * s * 0.96f), c + new Vector3(s * 0.8f, hh * 0.7f, t * s * 0.96f), 0.05f, Plank, 6);
                    k.Capsule(c + new Vector3(t * s * 0.96f, -hh * 0.7f, -s * 0.8f), c + new Vector3(t * s * 0.96f, hh * 0.7f, s * 0.8f), 0.05f, Plank, 6);
                }
            }
        }

        /// <summary>Fabrikanın saklanma yeri: ortası boş koli ve varil halkası.</summary>
        static void AddJunkPile(MeshKit k, Bush b, int i)
        {
            var rng = new System.Random(i * 23 + 1);
            var p = new Vector3(b.Pos.x, 0, b.Pos.y);
            for (int j = 0; j < 8; j++)
            {
                float a = j * 0.7854f + i, r = b.Radius * 0.92f;
                var c = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if ((j + i) % 4 == 0)
                {
                    var paint = MachinePaint[(i + j) % MachinePaint.Length];
                    k.Tube(c, c + Vector3.up * 1.25f, 0.4f, 0.4f, paint, 14);
                    for (int t = 0; t < 3; t++) k.Tube(c + Vector3.up * (0.1f + t * 0.5f), c + Vector3.up * (0.17f + t * 0.5f), 0.43f, 0.43f, Metal, 14, false);
                    continue;
                }
                float y = 0f;
                for (int t = 0; t < 3 && y < 1.35f; t++)
                {
                    float w = F(rng, 0.36f, 0.5f) * (1f - t * 0.06f), hh = F(rng, 0.24f, 0.38f);
                    var q = c + new Vector3(F(rng, -0.08f, 0.08f), y + hh, F(rng, -0.08f, 0.08f));
                    k.Box(q, new Vector3(w, hh, w * F(rng, 0.8f, 1f)), t % 2 == 0 ? Cardboard : CardDark);
                    k.Box(q, new Vector3(0.06f, hh + 0.008f, w + 0.01f), Tape);
                    y += hh * 2f;
                }
            }
        }

        public const float BeltStep = 1.5f;

        public static MeshKit ConveyorModel(Conveyor c)
        {
            var k = new MeshKit();
            bool h = c.Half.x > c.Half.y;
            float len = h ? c.Half.x : c.Half.y, w = h ? c.Half.y : c.Half.x;
            Vector3 D(float a, float y, float b) { return h ? new Vector3(a, y, b) : new Vector3(b, y, a); }
            k.Box(D(0, 0.03f, 0), D(len, 0.03f, w), Belt);
            for (int s = -1; s <= 1; s += 2)
            {
                k.Box(D(0, 0.08f, s * w), D(len, 0.09f, 0.08f), Yellow);
                for (float a = -len + 0.4f; a < len; a += 1.2f) k.Box(D(a, 0.085f, s * w), D(0.24f, 0.092f, 0.085f), Black);
                k.Tube(D(s * len, 0.1f, -w), D(s * len, 0.1f, w), 0.12f, 0.12f, Metal, 10);
            }
            return k;
        }

        /// <summary>Bandın üstünde kayan ok işaretleri.</summary>
        public static MeshKit BeltArrows(Conveyor c)
        {
            var k = new MeshKit();
            bool h = c.Half.x > c.Half.y;
            float len = h ? c.Half.x : c.Half.y;
            var d = new Vector3(c.Push.x, 0, c.Push.y).normalized;
            var s = new Vector3(-d.z, 0, d.x);
            for (float a = -len + 0.3f; a < len - BeltStep; a += BeltStep)
                for (int e = -1; e <= 1; e += 2)
                {
                    var tip = d * (a + 0.45f) + Vector3.up * 0.066f; var end = d * a + s * e * 0.6f + Vector3.up * 0.066f;
                    k.Quad(end, tip, tip - d * 0.22f, end - d * 0.22f, Vector3.up, Paint.Flat(C(0x8D97A8)), 0f, 1f);
                }
            return k;
        }

        public static MeshKit HazardModel(Hazard h, int i)
        {
            var k = new MeshKit();
            k.Ball(Vector3.up * 0.015f, new Vector3(h.Radius * 0.97f, 0.05f, h.Radius * 0.97f), Acid, 22);
            for (int j = 0; j < 9; j++)
            {
                float a = j * 2.4f + i, r = h.Radius * (0.25f + 0.07f * j);
                k.Ball(new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r), Vector3.one * (0.07f + 0.035f * (j % 4)), j % 3 == 0 ? Shiny(0xD6FF7A) : Acid, 10);
            }
            // Uyarı levhası
            var p = new Vector3(h.Radius + 0.35f, 0, 0);
            k.Tube(p, p + Vector3.up * 0.95f, 0.035f, 0.035f, Steel, 6, false);
            k.Tube(p + new Vector3(0, 1.1f, -0.03f), p + new Vector3(0, 1.1f, 0.03f), 0.34f, 0.34f, Yellow, 3).Box(p + new Vector3(0, 1.14f, 0), new Vector3(0.025f, 0.09f, 0.045f), Black).Box(p + new Vector3(0, 0.99f, 0), new Vector3(0.025f, 0.025f, 0.045f), Black);
            return k;
        }

        // ------------------------------------------------------------ HARİTA KENARI
        static void AddUrbanEdge(MeshKit k, float detail, MapKind kind)
        {
            float h = ForestLayout.Half;
            if (kind == MapKind.Park) { AddParkEdge(k, detail); return; }
            var rng = new System.Random(kind == MapKind.City ? 31 : 37);
            for (int side = 0; side < 4; side++)
            {
                bool x = side < 2;
                float s = side % 2 == 0 ? 1f : -1f;
                System.Func<float, float, float, Vector3> at = (a, y, d) => x ? new Vector3(a, y, s * (h + d)) : new Vector3(s * (h + d), y, a);
                System.Func<float, float, float, Vector3> dim = (a, y, d) => x ? new Vector3(a, y, d) : new Vector3(d, y, a);
                if (kind == MapKind.City)
                {
                    k.Box(at(0, 0.7f, 0.25f), dim(h + 0.4f, 0.7f, 0.2f), Concrete).Box(at(0, 1.45f, 0.25f), dim(h + 0.5f, 0.08f, 0.28f), ConcreteDark);
                    for (int i = 0; i < 9; i++)
                    {
                        if (i % 2 == 0) Ivy(k, at(-h + i * h / 4f, 1.25f, 0.1f), dim(1.5f, 0.6f, 0.35f), i + side * 9, detail);
                        float w = F(rng, 3.4f, 4.6f);
                        var c = at(-h - 3f + i * (2f * h + 6f) / 8f, 0, F(rng, 10.5f, 13f));
                        AddBuilding(k, c, new Vector2(w, w), F(rng, 8f, 21f), rng.Next(1000), detail * 0.5f, true);
                    }
                    for (int i = 0; i < 7; i++) AddTree(k, at(-h + i * h / 3f + F(rng, -2f, 2f), 0, F(rng, 3.5f, 5f)), 0.4f, rng.Next(1000), detail * 0.55f);
                    continue;
                }
                // Fabrika: tuğla dış duvar, kemerli pencereler ve borular
                k.Box(at(0, 4f, 0.5f), dim(h + 1f, 4f, 0.4f), Brick).Box(at(0, 0.5f, 0.45f), dim(h + 1f, 0.5f, 0.45f), ConcreteDark).Box(at(0, 8.1f, 0.5f), dim(h + 1f, 0.2f, 0.55f), Concrete);
                for (int i = 0; i < 10; i++)
                {
                    float a = -h + (i + 0.5f) * h / 5f;
                    k.Box(at(a, 4.6f, 0.12f), dim(1.55f, 1.7f, 0.06f), Concrete).Box(at(a, 4.6f, 0.08f), dim(1.38f, 1.55f, 0.06f), i % 3 == 0 ? Glow : G(0x6FB6CF, 0xC5EBF2));
                    for (int j = -1; j <= 1; j++) k.Box(at(a + j * 0.69f, 4.6f, 0.03f), dim(0.05f, 1.55f, 0.05f), Steel).Box(at(a, 4.6f + j * 0.78f, 0.03f), dim(1.38f, 0.05f, 0.05f), Steel);
                    k.Box(at(-h + i * h / 5f, 4f, 0.1f), dim(0.3f, 4f, 0.16f), BrickDark);
                }
                for (int i = 0; i < 2; i++)
                {
                    var c = MachinePaint[(side + i * 2) % MachinePaint.Length];
                    k.Tube(at(-h, 1.55f + i * 0.42f, -0.02f), at(h, 1.55f + i * 0.42f, -0.02f), 0.16f, 0.16f, c, 10, false);
                    for (float a = -h + 3f; a < h; a += 6f) k.Tube(at(a - 0.1f, 1.55f + i * 0.42f, -0.02f), at(a + 0.1f, 1.55f + i * 0.42f, -0.02f), 0.21f, 0.21f, Metal, 10);
                }
                var ch = at(F(rng, -20f, 20f), 0, 9f); // bacalar
                for (int i = 0; i < 6; i++) k.Tube(ch + Vector3.up * i * 3.5f, ch + Vector3.up * (i + 1) * 3.5f, 1.9f - i * 0.12f, 1.78f - i * 0.12f, i % 2 == 1 ? Tooth : CanvasRed, 16, i == 5);
            }
        }
    }
}
