using System;
using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Adım adım öğretici. Önce harf, sonra avcı olarak oynatır; botlar ve süre durur.</summary>
    public class Tutorial
    {
        class Step { public string Text; public Action Begin; public Func<bool> Done; public Func<Vector2?> Target; }

        readonly List<Step> steps = new List<Step>();
        readonly MatchSim sim;
        readonly Agent me;
        int index = -1;
        float hold, walked;
        Vector2 last;
        int counter;

        public bool Finished { get { return index >= steps.Count; } }
        public string Text { get { return Finished ? "" : "<color=#FFC93C>" + (index + 1) + "/" + steps.Count + "</color>  " + steps[index].Text; } }
        public Vector2? Target { get { return Finished || steps[index].Target == null ? null : steps[index].Target(); } }

        void Add(string text, Func<bool> done, Func<Vector2?> target = null, Action begin = null) { steps.Add(new Step { Text = text, Done = done, Target = target, Begin = begin }); }

        public Tutorial(MatchSim sim, Agent me, bool touch)
        {
            this.sim = sim; this.me = me; last = me.Pos;
            Func<string, string, string> key = (pc, mobile) => "<b>" + (touch ? mobile : pc) + "</b>";
            if (me.Role == Role.Letter)
            {
                Add("Sen " + me.Letter + " harfisin. " + key("WASD", "Sol taraf") + " ile yürü, " + key("fare", "sağ taraf") + " ile etrafına bak.", () => walked > 6f);
                Add(key("Shift", "KOŞ") + " ile koş. Yeşil çubuk nefesin; bitince yavaşlarsın.", () => hold > 1.2f);
                Add(key("Boşluk", "ZIPLA") + " ile zıpla.", () => !me.Grounded);
                Vector2 bush = Nearest(sim.Map.Bushes.ConvertAll(b => b.Pos), me.Pos);
                Add("Avcılardan saklan: işaretli <b>çalının içine</b> gir ve <b>kıpırdama</b>.", () => me.Hidden, () => bush);
                Add("Avcı seni gördüyse " + key("Q", "YETENEK") + " ile birkaç saniye <b>görünmez</b> ol.", () => me.Invisible, null, () => me.AbilityCooldown = 0f);
                Vector2 box = Nearest(sim.Map.ItemSpots, me.Pos);
                Add("Mavi kutulardan eşya çıkar. İşaretli <b>kutuya</b> dokun.", () => me.Item != Item.None, () => box);
                Add("Eşyanı " + key("R", "EŞYA") + " ile kullan.", () => me.Item == Item.None);
                Add("Harfler 5 görevi bitirirse kazanır. Işıklı <b>görev noktasına</b> git ve " + key("E'yi", "GÖREV'i") + " basılı tut.", () => sim.Tasks[counter].Progress > 0.9f || sim.Tasks[counter].Done, () => sim.Tasks[counter].Pos, () =>
                {
                    counter = sim.Tasks.FindIndex(t => t.Kind == TaskKind.Crystal);
                    sim.OpenTask(counter);
                    sim.Tasks[counter].Progress = 0.78f;
                });
                Add("Bir arkadaşın yakalandı! <b>Hapishaneye</b> git ve " + key("E'yi", "GÖREV'i") + " basılı tutarak onu kurtar.", () => sim.Prisoners.Count == 0, () => sim.Map.Jail, () => sim.PutInJail(sim.Agents[4]));
                Add("Harika! Son 60 saniyede bir <b>kaçış kapısı</b> da açılır. Şimdi avcı tarafını dene...", () => hold > 3.5f);
            }
            else
            {
                var prey = sim.Agents[0];
                Add("Artık avcısın. " + key("Q", "YETENEK") + " ile <b>radarı</b> aç, yakındaki harfler görünsün.", () => me.RadarOn, null, () => { prey.Pos = sim.Map.Resolve(me.Pos + new Vector2(0f, 11f), 0f); });
                Add(key("F", "HIZLAN") + " ile <b>hızlan</b>. Harfe yetişmenin en iyi yolu budur.", () => me.SpeedLeft > 0f);
                Add("İşaretli harfin dibine gir ve " + key("sol tık", "YAKALA") + " ile yakala.", () => prey.Caught, () => prey.Pos);
                Add("Yakalanan harfler bulmacaya düşer. " + key("Tab", "BULMACA") + " ile <b>bulmacayı</b> aç, <b>" + sim.Word + "</b> yaz ve ONAYLA. (Gerçek maçta kelimeyi ipucundan sen bulacaksın.)", () => sim.Phase == Phase.Over, null, () =>
                {
                    foreach (var a in sim.Agents) if (a.Role == Role.Letter && !a.Caught && sim.Word.IndexOf(a.Letter) >= 0) sim.PutInJail(a);
                });
            }
            Next();
        }

        static Vector2 Nearest(List<Vector2> list, Vector2 p)
        {
            Vector2 best = p; float bd = 1e9f;
            foreach (var v in list) if ((v - p).magnitude < bd) { bd = (v - p).magnitude; best = v; }
            return best;
        }

        void Next() { index++; hold = 0f; if (!Finished && steps[index].Begin != null) steps[index].Begin(); }

        /// <returns>Adım bu karede tamamlandıysa true.</returns>
        public bool Tick(float dt)
        {
            if (Finished) return false;
            walked += (me.Pos - last).magnitude; last = me.Pos;
            bool timed = me.Role == Role.Letter && (index == 1 ? me.Sprinting : index == steps.Count - 1);
            if (timed) hold += dt;
            if (!steps[index].Done()) return false;
            Next();
            return true;
        }
    }
}
