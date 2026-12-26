using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Harita verisinden (ForestLayout) 3D ormanı kurar.</summary>
    public class ForestView : MonoBehaviour
    {
        MatchSim sim;
        Palette pal;
        readonly List<GameObject> roofs = new List<GameObject>();
        readonly List<Transform> crystals = new List<Transform>();
        readonly List<MeshRenderer> crystalRenderers = new List<MeshRenderer>();
        readonly List<GameObject> beams = new List<GameObject>();

        public static ForestView Create(MatchSim sim, Transform parent, Palette pal)
        {
            var go = new GameObject("GizemliOrman");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ForestView>();
            v.sim = sim; v.pal = pal;
            v.Build();
            return v;
        }

        void Build()
        {
            var map = sim.Map;
            float detail = ModelFactory.Detail;
            BuildGround(map, ModelFactory.Detail < 0.6f ? 320 : map.Kind == MapKind.Forest ? 448 : 640);

            // 4x4 bölge: kameranın görmediği taraf hiç çizilmez
            const int n = 4;
            float size = ForestLayout.Half * 2f / n;
            var zones = new MeshKit[n * n];
            for (int i = 0; i < zones.Length; i++) zones[i] = new MeshKit();
            System.Func<Vector2, MeshKit> zone = p => zones[Mathf.Clamp((int)((p.x + ForestLayout.Half) / size), 0, n - 1) + n * Mathf.Clamp((int)((p.y + ForestLayout.Half) / size), 0, n - 1)];
            foreach (var o in map.Obstacles) ModelFactory.AddProp(zone(o.Pos), o, detail);
            for (int i = 0; i < map.Bushes.Count; i++) ModelFactory.AddBush(zone(map.Bushes[i].Pos), map.Bushes[i], i, detail, map.Kind);
            for (int i = 0; i < zones.Length; i++)
            {
                if (zones[i].Verts.Count > 0) zones[i].ToObject("Bolge" + i, transform, pal);
                if (map.Kind == MapKind.Factory) continue;
                var meadow = new MeshKit();
                ModelFactory.AddMeadow(meadow, map, -ForestLayout.Half + i % n * size, -ForestLayout.Half + i / n * size, size, detail, i + 100);
                if (meadow.Verts.Count == 0) continue;
                var g = meadow.ToObject("Cimen" + i, transform, pal);
                g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            BuildMachinery(map);
            foreach (var r in map.Roofs) roofs.Add(ModelFactory.RoofModel(r).ToObject(r.Cave ? "MagaraTavani" : "Cati", transform, pal));
            foreach (var t in sim.Tasks)
            {
                var c = ModelFactory.Crystal(ModelFactory.TaskClosedColor).ToObject("Kristal", transform, pal);
                c.transform.position = new Vector3(t.Pos.x, 1.6f, t.Pos.y);
                crystals.Add(c.transform);
                crystalRenderers.Add(c.GetComponent<MeshRenderer>());
                var beam = new MeshKit().Tube(Vector3.zero, Vector3.up * 26f, 0.09f, 0.09f, ModelFactory.TaskOpenColor, 6, false).ToObject("Isik", transform, pal);
                beam.transform.position = new Vector3(t.Pos.x, 2.2f, t.Pos.y);
                beam.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                beam.SetActive(false);
                beams.Add(beam);
            }
        }

        readonly List<Transform> belts = new List<Transform>(), gears = new List<Transform>();
        readonly List<Transform> spinners = new List<Transform>(), cabins = new List<Transform>();
        readonly List<float> spinSpeed = new List<float>();
        Transform wheel;
        readonly List<Vector3> beltHome = new List<Vector3>(), beltDir = new List<Vector3>();

        /// <summary>Hareketli parçalar: bant okları ve makine dişlileri.</summary>
        void BuildMachinery(ForestLayout map)
        {
            foreach (var c in map.Conveyors)
            {
                ModelFactory.ConveyorModel(c).ToObject("Bant", transform, pal).transform.position = new Vector3(c.Pos.x, 0, c.Pos.y);
                var t = ModelFactory.BeltArrows(c).ToObject("BantOklari", transform, pal).transform;
                beltHome.Add(new Vector3(c.Pos.x, 0, c.Pos.y)); beltDir.Add(new Vector3(c.Push.x, 0, c.Push.y));
                belts.Add(t);
            }
            foreach (var s in map.Spinners)
            {
                var t = ModelFactory.CarouselModel(s).ToObject("DonenPlatform", transform, pal).transform;
                t.position = new Vector3(s.Pos.x, 0, s.Pos.y);
                spinners.Add(t); spinSpeed.Add(s.Omega * Mathf.Rad2Deg);
            }
            if (map.Kind == MapKind.Park)
            {
                wheel = ModelFactory.WheelModel().ToObject("DonmeDolap", transform, pal).transform;
                wheel.position = new Vector3(-6f, 19f, 58f);
                for (int i = 0; i < 10; i++) cabins.Add(ModelFactory.WheelCabin(i).ToObject("Kabin", transform, pal).transform);
            }
            for (int i = 0; i < map.Hazards.Count; i++)
                ModelFactory.HazardModel(map.Hazards[i], i).ToObject("Asit", transform, pal).transform.position = new Vector3(map.Hazards[i].Pos.x, 0, map.Hazards[i].Pos.y);
            foreach (var o in map.Obstacles)
            {
                if (o.Kind != Prop.Machine) continue;
                var g = ModelFactory.GearModel(o.Variant).ToObject("Disli", transform, pal).transform;
                bool wide = o.Half.x > o.Half.y;
                g.position = new Vector3(o.Pos.x, o.Height * 0.55f, o.Pos.y) + (wide ? new Vector3(o.Half.x * 0.45f, 0, -o.Half.y - 0.09f) : new Vector3(-o.Half.x - 0.09f, 0, o.Half.y * 0.45f));
                g.rotation = Quaternion.Euler(0, wide ? 0 : 90, 0);
                gears.Add(g);
            }
        }

        Texture2D groundTex;
        Material groundMat;

        /// <summary>Çimen tonları ve kum patikalar tek bir dokuya boyanır.</summary>
        void BuildGround(ForestLayout map, int res)
        {
            const float half = 60f;
            groundTex = new Texture2D(res, res, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            var px = new Color[res * res];
            for (int y = 0; y < res; y++)
                for (int x = 0; x < res; x++)
                    px[y * res + x] = ModelFactory.GroundColor(map, new Vector2((x + 0.5f) / res * 2f - 1f, (y + 0.5f) / res * 2f - 1f) * half);
            groundTex.SetPixels(px); groundTex.Apply();
            groundMat = pal.Textured(groundTex, false);
            groundMat.SetFloat("_Smoothness", 0f);
            var m = new Mesh { name = "Zemin" };
            m.vertices = new[] { new Vector3(-half, 0, -half), new Vector3(-half, 0, half), new Vector3(half, 0, half), new Vector3(half, 0, -half) };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            var go = new GameObject("Zemin");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterial = groundMat;
        }

        void OnDestroy() { Destroy(groundTex); Destroy(groundMat); }

        public void Refresh(Vector3 focus)
        {
            for (int i = 0; i < roofs.Count; i++)
            {
                var r = sim.Map.Roofs[i];
                bool inside = Mathf.Abs(focus.x - r.Pos.x) < r.Half.x + 1.2f && Mathf.Abs(focus.z - r.Pos.y) < r.Half.y + 1.2f;
                if (roofs[i].activeSelf == inside) roofs[i].SetActive(!inside); // içerideyken çatıyı kaldır
            }
            for (int i = 0; i < belts.Count; i++) belts[i].position = beltHome[i] + beltDir[i].normalized * (Time.time * beltDir[i].magnitude % ModelFactory.BeltStep);
            for (int i = 0; i < spinners.Count; i++) spinners[i].Rotate(0, spinSpeed[i] * Time.deltaTime, 0);
            if (wheel != null)
            {
                float turn = Time.time * 6f;
                wheel.rotation = Quaternion.Euler(0, 0, turn);
                for (int i = 0; i < cabins.Count; i++) { float a = (turn + i * 36f) * Mathf.Deg2Rad; cabins[i].position = wheel.position + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 15f; }
            }
            for (int i = 0; i < gears.Count; i++) gears[i].Rotate(0, 0, (i % 2 == 0 ? 70f : -95f) * Time.deltaTime, Space.Self);
            for (int i = 0; i < crystals.Count; i++)
            {
                var t = sim.Tasks[i];
                bool live = t.Open && !t.Done;
                crystals[i].rotation = Quaternion.Euler(0, Time.time * (live ? 90f + t.Workers * 240f : 12f), 0);
                crystalRenderers[i].sharedMaterial = pal.Get(t.Done ? ModelFactory.TaskDoneColor : t.Open ? ModelFactory.TaskColors[(int)t.Kind] : ModelFactory.TaskClosedColor);
                if (beams[i].activeSelf != live) beams[i].SetActive(live);
            }
        }
    }
}
