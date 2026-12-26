using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    public enum Prop { Tree, Rock, Log, Wall, Cage, Station, Building, Car, Post, Machine, Tank, Crate, Tent, Booth, Pillar, Hedge }
    public enum MapKind { Forest, City, Factory, Park }

    public static class MapNames
    {
        public static readonly string[] All = { "Gizemli Orman", "Terk Edilmiş Şehir", "Eski Fabrika", "Eğlence Parkı" };
    }

    /// <summary>Üstündekini taşıyan yürüyen bant.</summary>
    public struct Conveyor { public Vector2 Pos, Half, Push; }
    /// <summary>Dönen platform (atlıkarınca). Omega: radyan / saniye.</summary>
    public struct Spinner { public Vector2 Pos; public float Radius, Omega; }
    /// <summary>Basanı yavaşlatan tehlikeli bölge.</summary>
    public struct Hazard { public Vector2 Pos; public float Radius; }


    /// <summary>Çarpışan nesne: daire (Radius > 0) ya da eksenlere paralel kutu.</summary>
    public class Obstacle
    {
        public Prop Kind;
        public Vector2 Pos, Half;
        public float Radius, Height;
        public int Variant;
        public MapKind Style;

        /// <summary>Noktanın yüzeye uzaklığı; içerideyse negatif.</summary>
        public float Distance(Vector2 p)
        {
            if (Radius > 0f) return (p - Pos).magnitude - Radius;
            float dx = Mathf.Abs(p.x - Pos.x) - Half.x, dy = Mathf.Abs(p.y - Pos.y) - Half.y;
            if (dx < 0f && dy < 0f) return Mathf.Max(dx, dy);
            dx = Mathf.Max(dx, 0f); dy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }
    }

    public struct Bush { public Vector2 Pos; public float Radius; }
    public struct Roofed { public Vector2 Pos, Half; public bool Cave; public MapKind Style; }

    /// <summary>Bir haritanın bütün yerleşimi (orman, şehir ya da fabrika). Aynı seed her zaman aynı haritayı üretir (online'da sadece seed gönderilir).</summary>
    public class ForestLayout
    {
        public const float Half = 36f;
        public readonly List<Obstacle> Obstacles = new List<Obstacle>();
        public readonly List<Bush> Bushes = new List<Bush>();
        public readonly List<Roofed> Roofs = new List<Roofed>();
        public readonly List<Vector2> Stations = new List<Vector2>();
        public readonly List<Vector2> LetterSpawns = new List<Vector2>();
        public readonly List<Vector2> ItemSpots = new List<Vector2>();   // güçlendirme kutuları
        public readonly List<Vector2> Passages = new List<Vector2>();    // 0-1 ve 2-3 birbirine bağlı
        public readonly List<Conveyor> Conveyors = new List<Conveyor>();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        public readonly List<Spinner> Spinners = new List<Spinner>();
        public readonly Vector2[] Gates = { new Vector2(-13f, 33.6f), new Vector2(33.6f, 13f), new Vector2(13f, -33.6f), new Vector2(-33.6f, 7f) }; // son dakika kapıları
        public readonly MapKind Kind;
        public readonly Vector2 Jail = Vector2.zero;
        public const float JailRadius = 2.8f;

        // Hızlı arama için nesneleri 4 metrelik kovalara ayırıyoruz
        const float Bucket = 4f;
        const int BN = 20;
        readonly List<Obstacle>[] buckets = new List<Obstacle>[BN * BN];
        static readonly List<Obstacle> Empty = new List<Obstacle>();
        readonly System.Random rng;

        public ForestLayout(int seed, MapKind kind = MapKind.Forest)
        {
            Kind = kind;
            rng = new System.Random(seed);
            Add(new Obstacle { Kind = Prop.Cage, Pos = Jail, Radius = JailRadius, Height = 4f });

            Cabin(new Vector2(-21, 17), 4.2f, 3.4f, 0);
            Cabin(new Vector2(22, 19), 3.6f, 4.0f, 1);
            Cabin(new Vector2(19, -20), 4.2f, 3.4f, 2);
            Cave(new Vector2(-20, -18), 6f);

            Station(new Vector2(-21, 17)); Station(new Vector2(28, 3));
            Station(new Vector2(19, -20)); Station(new Vector2(-29, -4));
            Station(new Vector2(1, 28));

            for (int i = 0; i < GameConfig.LetterCount; i++)
            {
                float a = i * Mathf.PI * 2f / GameConfig.LetterCount;
                LetterSpawns.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 6.5f);
            }

            // Geçitlerin iki ucu haritanın karşı köşelerinde olsun
            foreach (var corner in new[] { new Vector2(-30, 28), new Vector2(29, -10), new Vector2(30, 29), new Vector2(-9, -30) })
                Passages.Add(corner + new Vector2(R(-2f, 2f), R(-2f, 2f)));
            Scatter(80, 2.2f, p => { bool far = ItemSpots.Count < 9; foreach (var s in ItemSpots) if ((s - p).magnitude < 13f) far = false; if (far) ItemSpots.Add(p); });

            if (kind == MapKind.Park) { Park(); return; }
            if (kind == MapKind.City) { City(); return; }
            if (kind == MapKind.Factory) { Factory(); return; }
            Scatter(16, 2.6f, p => Add(new Obstacle { Kind = Prop.Rock, Pos = p, Radius = R(1.0f, 1.7f), Height = R(1.7f, 2.6f), Variant = rng.Next(1000) }));
            Scatter(9, 2.2f, p =>
            {
                bool h = rng.Next(2) == 0;
                Add(new Obstacle { Kind = Prop.Log, Pos = p, Half = h ? new Vector2(1.7f, 0.4f) : new Vector2(0.4f, 1.7f), Height = 0.8f });
            });
            Scatter(78, 1.7f, p => Add(new Obstacle { Kind = Prop.Tree, Pos = p, Radius = R(0.32f, 0.5f), Height = 5f, Variant = rng.Next(1000) }));
            Scatter(42, 1.6f, p => Bushes.Add(new Bush { Pos = p, Radius = R(1.2f, 1.6f) }));
        }

        Vector2 Size(float a, float b) { return rng.Next(2) == 0 ? new Vector2(a, b) : new Vector2(b, a); }

        void City()
        {
            // Binalar: ana caddelere (haç biçimli yol) taşmaz, aralarında dar sokaklar kalır
            for (int pass = 0; pass < 2; pass++)
                Scatter(pass == 0 ? 90 : 60, pass == 0 ? 6.4f : 4.9f, p =>
                {
                    float m = pass == 0 ? 3.9f : 2.5f;
                    p = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y));
                    if (Mathf.Abs(p.x) < 4.2f + m || Mathf.Abs(p.y) < 4.2f + m || Mathf.Abs(p.x) > Half - m - 2.2f || Mathf.Abs(p.y) > Half - m - 2.2f) return;
                    foreach (var o in Obstacles) if (o.Distance(p) < m + 2.3f) return;
                    foreach (var s in Stations) if ((s - p).magnitude < m * 1.4f + 2.6f) return;
                    foreach (var s in Passages) if ((s - p).magnitude < m * 1.4f + 2.6f) return;
                    foreach (var s in ItemSpots) if ((s - p).magnitude < m * 1.4f + 1.4f) return;
                    foreach (var s in Gates) if ((s - p).magnitude < m * 1.4f + 2.6f) return;
                    Add(new Obstacle { Kind = Prop.Building, Pos = p, Half = new Vector2(m - R(0f, 0.6f), m - R(0f, 0.6f)), Height = R(6f, 12f), Variant = rng.Next(1000) });
                });
            Scatter(15, 2.7f, p => Add(new Obstacle { Kind = Prop.Car, Pos = p, Half = Size(1.95f, 0.95f), Height = 1.1f, Variant = rng.Next(1000) }));
            Scatter(10, 2.3f, p => Add(new Obstacle { Kind = Prop.Log, Pos = p, Half = Size(1.6f, 0.32f), Height = 0.8f, Variant = rng.Next(1000) }));
            Scatter(9, 2.2f, p => Add(new Obstacle { Kind = Prop.Rock, Pos = p, Radius = R(0.9f, 1.4f), Height = R(1.4f, 2.0f), Variant = rng.Next(1000) }));
            Scatter(14, 1.7f, p => Add(new Obstacle { Kind = Prop.Post, Pos = p, Radius = 0.16f, Height = 5f, Variant = rng.Next(1000) }));
            Scatter(16, 1.8f, p => Add(new Obstacle { Kind = Prop.Tree, Pos = p, Radius = R(0.3f, 0.42f), Height = 5f, Variant = rng.Next(1000) }));
            Scatter(42, 1.6f, p => Bushes.Add(new Bush { Pos = p, Radius = R(1.2f, 1.6f) }));
        }

        void Factory()
        {
            // Yürüyen bantlar kafesin çevresinde halka gibi döner
            const float d = 13.5f, l = 9f, w = 1.15f, v = 2.6f;
            Conveyors.Add(new Conveyor { Pos = new Vector2(0, d), Half = new Vector2(l, w), Push = new Vector2(v, 0) });
            Conveyors.Add(new Conveyor { Pos = new Vector2(0, -d), Half = new Vector2(l, w), Push = new Vector2(-v, 0) });
            Conveyors.Add(new Conveyor { Pos = new Vector2(d, 0), Half = new Vector2(w, l), Push = new Vector2(0, -v) });
            Conveyors.Add(new Conveyor { Pos = new Vector2(-d, 0), Half = new Vector2(w, l), Push = new Vector2(0, v) });

            Scatter(8, 3.0f, p => Hazards.Add(new Hazard { Pos = p, Radius = R(1.5f, 2.1f) }));
            Scatter(17, 3.9f, p => Add(new Obstacle { Kind = Prop.Machine, Pos = p, Half = Size(R(1.7f, 2.3f), R(1.1f, 1.4f)), Height = R(2.3f, 2.9f), Variant = rng.Next(1000) }));
            Scatter(15, 3.2f, p => Add(new Obstacle { Kind = Prop.Tank, Pos = p, Radius = R(1.1f, 1.6f), Height = R(3.0f, 4.2f), Variant = rng.Next(1000) }));
            Scatter(30, 2.3f, p => Add(new Obstacle { Kind = Prop.Crate, Pos = p, Half = Vector2.one * 0.85f, Height = rng.Next(3) == 0 ? 0.95f : 1.9f, Variant = rng.Next(1000) }));
            Scatter(9, 2.3f, p => Add(new Obstacle { Kind = Prop.Log, Pos = p, Half = Size(1.6f, 0.36f), Height = 0.8f, Variant = rng.Next(1000) }));
            Scatter(16, 1.8f, p => Add(new Obstacle { Kind = Prop.Post, Pos = p, Radius = 0.3f, Height = 6f, Variant = rng.Next(1000) }));
            Scatter(40, 1.6f, p => Bushes.Add(new Bush { Pos = p, Radius = R(1.25f, 1.55f) }));
        }

        void Park()
        {
            Spinners.Add(new Spinner { Pos = new Vector2(-16f, 1f), Radius = 4.6f, Omega = 0.55f });
            Spinners.Add(new Spinner { Pos = new Vector2(2f, -20f), Radius = 3.8f, Omega = -0.75f });
            foreach (var s in Spinners) Add(new Obstacle { Kind = Prop.Pillar, Pos = s.Pos, Radius = 0.9f, Height = 5f });
            Maze(new Vector2(9f, -12f), 6, 4f);
            Scatter(9, 4.4f, p => Add(new Obstacle { Kind = Prop.Tent, Pos = p, Radius = R(1.9f, 2.5f), Height = 5f, Variant = rng.Next(1000) }));
            Scatter(12, 3.0f, p => Add(new Obstacle { Kind = Prop.Booth, Pos = p, Half = Size(1.5f, 1.05f), Height = 2.7f, Variant = rng.Next(1000) }));
            Scatter(8, 2.3f, p => Add(new Obstacle { Kind = Prop.Log, Pos = p, Half = Size(1.4f, 0.36f), Height = 0.8f, Variant = rng.Next(1000) }));
            Scatter(16, 1.8f, p => Add(new Obstacle { Kind = Prop.Post, Pos = p, Radius = 0.18f, Height = 5f, Variant = rng.Next(1000) }));
            Scatter(18, 1.8f, p => Add(new Obstacle { Kind = Prop.Tree, Pos = p, Radius = R(0.3f, 0.42f), Height = 5f, Variant = rng.Next(1000) }));
            Scatter(38, 1.6f, p => Bushes.Add(new Bush { Pos = p, Radius = R(1.25f, 1.6f) }));
        }

        /// <summary>Çalı duvarlı labirent. Önce her hücreye ulaşan bir yol oyulur, sonra birkaç duvar daha açılır ki çıkmazda kalınmasın.</summary>
        void Maze(Vector2 origin, int n, float cell)
        {
            var right = new bool[n, n]; var up = new bool[n, n]; var seen = new bool[n, n];
            var stack = new Stack<int>();
            stack.Push(0); seen[0, 0] = true;
            while (stack.Count > 0)
            {
                int c = stack.Peek(), x = c % n, y = c / n;
                var options = new List<int>();
                if (x > 0 && !seen[x - 1, y]) options.Add(0);
                if (x < n - 1 && !seen[x + 1, y]) options.Add(1);
                if (y > 0 && !seen[x, y - 1]) options.Add(2);
                if (y < n - 1 && !seen[x, y + 1]) options.Add(3);
                if (options.Count == 0) { stack.Pop(); continue; }
                int o = options[rng.Next(options.Count)];
                if (o == 0) { right[x - 1, y] = true; x--; } else if (o == 1) { right[x, y] = true; x++; } else if (o == 2) { up[x, y - 1] = true; y--; } else { up[x, y] = true; y++; }
                seen[x, y] = true;
                stack.Push(y * n + x);
            }
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (x < n - 1 && !right[x, y] && rng.Next(100) < 72) Hedge(origin + new Vector2((x + 1) * cell, (y + 0.5f) * cell), new Vector2(0.34f, cell / 2f));
                    if (y < n - 1 && !up[x, y] && rng.Next(100) < 72) Hedge(origin + new Vector2((x + 0.5f) * cell, (y + 1) * cell), new Vector2(cell / 2f, 0.34f));
                }
            for (int i = 0; i < n; i++) // dış duvar, her kenarda iki kapı
            {
                float t = (i + 0.5f) * cell, l = n * cell;
                if (i % 3 != 1) { Hedge(origin + new Vector2(0, t), new Vector2(0.34f, cell / 2f)); Hedge(origin + new Vector2(l, t), new Vector2(0.34f, cell / 2f)); }
                if (i % 3 != 2) { Hedge(origin + new Vector2(t, 0), new Vector2(cell / 2f, 0.34f)); Hedge(origin + new Vector2(t, l), new Vector2(cell / 2f, 0.34f)); }
            }
        }

        void Hedge(Vector2 p, Vector2 half)
        {
            var o = new Obstacle { Kind = Prop.Hedge, Pos = p, Half = half, Height = 2.5f, Variant = rng.Next(1000) };
            foreach (var s in Stations) if (o.Distance(s) < 2.2f) return;
            foreach (var s in Passages) if (o.Distance(s) < 2.4f) return;
            foreach (var s in ItemSpots) if (o.Distance(s) < 1.3f) return;
            foreach (var s in Gates) if (o.Distance(s) < 3f) return;
            foreach (var r in Roofs) if (Mathf.Abs(p.x - r.Pos.x) < r.Half.x + half.x + 1.8f && Mathf.Abs(p.y - r.Pos.y) < r.Half.y + half.y + 1.8f) return;
            Add(o);
        }

        /// <summary>Bu noktadaki bandın itme hızı; bant yoksa sıfır.</summary>
        public Vector2 PushAt(Vector2 p)
        {
            for (int i = 0; i < Conveyors.Count; i++)
                if (Mathf.Abs(p.x - Conveyors[i].Pos.x) < Conveyors[i].Half.x && Mathf.Abs(p.y - Conveyors[i].Pos.y) < Conveyors[i].Half.y) return Conveyors[i].Push;
            for (int i = 0; i < Spinners.Count; i++)
            {
                var d = p - Spinners[i].Pos;
                if (d.magnitude < Spinners[i].Radius) return new Vector2(d.y, -d.x) * Spinners[i].Omega; // Unity'de +Y dönüşüyle aynı yön
            }
            return Vector2.zero;
        }

        public bool InHazard(Vector2 p)
        {
            for (int i = 0; i < Hazards.Count; i++) if ((Hazards[i].Pos - p).magnitude < Hazards[i].Radius) return true;
            return false;
        }

        float R(float a, float b) { return a + (float)rng.NextDouble() * (b - a); }

        void Add(Obstacle o)
        {
            o.Style = Kind;
            Obstacles.Add(o);
            float ext = (o.Radius > 0 ? o.Radius : Mathf.Max(o.Half.x, o.Half.y)) + 1.2f;
            for (int x = Cell(o.Pos.x - ext); x <= Cell(o.Pos.x + ext); x++)
                for (int y = Cell(o.Pos.y - ext); y <= Cell(o.Pos.y + ext); y++)
                {
                    int i = y * BN + x;
                    if (buckets[i] == null) buckets[i] = new List<Obstacle>();
                    buckets[i].Add(o);
                }
        }

        static int Cell(float v) { return Mathf.Clamp((int)((v + Bucket * BN / 2) / Bucket), 0, BN - 1); }

        /// <summary>Noktaya yaklaşık 1 metreden yakın olabilecek nesneler.</summary>
        public List<Obstacle> Near(Vector2 p) { return buckets[Cell(p.y) * BN + Cell(p.x)] ?? Empty; }

        void Wall(float x, float y, float hx, float hy, float h)
        {
            Add(new Obstacle { Kind = Prop.Wall, Pos = new Vector2(x, y), Half = new Vector2(hx, hy), Height = h });
        }

        /// <summary>İki kapılı kulübe: ön ve arka duvarda 2,6 m boşluk, yani içeride köşeye sıkışmazsın.</summary>
        void Cabin(Vector2 c, float hx, float hy, int variant)
        {
            const float t = 0.2f, door = 1.3f, h = 3f;
            Wall(c.x - hx, c.y, t, hy + t, h);
            Wall(c.x + hx, c.y, t, hy + t, h);
            float seg = (hx - door) / 2f;
            foreach (float s in new[] { -1f, 1f })
            {
                Wall(c.x - door - seg, c.y + s * hy, seg, t, h);
                Wall(c.x + door + seg, c.y + s * hy, seg, t, h);
            }
            Roofs.Add(new Roofed { Pos = c, Half = new Vector2(hx, hy), Style = Kind });
        }

        void Cave(Vector2 c, float len)
        {
            if (Kind != MapKind.Forest) // şehirde beton tünel, fabrikada boru koridoru
            {
                Wall(c.x, c.y + 2.1f, len, 0.3f, 3f);
                Wall(c.x, c.y - 2.1f, len, 0.3f, 3f);
                Roofs.Add(new Roofed { Pos = c, Half = new Vector2(len, 2.3f), Cave = true, Style = Kind });
                return;
            }
            for (int i = 0; i <= 5; i++)
            {
                float x = c.x - len + i * len * 2f / 5f;
                Add(new Obstacle { Kind = Prop.Rock, Pos = new Vector2(x, c.y + 2.9f), Radius = 1.45f, Height = 3f, Variant = i * 7 });
                Add(new Obstacle { Kind = Prop.Rock, Pos = new Vector2(x, c.y - 2.9f), Radius = 1.45f, Height = 3f, Variant = i * 7 + 3 });
            }
            Roofs.Add(new Roofed { Pos = c, Half = new Vector2(len, 3f), Cave = true });
        }

        void Station(Vector2 p)
        {
            Stations.Add(p);
            Add(new Obstacle { Kind = Prop.Station, Pos = p, Radius = 0.55f, Height = 1.6f });
        }

        void Scatter(int count, float gap, System.Action<Vector2> place)
        {
            int guard = 0;
            for (int made = 0; made < count && guard < 6000; guard++)
            {
                var p = new Vector2(R(-Half + 2, Half - 2), R(-Half + 2, Half - 2));
                if (p.magnitude < 9f) continue; // hapishane çevresi açık kalsın
                bool ok = true;
                foreach (var r in Roofs)
                    if (Mathf.Abs(p.x - r.Pos.x) < r.Half.x + 3.4f && Mathf.Abs(p.y - r.Pos.y) < r.Half.y + 3.4f) { ok = false; break; }
                if (ok) foreach (var s in Stations) if ((p - s).magnitude < 4f) { ok = false; break; }
                if (ok) foreach (var c in Conveyors) if (Mathf.Abs(p.x - c.Pos.x) < c.Half.x + gap && Mathf.Abs(p.y - c.Pos.y) < c.Half.y + gap) { ok = false; break; }
                if (ok) foreach (var c in Spinners) if ((p - c.Pos).magnitude < c.Radius + gap) { ok = false; break; }
                if (ok) foreach (var g in Gates) if ((p - g).magnitude < gap + 2f) { ok = false; break; }
                if (ok) foreach (var h in Hazards) if ((p - h.Pos).magnitude < h.Radius + gap) { ok = false; break; }
                if (ok) foreach (var s in Passages) if ((p - s).magnitude < gap + 1.6f) { ok = false; break; }
                if (ok) foreach (var s in ItemSpots) if ((p - s).magnitude < gap + 0.8f) { ok = false; break; }
                if (ok) foreach (var o in Obstacles) if (o.Distance(p) < gap) { ok = false; break; }
                if (ok) foreach (var b in Bushes) if ((p - b.Pos).magnitude < b.Radius + gap) { ok = false; break; }
                if (!ok) continue;
                place(p);
                made++;
            }
        }

        /// <summary>İki nokta arasında görüşü kapatan bir şey var mı?</summary>
        public bool Blocked(Vector2 a, Vector2 b, float clearance, float eyeHeight)
        {
            float len = (b - a).magnitude;
            int n = Mathf.Max(1, (int)(len / 0.3f));
            for (int i = 0; i <= n; i++)
            {
                var p = a + (b - a) * ((float)i / n);
                var near = Near(p);
                for (int k = 0; k < near.Count; k++)
                    if (near[k].Height > eyeHeight && near[k].Distance(p) < clearance) return true;
            }
            return false;
        }

        /// <summary>Karakteri engellerin dışına iter. y: ayak yüksekliği (kütüğün üstündeysen kütük engellemez).</summary>
        public Vector2 Resolve(Vector2 p, float y)
        {
            const float r = GameConfig.AgentRadius;
            for (int pass = 0; pass < 3; pass++)
            {
                var near = Near(p);
                for (int k = 0; k < near.Count; k++)
                {
                    var o = near[k];
                    if (y > o.Height - 0.12f) continue;
                    if (o.Radius > 0f)
                    {
                        var d = p - o.Pos;
                        float m = d.magnitude;
                        if (m < o.Radius + r) p = o.Pos + (m > 1e-4f ? d / m : Vector2.right) * (o.Radius + r);
                    }
                    else
                    {
                        float dx = p.x - o.Pos.x, dy = p.y - o.Pos.y;
                        float px = o.Half.x + r - Mathf.Abs(dx), py = o.Half.y + r - Mathf.Abs(dy);
                        if (px <= 0f || py <= 0f) continue;
                        if (px < py) p.x += dx >= 0 ? px : -px; else p.y += dy >= 0 ? py : -py;
                    }
                }
            }
            p.x = Mathf.Clamp(p.x, -Half + r, Half - r);
            p.y = Mathf.Clamp(p.y, -Half + r, Half - r);
            return p;
        }

        public float GroundAt(Vector2 p, float y)
        {
            float g = 0f;
            var near = Near(p);
            for (int k = 0; k < near.Count; k++)
                if ((near[k].Height <= 1.2f || near[k].Radius <= 0f && near[k].Height <= 2f) && y >= near[k].Height - 0.12f && near[k].Distance(p) < 0.25f) g = Mathf.Max(g, near[k].Height);
            return g;
        }

        public bool InBush(Vector2 p)
        {
            for (int i = 0; i < Bushes.Count; i++)
                if ((Bushes[i].Pos - p).sqrMagnitude < Bushes[i].Radius * Bushes[i].Radius) return true;
            return false;
        }
    }
}
