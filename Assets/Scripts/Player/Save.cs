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
        public bool tutorialDone;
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

        static void Load()
        {
            data = new SaveData();
            var json = PlayerPrefs.GetString(Key, "");
            if (json.Length > 0) { try { JsonUtility.FromJsonOverwrite(json, data); } catch (Exception) { data = new SaveData(); } }
            else if (Application.isMobilePlatform) data.quality = 1;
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
