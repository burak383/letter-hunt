using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Arkadaşların yokken boş koltukları dolduran yapay zekâ.</summary>
    public class BotBrain
    {
        readonly MatchSim sim;
        readonly Agent me;
        readonly List<Vector2> path = new List<Vector2>();
        readonly bool worker;      // görevlere koşan mı, saklanan mı
        readonly float courage;    // kurtarmaya gitme isteği
        Vector2 goal;
        bool hasGoal;
        int step;
        float repath, think, fear, wait, stuck, jumpWait;
        Vector2 lastPos;
        // avcı hafızası
        Agent prey;
        Vector2 lastTrack;
        float trackWait;
        Vector2 lastSeen;
        float memory;

        public BotBrain(MatchSim sim, Agent me)
        {
            this.sim = sim; this.me = me;
            worker = me.Id % 2 == 0;
            courage = Rnd(0.2f, 1f);
            think = Rnd(0f, 0.3f);
            wait = Rnd(0f, 2f);
        }

        float Rnd(float a, float b) { return a + (float)sim.Rng.NextDouble() * (b - a); }

        public void Think(float dt)
        {
            me.Input = default(PlayerInput);
            if (me.Out) { hasGoal = false; fear = 0f; return; }
            if (sim.Rng.NextDouble() < 0.0006) me.Input.Emote = 1 + sim.Rng.Next(3);
            think -= dt; repath -= dt; wait -= dt; fear -= dt; memory -= dt; jumpWait -= dt; trackWait -= dt;
            if (me.Role == Role.Hunter) Hunter(); else Letter();
            Follow(dt);
        }

        void GoTo(Vector2 p)
        {
            if (hasGoal && (goal - p).magnitude < 0.8f && repath > 0f) return;
            goal = p; repath = 0.6f; step = 0;
            hasGoal = sim.Nav.FindPath(me.Pos, p, path);
        }

        void Follow(float dt)
        {
            if (!hasGoal || step >= path.Count) { hasGoal = false; return; }
            // Düz gidilebilen en uzak noktaya yönel (köşeleri yumuşatır)
            for (int i = Mathf.Min(path.Count - 1, step + 7); i > step; i--)
                if (!sim.Map.Blocked(me.Pos, path[i], GameConfig.AgentRadius + 0.05f, 0f)) { step = i; break; }
            var d = path[step] - me.Pos;
            if (d.magnitude < 0.45f) { step++; if (step >= path.Count) { hasGoal = false; return; } d = path[step] - me.Pos; }
            me.Input.Move = d.normalized;

            stuck = (me.Pos - lastPos).magnitude < 1.0f * dt ? stuck + dt : 0f;
            lastPos = me.Pos;
            if (stuck > 0.5f)
            {
                stuck = 0f; repath = 0f; hasGoal = false;
                if (jumpWait <= 0f) { me.Input.Jump = true; jumpWait = 1f; }
            }
        }

        // ---------------------------------------------------------------- HARF
        void Letter()
        {
            Agent threat = null; float td = 1e9f;
            if (sim.Phase == Phase.Hunt)
                foreach (var h in sim.Agents)
                {
                    if (h.Role != Role.Hunter) continue;
                    float d = (h.Pos - me.Pos).magnitude;
                    if (d < td && (d < 6f || d < 17f && !sim.Map.Blocked(me.Pos, h.Pos, 0f, 1.4f))) { td = d; threat = h; }
                }

            // Avcı hızlandığında bot harf aynı anda karşılık vermez: koşmuyorsa koşmaya başlamaz, HIZ eşyasını da açmaz.
            // Böylece hızlanma avcıya gerçek bir avantaj sağlar.
            bool rushed = false;
            foreach (var h in sim.Agents) if (h.Role == Role.Hunter && h.SpeedLeft > 0f && (h.Pos - me.Pos).magnitude < 16f) rushed = true;

            // Eşya: tehlikedeyken işe yarayanı kullan
            if (threat != null && td < 9f && !(rushed && me.Item == Item.Speed) && me.Item != Item.None && !me.Hidden && !(me.Item == Item.Energy && me.Stamina > 1f)) me.Input.Second = true;

            // Çalıda gizliysen, avcı burnunun dibine gelene kadar kıpırdama
            if (threat != null && me.Hidden && td > 3.2f) return;
            if (threat != null && (td < 11f || fear > 0f))
            {
                if (fear <= 0f || think <= 0f) { PickEscape(); think = Rnd(0.5f, 0.9f); }
                if (fear <= 0f && sim.Rng.NextDouble() < 0.3) me.Input.Emote = 5; // "Avcı burada!"
                fear = 2.5f;
                me.Input.Sprint = td < 9f && me.Stamina > 0.2f && (!rushed || me.Sprinting);
                if (td > 2.5f && me.PassageCooldown <= 0f)
                    foreach (var p in sim.Map.Passages) if ((p - me.Pos).magnitude < GameConfig.PassageRange) { me.Input.Use = true; hasGoal = false; }
                if (td < 4.5f && me.AbilityCooldown <= 0f) me.Input.Ability = true;
                return;
            }
            // Son dakika: kapı açıksa kaçmaya çalış
            if (sim.Final && threat == null && fear <= 1.5f)
            {
                float gd = (sim.Gate - me.Pos).magnitude;
                if (gd < GameConfig.GateRange - 0.6f) hasGoal = false; else { GoTo(sim.Gate); me.Input.Sprint = me.Stamina > 1.5f; }
                return;
            }
            if (me.Part >= 0) { GoTo(sim.Tasks[sim.Parts[me.Part].Task].Pos + new Vector2(0f, 1.2f)); return; }
            if (fear > 0f) { me.Input.Sprint = me.Stamina > 2f && (!rushed || me.Sprinting); if (!hasGoal) HideNearby(); return; }

            // Kurtarma: hapishane boşsa ve cesaretin varsa
            float hunterAtJail = 1e9f;
            foreach (var h in sim.Agents) if (h.Role == Role.Hunter) hunterAtJail = Mathf.Min(hunterAtJail, (h.Pos - sim.Map.Jail).magnitude);
            float myJail = (me.Pos - sim.Map.Jail).magnitude;
            bool brave = sim.Prisoners.Count * courage > 1.5f;
            if (brave && hunterAtJail > (myJail < 7f ? 9f : 16f))
            {
                if (myJail < GameConfig.RescueRange - 0.4f) { hasGoal = false; me.Input.Use = true; }
                else GoTo(sim.Map.Jail + (me.Pos - sim.Map.Jail).normalized * (GameConfig.RescueRange - 1f));
                return;
            }

            if (worker)
            {
                TaskStation best = null; float bd = 1e9f;
                foreach (var t in sim.Tasks)
                    if (t.Open && !t.Done)
                    {
                        float d = (t.Pos - me.Pos).magnitude;
                        bool mine = d < GameConfig.TaskRange;
                        if (!mine && t.Workers >= GameConfig.TaskMaxWorkers) continue;
                        if (d < bd) { bd = d; best = t; }
                    }
                if (best != null)
                {
                    if (bd < GameConfig.TaskRange - 0.4f) { hasGoal = false; me.Input.Use = true; }
                    else GoTo(best.Pos + (me.Pos - best.Pos).normalized * 1.6f);
                    return;
                }
            }
            if (me.Item == Item.None && !me.Hidden && !hasGoal)
                foreach (var b in sim.Boxes) if (b.Ready && (b.Pos - me.Pos).magnitude < 15f) { GoTo(b.Pos); return; }
            if (!hasGoal && wait <= 0f) { HideNearby(); wait = Rnd(18f, 45f); }
        }

        void PickEscape()
        {
            // Yakında, avcıdan önce varabileceğin bir gizli geçit varsa oraya kaç
            if (me.PassageCooldown <= 0f)
                foreach (var g in sim.Map.Passages)
                {
                    float mine = (g - me.Pos).magnitude, his = 1e9f;
                    foreach (var h in sim.Agents) if (h.Role == Role.Hunter) his = Mathf.Min(his, (h.Pos - g).magnitude);
                    if (mine < 13f && mine + 2f < his) { repath = 0f; GoTo(g); return; }
                }
            Vector2 best = me.Pos; float bs = -1e9f;
            for (int i = 0; i < 14; i++)
            {
                float a = Rnd(0f, Mathf.PI * 2f), r = Rnd(9f, 20f);
                var p = me.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                float lim = ForestLayout.Half - 1.5f;
                if (Mathf.Abs(p.x) > lim || Mathf.Abs(p.y) > lim || !sim.Nav.Walkable(p)) continue;
                float s = 0f;
                foreach (var h in sim.Agents)
                {
                    if (h.Role != Role.Hunter) continue;
                    var away = me.Pos - h.Pos;
                    float w = 1f / (3f + away.magnitude);
                    s += w * (p - h.Pos).magnitude * 2f;
                    s += w * 14f * Vector2.Dot((p - me.Pos).normalized, away.normalized); // avcının üstüne koşma
                    if (sim.Map.Blocked(p, h.Pos, 0f, 1.4f)) s += w * 8f;                 // görüşü kesen yer iyidir
                }
                if (s > bs) { bs = s; best = p; }
            }
            repath = 0f; GoTo(best);
        }

        void HideNearby()
        {
            Vector2 best = me.Pos; float bs = 1e9f;
            foreach (var b in sim.Map.Bushes)
            {
                float s = (b.Pos - me.Pos).magnitude + Rnd(0f, 22f);
                if ((b.Pos - me.Pos).magnitude < 1f) s += 15f;
                foreach (var h in sim.Agents) if (h.Role == Role.Hunter) s += Mathf.Max(0f, 16f - (h.Pos - b.Pos).magnitude) * 2f;
                foreach (var l in sim.Agents) if (l != me && l.Role == Role.Letter && !l.Out && (l.Pos - b.Pos).magnitude < 2f) s += 14f;
                if (s < bs) { bs = s; best = b.Pos; }
            }
            repath = 0f; GoTo(best);
        }

        // ---------------------------------------------------------------- AVCI
        void Hunter()
        {
            if (sim.Phase != Phase.Hunt) return;
            if (think <= 0f)
            {
                think = Rnd(0.2f, 0.4f);
                Agent best = null; float bd = 1e9f;
                foreach (var l in sim.Agents)
                {
                    if (l.Role != Role.Letter || l.Out || l.Immune > 1f || !sim.CanSee(me, l, GameConfig.BotVision)) continue;
                    float d = (l.Pos - me.Pos).magnitude;
                    if (l == prey) d -= 3f; // sürekli hedef değiştirme
                    foreach (var h in sim.Agents) if (h != me && h.Role == Role.Hunter && (h.Pos - l.Pos).magnitude < d) d += 5f;
                    if (d < bd) { bd = d; best = l; }
                }
                if (best != null) { prey = best; memory = 3.5f; lastSeen = best.Pos + best.Vel * 0.35f; }
                else if (memory <= 0f) prey = null;
            }
            if (prey != null && prey.Out) { prey = null; memory = 0f; hasGoal = false; }

            if (prey != null)
            {
                bool visible = sim.CanSee(me, prey, GameConfig.BotVision);
                float d = (prey.Pos - me.Pos).magnitude;
                if (visible && d < GameConfig.CatchRange - 0.25f && !sim.Map.Blocked(me.Pos, prey.Pos, 0f, 1f))
                {
                    hasGoal = false;
                    me.Input.Move = (prey.Pos - me.Pos).normalized;
                    me.Input.Catch = me.CatchCooldown <= 0f;
                    return;
                }
                if (visible) lastSeen = prey.Pos + prey.Vel * 0.25f;
                if (repath <= 0.3f) { repath = 0f; GoTo(lastSeen); }
                me.Input.Sprint = d < 13f && me.Stamina > 0.3f;
                if (visible && d > 3f && d < 9f && me.BoostCooldown <= 0f && me.SlowLeft <= 0f && sim.Rng.NextDouble() < 0.03) me.Input.Boost = true;
                if (!visible && (me.Pos - lastSeen).magnitude < 1.5f) { prey = null; memory = 0f; }
                return;
            }

            // Kafes alarmı: kurtarma başladıysa hapishaneye koş
            if (sim.RescueProgress > 0.12f && (me.Pos - sim.Map.Jail).magnitude < 30f)
            {
                GoTo(sim.Map.Jail + (me.Pos - sim.Map.Jail).normalized * 4f);
                me.Input.Sprint = me.Stamina > 0.3f;
                return;
            }
            // Sahte harfe kanabilir
            foreach (var d in sim.Decoys)
            {
                float m = (d.Body.Pos - me.Pos).magnitude;
                if (m > 14f || !sim.CanSee(me, d.Body, 14f)) continue;
                if (m < GameConfig.CatchRange - 0.3f) { hasGoal = false; me.Input.Move = (d.Body.Pos - me.Pos).normalized; me.Input.Catch = me.CatchCooldown <= 0f; return; }
                if (repath <= 0.2f) { repath = 0f; GoTo(d.Body.Pos); }
                return;
            }
            // Taze ayak izini sür
            if (trackWait <= 0f && sim.Tracks.Count > 0)
            {
                float fresh = me.Class == HunterClass.Tracker ? 11f : 5f; int pick = -1;
                for (int i = 0; i < sim.Tracks.Count; i++)
                    if (sim.Tracks[i].Age < fresh && (sim.Tracks[i].Pos - me.Pos).magnitude < 9f && (sim.Tracks[i].Pos - lastTrack).magnitude > 1f) { fresh = sim.Tracks[i].Age; pick = i; }
                trackWait = 0.7f;
                if (pick >= 0) { lastTrack = sim.Tracks[pick].Pos; repath = 0f; GoTo(lastTrack); return; }
            }
            // Tuzakçı: görev, kafes ve çalı yakınına ağ kurar
            if (me.Class == HunterClass.Trapper && me.AbilityCooldown <= 0f && sim.Rng.NextDouble() < 0.02)
            {
                bool spot = (me.Pos - sim.Map.Jail).magnitude < 7f || sim.Final && (me.Pos - sim.Gate).magnitude < 6f;
                foreach (var t in sim.Tasks) if (t.Open && !t.Done && (t.Pos - me.Pos).magnitude < 5f) spot = true;
                if (spot) me.Input.Ability = true;
            }
            if (me.ScanCooldown <= 0f && sim.Rng.NextDouble() < 0.004) me.Input.Second = true;
            if (me.Class != HunterClass.Trapper && me.AbilityCooldown <= 0f && sim.Rng.NextDouble() < 0.02)
            {
                me.Input.Ability = true;
                Agent near = null; float nd = GameConfig.RadarRange;
                foreach (var l in sim.Agents)
                    if (l.Role == Role.Letter && !l.Out && (l.Pos - me.Pos).magnitude < nd) { nd = (l.Pos - me.Pos).magnitude; near = l; }
                if (near != null) { repath = 0f; GoTo(near.Pos); return; }
            }

            if (hasGoal) return;
            // Devriye: açık görev, hapishane ya da rastgele bir çalı
            double roll = sim.Rng.NextDouble();
            if (sim.Final && roll < 0.6) { GoTo(sim.Gate + new Vector2(Rnd(-4f, 4f), Rnd(-4f, 4f))); return; }
            if (roll < 0.4)
                foreach (var t in sim.Tasks) if (t.Open && !t.Done) { GoTo(t.Pos + new Vector2(Rnd(-2f, 2f), Rnd(-2f, 2f))); return; }
            if (roll < 0.55 && sim.Prisoners.Count > 1) { GoTo(sim.Map.Jail + new Vector2(Rnd(-6f, 6f), 5f)); return; }
            GoTo(sim.Map.Bushes[sim.Rng.Next(sim.Map.Bushes.Count)].Pos);
        }
    }
}
