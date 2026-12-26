using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    public enum Weather { Clear, Sunset, Fog, Rain, Snow, Night }

    /// <summary>Parçacıklar, hava durumu ve ışık. Parçalar tek küp modelini paylaşır; ek dosya ya da gölgelendirici gerekmez.</summary>
    public class Fx : MonoBehaviour
    {
        class Bit { public Transform T; public Vector3 Vel, Spin; public float Life, Max, Size; }

        public static readonly string[] WeatherNames = { "", "Gün batımı", "Sis", "Yağmur", "Kar", "Gece" };
        const int MaxBits = 160;
        readonly List<Bit> bits = new List<Bit>();
        readonly List<Transform> drops = new List<Transform>();
        readonly List<Vector3> dropPos = new List<Vector3>();
        Palette pal;
        Mesh cube;
        Light sun;
        Weather weather;
        float dust;

        public static Fx Create(Transform parent, Palette pal, Light sun, Weather weather)
        {
            var go = new GameObject("Efektler");
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<Fx>();
            f.pal = pal; f.sun = sun; f.weather = weather;
            f.cube = ModelFactory.CubeModel(Color.white).ToMesh("Parca");
            if (weather == Weather.Rain || weather == Weather.Snow)
            {
                int n = Save.Data.quality == 0 ? 60 : 150;
                for (int i = 0; i < n; i++)
                {
                    var t = f.Piece(weather == Weather.Rain ? new Color(0.75f, 0.87f, 1f) : Color.white);
                    t.localScale = weather == Weather.Rain ? new Vector3(0.015f, 0.55f, 0.015f) : Vector3.one * 0.07f;
                    f.drops.Add(t);
                    f.dropPos.Add(new Vector3(Random.Range(-13f, 13f), Random.Range(0f, 13f), Random.Range(-13f, 13f)));
                }
            }
            return f;
        }

        void OnDestroy() { Destroy(cube); }

        Transform Piece(Color c)
        {
            var go = new GameObject("Parca", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.GetComponent<MeshFilter>().sharedMesh = cube;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = pal.Get(Paint.Flat(c));
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go.transform;
        }

        /// <summary>Bir noktadan dört yana saçılan renkli parçalar.</summary>
        public void Burst(Vector3 pos, Color color, int count, float power = 4f, float size = 0.13f, float life = 0.8f)
        {
            for (int i = 0; i < count; i++)
            {
                Bit b = null;
                foreach (var x in bits) if (x.Life <= 0f) { b = x; break; }
                if (b == null)
                {
                    if (bits.Count >= MaxBits) return;
                    b = new Bit { T = Piece(color) };
                    bits.Add(b);
                }
                b.T.GetComponent<MeshRenderer>().sharedMaterial = pal.Get(Paint.Flat(i % 3 == 0 ? Color.white : color));
                b.T.gameObject.SetActive(true);
                b.T.position = pos;
                var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y);
                b.Vel = d * power * Random.Range(0.5f, 1.1f); b.Spin = Random.onUnitSphere * 500f;
                b.Life = b.Max = life * Random.Range(0.7f, 1.2f); b.Size = size * Random.Range(0.6f, 1.3f);
            }
        }

        /// <summary>Koşan karakterlerin ayağından kalkan toz.</summary>
        public void Dust(Agent a, float dt)
        {
            if (!a.Sprinting || !a.Grounded || a.Vel.magnitude < 5f) return;
            dust -= dt;
            if (dust > 0f) return;
            dust = 0.09f;
            Burst(new Vector3(a.Pos.x, a.Y + 0.08f, a.Pos.y), new Color(0.9f, 0.86f, 0.76f), 1, 0.9f, 0.12f, 0.45f);
        }

        /// <param name="day">Maçın ne kadarı geçti (0-1): güneş yavaşça alçalır.</param>
        public void Refresh(float dt, Vector3 cam, float day)
        {
            foreach (var b in bits)
            {
                if (b.Life <= 0f) continue;
                b.Life -= dt;
                if (b.Life <= 0f) { b.T.gameObject.SetActive(false); continue; }
                b.Vel += Vector3.down * 9f * dt;
                var p = b.T.position + b.Vel * dt;
                if (p.y < 0.05f) { p.y = 0.05f; b.Vel = new Vector3(b.Vel.x * 0.6f, Mathf.Abs(b.Vel.y) * 0.35f, b.Vel.z * 0.6f); }
                b.T.position = p;
                b.T.Rotate(b.Spin * dt);
                b.T.localScale = Vector3.one * (b.Size * Mathf.Clamp01(b.Life / b.Max * 2f));
            }
            for (int i = 0; i < drops.Count; i++)
            {
                var p = dropPos[i];
                if (weather == Weather.Rain) p.y -= 17f * dt;
                else { p.y -= 1.7f * dt; p.x += Mathf.Sin(Time.time + i) * 0.5f * dt; }
                // Yağış kutusu kamerayla gelir ama damlalar dünyada durur
                p.x = Wrap(p.x, cam.x); p.z = Wrap(p.z, cam.z);
                if (p.y < 0f) { p.y += 13f; }
                dropPos[i] = p; drops[i].position = p;
            }
            if (sun != null) Shine(sun, weather, day);
        }

        static float Wrap(float v, float c) { return c + Mathf.Repeat(v - c + 13f, 26f) - 13f; }

        static void Shine(Light sun, Weather w, float day)
        {
            float low = w == Weather.Sunset ? 14f : Mathf.Lerp(46f, 27f, day);
            sun.transform.rotation = Quaternion.Euler(low, -38f + day * 30f, 0f);
            var warm = Color.Lerp(new Color(1f, 0.93f, 0.78f), new Color(1f, 0.8f, 0.58f), day);
            sun.color = w == Weather.Night ? new Color(0.55f, 0.68f, 1f) : w == Weather.Sunset ? new Color(1f, 0.62f, 0.38f) : w == Weather.Rain || w == Weather.Fog || w == Weather.Snow ? new Color(0.88f, 0.93f, 1f) : warm;
            sun.intensity = w == Weather.Night ? 0.3f : w == Weather.Rain ? 0.8f : w == Weather.Fog ? 0.95f : w == Weather.Snow ? 1.2f : 1.55f;
        }

        /// <summary>Ortam ışığı, sis ve gökyüzü tonu.</summary>
        public static void Mood(Weather w, Camera cam)
        {
            float k = w == Weather.Night ? 0.24f : w == Weather.Rain ? 0.72f : w == Weather.Fog ? 0.88f : 1f;
            Color tint = w == Weather.Night ? new Color(0.62f, 0.74f, 1.1f) : w == Weather.Sunset ? new Color(1.12f, 0.88f, 0.8f) : Color.white;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 0.92f) * tint * k;
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.64f, 0.58f) * tint * k;
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.42f, 0.28f) * tint * k;
            var fog = w == Weather.Night ? new Color(0.05f, 0.08f, 0.17f) : w == Weather.Sunset ? new Color(0.98f, 0.72f, 0.56f) : w == Weather.Rain ? new Color(0.56f, 0.64f, 0.72f) : w == Weather.Fog ? new Color(0.8f, 0.86f, 0.9f) : ModelFactory.FogColor;
            RenderSettings.fogColor = cam.backgroundColor = fog;
            RenderSettings.fogStartDistance = w == Weather.Fog ? 9f : w == Weather.Night ? 14f : w == Weather.Rain || w == Weather.Snow ? 25f : 45f;
            RenderSettings.fogEndDistance = w == Weather.Fog ? 58f : w == Weather.Night ? 75f : w == Weather.Rain || w == Weather.Snow ? 150f : 420f;
            var sky = RenderSettings.skybox;
            if (sky == null) return;
            if (sky.HasProperty("_Tint")) sky.SetColor("_Tint", w == Weather.Sunset ? new Color(0.66f, 0.44f, 0.38f) : w == Weather.Night ? new Color(0.3f, 0.38f, 0.62f) : new Color(0.5f, 0.5f, 0.5f));
            if (sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", w == Weather.Night ? 0.22f : w == Weather.Rain ? 0.7f : 1f);
        }

        /// <summary>Gece avcının elindeki fener.</summary>
        public static void Lantern(Transform owner, bool hunter)
        {
            var go = new GameObject("Fener", typeof(Light));
            go.transform.SetParent(owner, false);
            go.transform.localPosition = new Vector3(0f, 1.5f, 0.4f);
            go.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            var l = go.GetComponent<Light>();
            l.type = hunter ? LightType.Spot : LightType.Point;
            l.range = hunter ? 22f : 6f; l.spotAngle = 62f;
            l.color = hunter ? new Color(1f, 0.9f, 0.65f) : new Color(0.6f, 0.85f, 1f);
            l.intensity = hunter ? 9f : 1.6f;
            l.shadows = LightShadows.None;
        }
    }
}
