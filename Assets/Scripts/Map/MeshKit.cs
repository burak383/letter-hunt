using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Alttan üste iki renk arasında yumuşak geçiş. Leaf: iki yüzü de çizilir (yaprak, çimen).</summary>
    public struct Paint : System.IEquatable<Paint>
    {
        public Color Lo, Hi; public bool Leaf, Gloss;
        public Paint(Color lo, Color hi, bool leaf = false) { Lo = lo; Hi = hi; Leaf = leaf; Gloss = false; }
        public static Paint Flat(Color c) { return new Paint(c, c); }
        /// <summary>Düz renk verilince altını biraz koyultur, üstünü biraz açar.</summary>
        public static implicit operator Paint(Color c)
        {
            return new Paint(new Color(c.r * 0.74f, c.g * 0.72f, c.b * 0.8f), Color.Lerp(c, Color.white, 0.08f));
        }
        public bool Equals(Paint o) { return Lo == o.Lo && Hi == o.Hi && Leaf == o.Leaf && Gloss == o.Gloss; }
        public override bool Equals(object o) { return o is Paint && Equals((Paint)o); }
        public override int GetHashCode() { return Lo.GetHashCode() * 31 + Hi.GetHashCode() + (Leaf ? 1 : 0) + (Gloss ? 2 : 0); }
    }

    /// <summary>
    /// Kodla 3D model üretir. Aynı renkteki parçalar tek alt-mesh'te birleşir; böylece bütün orman birkaç çizim çağrısıdır
    /// ve telefonda da akıcı çalışır. İleride gerçek modellerle değiştirmek istersen CharacterView / ForestView'a bak.
    /// </summary>
    public class MeshKit
    {
        public readonly List<Vector3> Verts = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<Paint> Paints = new List<Paint>();
        public readonly List<List<int>> Tris = new List<List<int>>();

        List<int> Sub(Paint c)
        {
            int i = Paints.IndexOf(c);
            if (i < 0) { i = Paints.Count; Paints.Add(c); Tris.Add(new List<int>()); }
            return Tris[i];
        }

        int V(Vector3 p, Vector3 n, float t) { Verts.Add(p); Normals.Add(n); Uvs.Add(new Vector2(0.5f, t)); return Verts.Count - 1; }

        void Tri(List<int> t, int a, int b, int c)
        {
            var g = Vector3.Cross(Verts[b] - Verts[a], Verts[c] - Verts[a]);
            if (g.sqrMagnitude < 1e-12f) return;
            t.Add(a);
            if (Vector3.Dot(g, Normals[a] + Normals[b] + Normals[c]) >= 0f) { t.Add(b); t.Add(c); } else { t.Add(c); t.Add(b); }
        }

        /// <summary>Elips küre. flat: yüzeyleri düz gölgeli (low-poly) yapar. noise: kaya/çalı pürüzü.</summary>
        public MeshKit Ball(Vector3 c, Vector3 r, Paint col, int seg = 12, bool flat = false, float noise = 0f, int seed = 0)
        {
            int rings = Mathf.Max(3, seg / 2);
            var p = new Vector3[(rings + 1) * (seg + 1)];
            var n = new Vector3[p.Length];
            var t = new float[p.Length];
            for (int y = 0; y <= rings; y++)
                for (int x = 0; x <= seg; x++)
                {
                    float a = y * Mathf.PI / rings, b = (x % seg) * Mathf.PI * 2f / seg;
                    var d = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Cos(a), Mathf.Sin(a) * Mathf.Sin(b));
                    float k = 1f;
                    if (noise > 0f)
                    {
                        int hx = (y == 0 || y == rings) ? 0 : x % seg;
                        float h = Mathf.Sin(hx * 12.9898f + y * 78.233f + seed * 3.17f) * 43758.547f;
                        k = 1f + noise * ((h - Mathf.Floor(h)) * 2f - 1f);
                    }
                    int i = y * (seg + 1) + x;
                    t[i] = 0.5f + 0.5f * d.y;
                    p[i] = c + new Vector3(d.x * r.x, d.y * r.y, d.z * r.z) * k;
                    n[i] = new Vector3(d.x / r.x, d.y / r.y, d.z / r.z).normalized;
                }
            Grid(p, n, t, rings, seg, col, flat);
            return this;
        }

        void Grid(Vector3[] p, Vector3[] n, float[] v, int rows, int cols, Paint col, bool flat)
        {
            var t = Sub(col);
            if (!flat)
            {
                int o = Verts.Count;
                for (int i = 0; i < p.Length; i++) V(p[i], n[i], v[i]);
                for (int y = 0; y < rows; y++)
                    for (int x = 0; x < cols; x++)
                    {
                        int a = o + y * (cols + 1) + x, b = a + cols + 1;
                        Tri(t, a, b, a + 1); Tri(t, a + 1, b, b + 1);
                    }
                return;
            }
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int a = y * (cols + 1) + x, b = a + cols + 1;
                    Face(t, p[a], p[b], p[a + 1], n[a] + n[b] + n[a + 1], v[a], v[b], v[a + 1]);
                    Face(t, p[a + 1], p[b], p[b + 1], n[a + 1] + n[b] + n[b + 1], v[a + 1], v[b], v[b + 1]);
                }
        }

        void Face(List<int> t, Vector3 a, Vector3 b, Vector3 c, Vector3 outward, float ta = 0.5f, float tb = 0.5f, float tc = 0.5f)
        {
            var g = Vector3.Cross(b - a, c - a);
            if (g.sqrMagnitude < 1e-10f) return;
            g = g.normalized;
            if (Vector3.Dot(g, outward) < 0f) g = -g;
            Tri(t, V(a, g, ta), V(b, g, tb), V(c, g, tc));
        }

        /// <summary>a'dan b'ye boru; iki ucun yarıçapı farklı olabilir (ra = rb → silindir, rb = 0 → koni).</summary>
        public MeshKit Tube(Vector3 a, Vector3 b, float ra, float rb, Paint col, int seg = 10, bool caps = true, bool flat = false)
        {
            var d = (b - a).normalized;
            var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            var w = Vector3.Cross(d, u);
            var p = new Vector3[2 * (seg + 1)];
            var n = new Vector3[p.Length];
            var v = new float[p.Length];
            float slope = (ra - rb) / Mathf.Max(0.001f, (b - a).magnitude);
            for (int i = 0; i <= seg; i++)
            {
                float t = (i % seg) * Mathf.PI * 2f / seg;
                var r = u * Mathf.Cos(t) + w * Mathf.Sin(t);
                p[i] = a + r * ra; p[i + seg + 1] = b + r * rb;
                n[i] = n[i + seg + 1] = (r + d * slope).normalized;
                v[i] = 0f; v[i + seg + 1] = 1f;
            }
            Grid(p, n, v, 1, seg, col, flat);
            if (caps)
                for (int e = 0; e < 2; e++)
                {
                    float rr = e == 0 ? ra : rb;
                    if (rr < 0.001f) continue;
                    var tr = Sub(col);
                    var nn = e == 0 ? -d : d;
                    int o = V(e == 0 ? a : b, nn, e);
                    for (int i = 0; i <= seg; i++) V(p[i + e * (seg + 1)], nn, e);
                    for (int i = 0; i < seg; i++) Tri(tr, o, o + 1 + i, o + 2 + i);
                }
            return this;
        }

        public MeshKit Capsule(Vector3 a, Vector3 b, float r, Paint col, int seg = 12)
        {
            return Tube(a, b, r, r, col, seg, false).Ball(a, Vector3.one * r, col, seg).Ball(b, Vector3.one * r, col, seg);
        }

        public MeshKit Box(Vector3 c, Vector3 half, Paint col)
        {
            var t = Sub(col);
            for (int ax = 0; ax < 3; ax++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero;
                    n[ax] = s; u[(ax + 1) % 3] = half[(ax + 1) % 3]; v[(ax + 2) % 3] = half[(ax + 2) % 3];
                    var m = c + n * half[ax];
                    Vector3 q0 = m - u - v, q1 = m + u - v, q2 = m + u + v, q3 = m - u + v;
                    float lo = c.y - half.y, inv = 0.5f / Mathf.Max(0.001f, half.y);
                    int a = V(q0, n, (q0.y - lo) * inv), b = V(q1, n, (q1.y - lo) * inv), d = V(q2, n, (q2.y - lo) * inv), e = V(q3, n, (q3.y - lo) * inv);
                    Tri(t, a, b, d); Tri(t, a, d, e);
                }
            return this;
        }

        /// <summary>Düz gölgeli dörtgen; ilk iki köşe altta (t0), son ikisi üstte (t1).</summary>
        public MeshKit Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward, Paint col, float t0, float t1)
        {
            var t = Sub(col);
            Face(t, a, b, c, outward, t0, t0, t1);
            Face(t, a, c, d, outward, t0, t1, t1);
            return this;
        }

        /// <summary>Tek çimen yaprağı: tabanı koyu, ucu açık renkli ince üçgen.</summary>
        public MeshKit Blade(Vector3 p, Vector3 side, Vector3 tip, Paint col)
        {
            var t = Sub(col);
            var n = new Vector3(0f, 1f, 0f);
            t.Add(V(p - side, n, 0f)); t.Add(V(p + side, n, 0f)); t.Add(V(p + tip, n, 1f));
            return this;
        }

        /// <summary>Baklava biçimli yaprak/taç yaprağı. n aydınlatma yönüdür, böylece yığın yumuşak görünür.</summary>
        public MeshKit Leaf(Vector3 c, Vector3 along, Vector3 across, Vector3 n, Paint col, float shade)
        {
            var t = Sub(col);
            int a = V(c - along, n, shade), b = V(c + across, n, shade), d = V(c + along, n, shade), e = V(c - across, n, shade);
            t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(e);
            return this;
        }

        /// <summary>Üstü yaprak kaplı küme: ağaç tacı ve çalılar için.</summary>
        public MeshKit Foliage(Vector3 c, Vector3 r, Paint col, int leaves, float size, System.Random rng, float shadeLo = 0f, float shadeHi = 1f)
        {
            Ball(c, r * 0.86f, new Paint(col.Lo, Color.Lerp(col.Lo, col.Hi, 0.55f)), 8);
            for (int i = 0; i < leaves; i++)
            {
                // Altın oran sarmalı: yapraklar küreye eşit dağılır
                float y = 1f - 2f * (i + 0.5f) / leaves, a = i * 2.39996f, q = Mathf.Sqrt(1f - y * y);
                var d = new Vector3(q * Mathf.Cos(a), y, q * Mathf.Sin(a));
                float j = 0.86f + 0.24f * (float)rng.NextDouble(), spin = (float)rng.NextDouble() * 6.283f, s = size * (0.7f + 0.6f * (float)rng.NextDouble());
                var p = c + new Vector3(d.x * r.x, d.y * r.y, d.z * r.z) * j;
                var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                var w = Vector3.Cross(d, u);
                var al = (u * Mathf.Cos(spin) + w * Mathf.Sin(spin) + d * 0.45f).normalized;
                var ac = Vector3.Cross(al, d).normalized;
                float sh = Mathf.Clamp01((0.5f + 0.5f * y) * 0.85f + (float)rng.NextDouble() * 0.22f - 0.04f);
                Leaf(p, al * s, ac * s * 0.62f, (d + Vector3.up * 0.35f).normalized, col, Mathf.Lerp(shadeLo, shadeHi, sh));
            }
            return this;
        }

        /// <summary>Üçgen kesitli çatı; sırtı X ekseni boyunca uzanır.</summary>
        public MeshKit Gable(Vector3 c, float hx, float hz, float h, Paint roof, Paint side)
        {
            var t = Sub(roof);
            Vector3 l = new Vector3(-hx, 0, 0), r = new Vector3(hx, 0, 0), top = new Vector3(0, h, 0);
            for (int s = -1; s <= 1; s += 2)
            {
                var z = new Vector3(0, 0, s * hz);
                var o = new Vector3(0, hz, s * h);
                Face(t, c + l + z, c + r + z, c + r + top, o);
                Face(t, c + l + z, c + r + top, c + l + top, o);
                Face(t, c + l + z, c + r + z, c + r + top, -o); // içeriden de görünsün
                Face(t, c + l + z, c + r + top, c + l + top, -o);
                var e = s < 0 ? l : r;
                Face(Sub(side), c + e + new Vector3(0, 0, -hz), c + e + new Vector3(0, 0, hz), c + e + top, e);
            }
            return this;
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name };
            if (Verts.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            m.SetVertices(Verts);
            m.SetNormals(Normals);
            m.SetUVs(0, Uvs);
            m.subMeshCount = Tris.Count;
            for (int i = 0; i < Tris.Count; i++) m.SetTriangles(Tris[i], i);
            m.RecalculateBounds();
            return m;
        }

        public GameObject ToObject(string name, Transform parent, Palette palette)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var mats = new Material[Paints.Count];
            for (int i = 0; i < mats.Length; i++) mats[i] = palette.Get(Paints[i]);
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            return go;
        }
    }

    /// <summary>Renk geçişi başına tek malzeme üretir ve paylaştırır.</summary>
    public class Palette
    {
        readonly Material source;
        readonly Dictionary<Paint, Material> cache = new Dictionary<Paint, Material>();
        readonly List<Texture2D> textures = new List<Texture2D>();
        public Palette(Material source) { this.source = source; }

        public Material Get(Paint c)
        {
            Material m;
            if (cache.TryGetValue(c, out m)) return m;
            const int n = 16;
            var t = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int i = 0; i < n; i++) t.SetPixel(0, i, Color.Lerp(c.Lo, c.Hi, i / (n - 1f)));
            t.Apply();
            textures.Add(t);
            m = Textured(t, c.Leaf);
            if (c.Gloss && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.62f);
            cache[c] = m;
            return m;
        }

        public Material Textured(Texture2D t, bool twoSided)
        {
            var m = new Material(source);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white); // URP
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);         // Built-in
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", t);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", twoSided ? 0f : 0.12f);
            if (twoSided && m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);
            return m;
        }

        public void Dispose()
        {
            foreach (var m in cache.Values) Object.Destroy(m);
            foreach (var t in textures) Object.Destroy(t);
            cache.Clear(); textures.Clear();
        }
    }
}
