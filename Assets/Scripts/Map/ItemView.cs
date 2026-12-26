using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Kutular, geçitler, tuzaklar, sahte harfler, ayak izleri ve tarama halkası.</summary>
    public class ItemView : MonoBehaviour
    {
        MatchSim sim;
        Palette pal;
        readonly List<Transform> boxes = new List<Transform>();
        readonly List<GameObject> traps = new List<GameObject>(), tracks = new List<GameObject>();
        readonly Dictionary<Decoy, CharacterView> decoys = new Dictionary<Decoy, CharacterView>();
        readonly List<GameObject> snares = new List<GameObject>(), parts = new List<GameObject>();
        readonly List<GameObject> smokes = new List<GameObject>(), pads = new List<GameObject>();
        GameObject trackModel, gate;
        Transform ring;
        float ringTime = 9f, ringSize;

        public static ItemView Create(MatchSim sim, Transform parent, Palette pal)
        {
            var go = new GameObject("Esyalar");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ItemView>();
            v.sim = sim; v.pal = pal;
            foreach (var b in sim.Boxes)
            {
                var t = ModelFactory.ItemBoxModel().ToObject("Kutu", go.transform, pal).transform;
                t.position = new Vector3(b.Pos.x, 0.8f, b.Pos.y);
                v.boxes.Add(t);
            }
            for (int i = 0; i < sim.Map.Passages.Count; i++)
                ModelFactory.PassageModel(i / 2).ToObject("GizliGecit" + (i + 1), go.transform, pal).transform.position = new Vector3(sim.Map.Passages[i].x, 0f, sim.Map.Passages[i].y);
            v.trackModel = ModelFactory.TrackModel().ToObject("Iz", go.transform, pal);
            v.trackModel.SetActive(false);
            v.ring = ModelFactory.RingModel(new Color(1f, 0.45f, 0.3f)).ToObject("Halka", go.transform, pal).transform;
            v.ring.gameObject.SetActive(false);
            return v;
        }

        public void Pulse(Vector2 pos, float radius)
        {
            ring.position = new Vector3(pos.x, 0.35f, pos.y);
            ringSize = radius; ringTime = 0f;
        }

        /// <param name="hunterEyes">Ayak izleri sadece avcıya, tuzaklar sadece harflere görünür.</param>
        public void Refresh(float dt, bool hunterEyes, Vector3 camPos, Agent me = null)
        {
            while (smokes.Count < sim.Smokes.Count) smokes.Add(ModelFactory.SmokeModel().ToObject("Duman", transform, pal));
            for (int i = 0; i < smokes.Count; i++)
            {
                bool on = i < sim.Smokes.Count;
                if (smokes[i].activeSelf != on) smokes[i].SetActive(on);
                if (!on) continue;
                var s = sim.Smokes[i];
                float grow = Mathf.Clamp01((GameConfig.SmokeTime - s.Life) * 3f) * Mathf.Clamp01(s.Life);
                smokes[i].transform.position = new Vector3(s.Pos.x, 0f, s.Pos.y);
                smokes[i].transform.rotation = Quaternion.Euler(0f, Time.time * 14f, 0f);
                smokes[i].transform.localScale = Vector3.one * Mathf.Max(0.01f, grow);
            }
            while (pads.Count < sim.Pads.Count) pads.Add(ModelFactory.PadModel().ToObject("Ziplatici", transform, pal));
            for (int i = 0; i < pads.Count; i++) if (i < sim.Pads.Count) pads[i].transform.position = new Vector3(sim.Pads[i].x, 0.02f, sim.Pads[i].y);
            bool seeSnares = me == null || hunterEyes || me.Power == Power.TrapSense;
            while (snares.Count < sim.Snares.Count) snares.Add(ModelFactory.SnareModel().ToObject("Ag", transform, pal));
            for (int i = 0; i < snares.Count; i++)
            {
                bool on = i < sim.Snares.Count && seeSnares;
                if (snares[i].activeSelf != on) snares[i].SetActive(on);
                if (on) snares[i].transform.position = new Vector3(sim.Snares[i].x, 0.05f, sim.Snares[i].y);
            }
            while (parts.Count < sim.Parts.Count) parts.Add(ModelFactory.BatteryModel().ToObject("Pil", transform, pal));
            for (int i = 0; i < parts.Count; i++)
            {
                var c = sim.Parts[i];
                bool on = !c.Done && !sim.Tasks[c.Task].Done;
                if (parts[i].activeSelf != on) parts[i].SetActive(on);
                if (!on) continue;
                parts[i].transform.position = new Vector3(c.Pos.x, c.Carrier != null ? c.Carrier.Y + 2.15f : 0.35f + Mathf.Sin(Time.time * 3f + i) * 0.1f, c.Pos.y);
                parts[i].transform.rotation = Quaternion.Euler(0, Time.time * 90f, 0);
            }
            if (sim.Final && gate == null)
            {
                gate = ModelFactory.GateModel().ToObject("KacisKapisi", transform, pal);
                gate.transform.position = new Vector3(sim.Gate.x, 0, sim.Gate.y);
                gate.transform.rotation = Quaternion.Euler(0, Mathf.Abs(sim.Gate.x) > Mathf.Abs(sim.Gate.y) ? 90 : 0, 0);
            }
            float trackLife = me != null && me.Class == HunterClass.Tracker ? GameConfig.TrackerTrackLife : GameConfig.TrackLife;
            for (int i = 0; i < boxes.Count; i++)
            {
                bool on = sim.Boxes[i].Ready;
                if (boxes[i].gameObject.activeSelf != on) boxes[i].gameObject.SetActive(on);
                boxes[i].position = new Vector3(sim.Boxes[i].Pos.x, 0.8f + Mathf.Sin(Time.time * 2.4f + i) * 0.12f, sim.Boxes[i].Pos.y);
                boxes[i].rotation = Quaternion.Euler(18f, Time.time * 80f + i * 40f, 0f);
            }
            while (traps.Count < sim.Traps.Count) traps.Add(ModelFactory.TrapModel().ToObject("Tuzak", transform, pal));
            for (int i = 0; i < traps.Count; i++)
            {
                bool on = i < sim.Traps.Count && !hunterEyes;
                if (traps[i].activeSelf != on) traps[i].SetActive(on);
                if (on) traps[i].transform.position = new Vector3(sim.Traps[i].Pos.x, 0f, sim.Traps[i].Pos.y);
            }
            int want = hunterEyes ? Mathf.Min(sim.Tracks.Count, 90) : 0, skip = sim.Tracks.Count - want;
            while (tracks.Count < want) tracks.Add(Instantiate(trackModel, transform));
            for (int i = 0; i < tracks.Count; i++)
            {
                bool on = i < want && sim.Tracks[skip + i].Age < trackLife;
                if (tracks[i].activeSelf != on) tracks[i].SetActive(on);
                if (!on) continue;
                var t = sim.Tracks[skip + i];
                tracks[i].transform.position = new Vector3(t.Pos.x, 0.14f, t.Pos.y);
                tracks[i].transform.rotation = Quaternion.Euler(0, t.Yaw, 0);
                tracks[i].transform.localScale = Vector3.one * (1.25f * (1f - t.Age / trackLife * 0.75f));
            }
            foreach (var d in sim.Decoys) if (!decoys.ContainsKey(d)) decoys[d] = CharacterView.Create(d.Body, transform, pal);
            List<Decoy> gone = null;
            foreach (var kv in decoys)
            {
                if (sim.Decoys.Contains(kv.Key)) kv.Value.Refresh(dt, true, camPos);
                else (gone ?? (gone = new List<Decoy>())).Add(kv.Key);
            }
            if (gone != null) foreach (var d in gone) { Destroy(decoys[d].gameObject); decoys.Remove(d); }

            ringTime += dt;
            bool show = ringTime < 0.9f;
            if (ring.gameObject.activeSelf != show) ring.gameObject.SetActive(show);
            if (show) { float s = ringSize * Mathf.Sqrt(ringTime / 0.9f); ring.localScale = new Vector3(s, 1f, s); }
        }
    }
}
