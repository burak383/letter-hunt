using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LetterHunt
{
    /// <summary>Menüdeki kostüm, günlük görev, kelime defteri ve ayar panelleri.</summary>
    public class MenuPanels : MonoBehaviour
    {
        public Action OnSettings, OnWardrobe, OnClosed;
        public bool WardrobeOpen { get { return wardrobe.gameObject.activeSelf; } }
        public bool AnyOpen { get { return wardrobe.gameObject.activeSelf || quests.gameObject.activeSelf || words.gameObject.activeSelf || settings.gameObject.activeSelf || badges.gameObject.activeSelf; } }

        static readonly Vector2 Mid = Vector2.one * 0.5f, Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f);
        static readonly Color Back = new Color(0.09f, 0.08f, 0.16f, 0.96f);
        RectTransform root, wardrobe, quests, words, settings, badges;
        Text badgeText, masteryText, hatText, outfitText, wordText, wordPage, wordTitle;
        readonly Text[] questText = new Text[3];
        readonly Image[] questFill = new Image[3];
        readonly List<Action> refresh = new List<Action>();
        int page;

        RectTransform Panel(string name, string title, Vector2 pos, Vector2 size, out Transform body)
        {
            var s = Ui.Fill(Ui.Node(name, root, Mid, Mid, Vector2.zero, Vector2.zero));
            var p = Ui.Box("Pano", s, Mid, Mid, pos, size, Back);
            p.raycastTarget = true;
            Ui.Label(p.transform, Top, Top, new Vector2(0, -26), new Vector2(size.x - 40, 70), title, 52, Ui.Accent);
            Ui.Button(p.transform, Bottom, new Vector2(0, 62), new Vector2(280, 82), "KAPAT", 36, Ui.Dim, Close);
            s.gameObject.SetActive(false);
            body = p.transform;
            return s;
        }

        public void Build(RectTransform parent)
        {
            root = Ui.Fill(Ui.Node("Paneller", parent, Mid, Mid, Vector2.zero, Vector2.zero));
            Transform b;

            wardrobe = Panel("Kostum", "KOSTÜMLER", new Vector2(520, 0), new Vector2(740, 640), out b);
            hatText = Chooser(b, 95, "HARF ŞAPKASI", d => { Save.Data.hat = Step(Save.Data.hat, d, ModelFactory.HatNames.Length); Wear(); });
            outfitText = Chooser(b, -75, "AVCI KIYAFETİ", d => { Save.Data.outfit = Step(Save.Data.outfit, d, ModelFactory.OutfitNames.Length); Wear(); });
            Ui.Label(b, Bottom, Bottom, new Vector2(0, 116), new Vector2(680, 40), "Kilitli olanlar seviye atladıkça açılır", 25, Ui.Soft, TextAnchor.MiddleCenter, false);

            quests = Panel("Gorev", "GÜNLÜK GÖREVLER", Vector2.zero, new Vector2(1050, 640), out b);
            for (int i = 0; i < 3; i++)
            {
                var row = Ui.Box("Satir", b, Top, Top, new Vector2(0, -125 - i * 125), new Vector2(960, 108), Ui.Dim);
                questText[i] = Ui.Label(row.transform, Mid, Mid, new Vector2(0, 16), new Vector2(910, 60), "", 32, Color.white, TextAnchor.MiddleLeft);
                var bar = Ui.Box("Cubuk", row.transform, Bottom, Bottom, new Vector2(0, 14), new Vector2(910, 18), new Color(0, 0, 0, 0.4f));
                questFill[i] = Ui.Box("Dolgu", bar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 18), Ui.Green, false);
            }

            words = Panel("Kelime", "KELİME DEFTERİ", Vector2.zero, new Vector2(1150, 860), out b);
            wordTitle = Ui.Label(b, Top, Top, new Vector2(0, -96), new Vector2(1050, 40), "", 28, Ui.Soft, TextAnchor.MiddleCenter, false);
            wordText = Ui.Label(b, Top, Top, new Vector2(0, -155), new Vector2(1000, 540), "", 34, Color.white, TextAnchor.UpperLeft, false);
            wordText.lineSpacing = 1.25f;
            Ui.Button(b, Bottom, new Vector2(-330, 62), new Vector2(220, 82), "<", 44, Ui.Blue, () => Page(-1));
            Ui.Button(b, Bottom, new Vector2(330, 62), new Vector2(220, 82), ">", 44, Ui.Blue, () => Page(1));

            settings = Panel("Ayar", "AYARLAR", Vector2.zero, new Vector2(1000, 940), out b);
            string[] quality = { "Düşük", "Orta", "Yüksek" }, skill = { "Kolay", "Orta", "Zor" };
            Row(b, 0, "Müzik", () => Save.Data.music.ToString(), d => Save.Data.music = Mathf.Clamp(Save.Data.music + d, 0, 10));
            Row(b, 1, "Efekt sesi", () => Save.Data.sfx.ToString(), d => Save.Data.sfx = Mathf.Clamp(Save.Data.sfx + d, 0, 10));
            Row(b, 2, "Kamera hassasiyeti", () => Save.Data.look.ToString(), d => Save.Data.look = Mathf.Clamp(Save.Data.look + d, 1, 10));
            Row(b, 3, "Bot zorluğu", () => skill[Save.Data.skill], d => Save.Data.skill = Mathf.Clamp(Save.Data.skill + d, 0, 2));
            Row(b, 4, "Grafik kalitesi", () => quality[Save.Data.quality], d => Save.Data.quality = Mathf.Clamp(Save.Data.quality + d, 0, 2));
            Row(b, 5, "Kamera uzaklığı", () => Save.Data.camDistance.ToString(), d => Save.Data.camDistance = Mathf.Clamp(Save.Data.camDistance + d, 1, 10));
            Row(b, 6, "Kamera omzu", () => Save.Data.shoulder > 0 ? "Sağ" : "Sol", d => Save.Data.shoulder = -Save.Data.shoulder);
            Row(b, 7, "Sarsıntı ve titreşim", () => Save.Data.noShake ? "Kapalı" : "Açık", d => Save.Data.noShake = !Save.Data.noShake);
            Row(b, 8, "FPS göstergesi", () => Save.Data.showFps ? "Açık" : "Kapalı", d => Save.Data.showFps = !Save.Data.showFps);

            badges = Panel("Basarim", "BAŞARIMLAR VE USTALIK", Vector2.zero, new Vector2(1500, 900), out b);
            badgeText = Ui.Label(b, Top, Top, new Vector2(-270, -120), new Vector2(860, 660), "", 27, Color.white, TextAnchor.UpperLeft, false);
            masteryText = Ui.Label(b, Top, Top, new Vector2(465, -120), new Vector2(500, 660), "", 27, Color.white, TextAnchor.UpperLeft, false);
            badgeText.lineSpacing = masteryText.lineSpacing = 1.35f;

            Ui.Label(settings.GetChild(0), Bottom, Bottom, new Vector2(0, 112), new Vector2(920, 36), "Zorluk ve grafik, bir sonraki maçta geçerli olur. Oyun takılırsa grafiği düşür.", 24, Ui.Soft, TextAnchor.MiddleCenter, false);
        }

        static int Step(int v, int d, int n) { return (v + d + n) % n; }

        void Wear() { Wardrobe(); if (OnWardrobe != null) OnWardrobe(); }

        Text Chooser(Transform b, float y, string label, Action<int> step)
        {
            Ui.Label(b, Mid, Mid, new Vector2(0, y + 72), new Vector2(660, 44), label, 30, Ui.Soft);
            Ui.Button(b, Mid, new Vector2(-280, y), new Vector2(100, 90), "<", 48, Ui.Blue, () => step(-1));
            Ui.Button(b, Mid, new Vector2(280, y), new Vector2(100, 90), ">", 48, Ui.Blue, () => step(1));
            return Ui.Label(b, Mid, Mid, new Vector2(0, y), new Vector2(430, 100), "", 36, Color.white);
        }

        void Row(Transform b, int i, string label, Func<string> value, Action<int> change)
        {
            float y = -108 - i * 76;
            Ui.Label(b, Top, Top, new Vector2(-220, y), new Vector2(460, 80), label, 36, Color.white, TextAnchor.MiddleLeft);
            var t = Ui.Label(b, Top, Top, new Vector2(250, y), new Vector2(190, 80), "", 36, Ui.Accent);
            Action show = () => t.text = value();
            Action<int> go = d => { change(d); show(); Save.Write(); if (OnSettings != null) OnSettings(); };
            Ui.Button(b, Top, new Vector2(110, y - 40), new Vector2(84, 66), "<", 40, Ui.Blue, () => go(-1));
            Ui.Button(b, Top, new Vector2(390, y - 40), new Vector2(84, 66), ">", 40, Ui.Blue, () => go(1));
            refresh.Add(show);
        }

        void Show(RectTransform t) { Close(); t.gameObject.SetActive(true); }

        public void Close()
        {
            // Kilitli bir kostüm seçili kaldıysa varsayılana dön
            if (ModelFactory.HatLevels[Save.Data.hat] > Save.Level) Save.Data.hat = 0;
            if (ModelFactory.OutfitLevels[Save.Data.outfit] > Save.Level) Save.Data.outfit = 0;
            bool any = AnyOpen;
            foreach (var p in new[] { wardrobe, quests, words, settings, badges }) p.gameObject.SetActive(false);
            Save.Write();
            if (any && OnClosed != null) OnClosed();
        }

        public void OpenWardrobe() { Show(wardrobe); Wear(); }
        public void OpenSettings() { Show(settings); foreach (var r in refresh) r(); }

        void Wardrobe()
        {
            int lv = Save.Level, h = Save.Data.hat, o = Save.Data.outfit;
            hatText.text = ModelFactory.HatNames[h] + (ModelFactory.HatLevels[h] > lv ? "\n<size=26><color=#FF8A80>Seviye " + ModelFactory.HatLevels[h] + " gerekli</color></size>" : "\n<size=26><color=#8BE04E>açık</color></size>");
            outfitText.text = ModelFactory.OutfitNames[o] + (ModelFactory.OutfitLevels[o] > lv ? "\n<size=26><color=#FF8A80>Seviye " + ModelFactory.OutfitLevels[o] + " gerekli</color></size>" : "\n<size=26><color=#8BE04E>açık</color></size>");
        }

        public void OpenQuests()
        {
            Save.Today();
            Show(quests);
            for (int i = 0; i < 3; i++)
            {
                var q = Save.Quests[Save.Data.questIds[i]];
                bool paid = Save.Data.questPaid[i];
                questText[i].text = q.Text + "   <color=" + (paid ? "#8BE04E>tamamlandı" : "#FFC93C>" + Save.Data.questProgress[i] + "/" + q.Target + "  ·  +" + q.Xp + " XP") + "</color>";
                questFill[i].rectTransform.sizeDelta = new Vector2(910f * Save.Data.questProgress[i] / q.Target, 18);
            }
        }

        public void OpenBadges()
        {
            Show(badges);
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < Save.Badges.Length; i++)
            {
                var x = Save.Badges[i]; bool got = (Save.Data.badges & (1 << i)) != 0;
                sb.Append(got ? "<color=#8BE04E><b>" : "<color=#9AA0AE><b>").Append(x.Name).Append("</b></color>   ").Append(x.Text).Append(got ? "" : "   <color=#FFC93C>" + Mathf.Min(x.Now(Save.Data), x.Target) + "/" + x.Target + "</color>").Append('\n');
            }
            badgeText.text = sb.ToString();
            var order = new List<int>();
            for (int i = 0; i < ModelLetters.Count; i++) if (Save.Data.mastery[i] > 0) order.Add(i);
            order.Sort((p, q) => Save.Data.mastery[q].CompareTo(Save.Data.mastery[p]));
            sb.Length = 0;
            sb.Append("<b><color=#FFC93C>HARF USTALIĞI</color></b>\n");
            for (int i = 0; i < order.Count && i < 11; i++) sb.Append("<b>").Append(ModelLetters.At(order[i])).Append("</b>   Seviye ").Append(Save.MasteryLevel(order[i])).Append("   <color=#9AA0AE>").Append(Save.Data.mastery[order[i]]).Append(" XP</color>\n");
            if (order.Count == 0) sb.Append("Harf olarak oynadıkça her harfin ustalığı burada artar.");
            masteryText.text = sb.ToString();
        }

        public void OpenWords() { page = 0; Show(words); Page(0); }

        void Page(int d)
        {
            const int per = 10;
            int n = Save.Data.words.Count, pages = Mathf.Max(1, Mathf.CeilToInt(n / (float)per));
            page = Mathf.Clamp(page + d, 0, pages - 1);
            wordTitle.text = n + " / " + (WordBank.Words.Count + WordBank.TurkishWords.Count) + " kelime öğrendin   ·   sayfa " + (page + 1) + "/" + pages;
            var sb = new System.Text.StringBuilder();
            for (int i = page * per; i < Mathf.Min(n, (page + 1) * per); i++)
                sb.Append("<b><color=#FFC93C>").Append(Save.Data.words[i]).Append("</color></b>   ").Append(WordBank.Meaning(Save.Data.words[i])).Append("   <size=24><color=#9AA0AE>").Append(Save.Data.wordCounts[i]).Append(" kez</color></size>\n");
            wordText.text = n == 0 ? "Henüz kelime yok. Her maçın sonunda gizli kelime, Türkçesiyle birlikte buraya eklenir." : sb.ToString();
        }
    }
}
