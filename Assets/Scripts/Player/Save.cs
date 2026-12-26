using System;
using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    [Serializable]
    public class SaveData
    {
        public int xp, hat, outfit, matches, wins;
        public int music = 6, sfx = 8, look = 5, quality = 2, skill = 1, hunterClass = -1, map = -1;
        public bool tutorialDone, turkish, noShake, showFps;
        public int mode, rolePref, camDistance = 6, shoulder = 1;       // rolePref 0: rastgele, 1: harf, 2: avcı
        public int catches, rescues, escapes, solves, tricks, hunterWins, letterWins;
        public List<int> modesPlayed = new List<int>();
        public int[] mastery = new int[ModelLetters.Count];             // harf başına toplam XP
        public int badges;                                              // kazanılan başarımlar (bit)
        public string questDay = "";
        public int[] questIds = { 0, 1, 2 }, questProgress = { 0, 0, 0 };
        public bool[] questPaid = { false, false, false };
        public List<string> words = new List<string>();
        public List<int> wordCounts = new List<int>();
    }

    public enum QuestType { Rescue, Rounds, Trick, Catch, Win, Play, Solve, Escape, Items }

    public class Quest
    {
        public QuestType Type; public string Text; public int Target, Xp;
        public Quest(QuestType t, string text, int target, int xp) { Type = t; Text = text; Target = target; Xp = xp; }
    }

    public class Badge { public string Name, Text; public Func<SaveData, int> Now; public int Target; public Badge(string n, string t, int target, Func<SaveData, int> now) { Name = n; Text = t; Target = target; Now = now; } }

    /// <summary>Oyuncunun kalıcı ilerlemesi (cihazda saklanır). Online'a geçince PlayFab'e taşınacak tek yer burası.</summary>
    public static class Save
    {
        const string Key = "LETTER_HUNT_KAYIT";
        static SaveData data;
        public static SaveData Data { get { if (data == null) Load(); return data; } }

        public static readonly Quest[] Quests =
        {
            new Quest(QuestType.Rescue, "3 arkadaşını kurtar", 3, 120), new Quest(QuestType.Play, "3 maç tamamla", 3, 100), new Quest(QuestType.Items, "5 eşya kullan", 5, 90),
            new Quest(QuestType.Rounds, "6 mini oyun turu kazan", 6, 130), new Quest(QuestType.Trick, "Avcıları 2 kez kandır (tuzak / sahte harf)", 2, 130), new Quest(QuestType.Catch, "6 harf yakala", 6, 120),
            new Quest(QuestType.Win, "2 maç kazan", 2, 150), new Quest(QuestType.Solve, "Gizli kelimeyi 1 kez çöz", 1, 140), new Quest(QuestType.Escape, "Son dakikada kapıdan 1 kez kaç", 1, 140)
        };

        public static readonly Badge[] Badges =
        {
            new Badge("İlk Adım", "1 maç bitir", 1, d => d.matches), new Badge("Müdavim", "25 maç bitir", 25, d => d.matches),
            new Badge("Usta Avcı", "50 harf yakala", 50, d => d.catches), new Badge("Kahraman", "25 arkadaşını kurtar", 25, d => d.rescues),
            new Badge("Kaçak", "Kapıdan 10 kez kaç", 10, d => d.escapes), new Badge("Kelime Kurdu", "10 kelimeyi çöz", 10, d => d.solves),
            new Badge("Hilebaz", "Avcıları 20 kez kandır", 20, d => d.tricks), new Badge("Sözlük", "40 farklı kelime öğren", 40, d => d.words.Count),
            new Badge("İki Yüzlü", "Her iki takımla da 5 maç kazan", 5, d => Mathf.Min(d.hunterWins, d.letterWins)), new Badge("Kaşif", "7 modun hepsini oyna", 7, d => d.modesPlayed.Count),
            new Badge("Yıldız", "10. seviyeye ulaş", 10, d => { int l, i, n; LevelOf(d.xp, out l, out i, out n); return l; }), new Badge("Alfabe", "10 farklı harfle oyna", 10, d => { int n = 0; foreach (int m in d.mastery) if (m > 0) n++; return n; })
        };

        /// <summary>Yeni kazanılan başarımların adı; yoksa null.</summary>
        public static string CheckBadges()
        {
            string s = null;
            for (int i = 0; i < Badges.Length; i++)
            {
                if ((Data.badges & (1 << i)) != 0 || Badges[i].Now(Data) < Badges[i].Target) continue;
                Data.badges |= 1 << i; Data.xp += 100;
                s = (s == null ? "" : s + ", ") + Badges[i].Name;
            }
            return s;
        }

        /// <summary>Harf ustalığı: her 200 XP bir seviye.</summary>
        public static int MasteryLevel(int i) { return 1 + Data.mastery[i] / 200; }

        static void Load()
        {
            data = new SaveData();
            var json = PlayerPrefs.GetString(Key, "");
            if (json.Length > 0) { try { JsonUtility.FromJsonOverwrite(json, data); } catch (Exception) { data = new SaveData(); } }
            else if (Application.isMobilePlatform) data.quality = 1;
            if (data.mastery == null || data.mastery.Length < ModelLetters.Count) Array.Resize(ref data.mastery, ModelLetters.Count);
            Today();
        }

        public static void Write() { PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data)); PlayerPrefs.Save(); }

        /// <summary>Gün değiştiyse üç yeni görev seçer.</summary>
        public static void Today()
        {
            string day = DateTime.Now.ToString("yyyyMMdd");
            if (data.questDay == day) return;
            data.questDay = day;
            data.questIds = PickQuests(int.Parse(day));
            data.questProgress = new int[3];
            data.questPaid = new bool[3];
        }

        public static int[] PickQuests(int seed)
        {
            var rng = new System.Random(seed);
            var all = new List<int>();
            for (int i = 0; i < Quests.Length; i++) all.Add(i);
            var pick = new int[3];
            for (int i = 0; i < 3; i++) { int j = rng.Next(all.Count); pick[i] = all[j]; all.RemoveAt(j); }
            return pick;
        }

        /// <summary>Görev ilerletir; tamamlanan olursa ekranda gösterilecek yazıyı döndürür.</summary>
        public static string Progress(QuestType type, int amount = 1)
        {
            string done = null;
            for (int i = 0; i < 3; i++)
            {
                var q = Quests[Data.questIds[i]];
                if (q.Type != type || Data.questPaid[i]) continue;
                Data.questProgress[i] = Mathf.Min(q.Target, Data.questProgress[i] + amount);
                if (Data.questProgress[i] < q.Target) continue;
                Data.questPaid[i] = true;
                Data.xp += q.Xp;
                done = "Günlük görev tamam: " + q.Text + "  +" + q.Xp + " XP";
            }
            return done;
        }

        // Seviye: her seviye bir öncekinden 50 XP daha fazla ister
        public static int NeedFor(int level) { return 150 + (level - 1) * 50; }

        public static void LevelOf(int xp, out int level, out int into, out int need)
        {
            level = 1; into = xp;
            while (into >= NeedFor(level)) { into -= NeedFor(level); level++; }
            need = NeedFor(level);
        }

        public static int Level { get { int l, i, n; LevelOf(Data.xp, out l, out i, out n); return l; } }

        public static void LearnWord(string w)
        {
            int i = Data.words.IndexOf(w);
            if (i < 0) { Data.words.Add(w); Data.wordCounts.Add(1); } else Data.wordCounts[i]++;
        }
    }
}
