namespace LetterHunt
{
    public enum GameMode { Classic, Quick, Infection, Solo, Night, Hide, Crazy }

    /// <summary>Bir modun kuralları. Yeni mod eklemek için enum'a ad, Of'a ayar, Names ve About'a yazı eklemen yeterli.</summary>
    public class Rules
    {
        public GameMode Mode;
        public int LetterCount = GameConfig.LetterCount, HunterCount = GameConfig.HunterCount, TasksToWin = GameConfig.TaskCount;
        public int EscapesToWin = GameConfig.EscapesToWin, MinWord = 5, MaxWord = 6;
        public float MatchTime = GameConfig.MatchTime, HeadStart = GameConfig.HeadStart;
        public bool HasWord = true, HasTasks = true, HasGate = true, Infection;
        public float Gravity = 1f, Speed = 1f, HunterSpeed = 1f, Vision = 1f, HunterCooldown = 1f;
        /// <summary>Büyüdükçe görev ve kurtarma uzar, avcının yakalama beklemesi (Stun) kısalır; tek avcılı modları dengeler.</summary>
        public float TaskFactor = 1f, RescueFactor = 0.95f, StunFactor = 1f, InfectedSpeed = 1f;

        /// <summary>Kelime yoksa avcılar herkesi yakalayarak kazanır.</summary>
        public bool CatchAll { get { return !HasWord; } }

        public static readonly string[] Names = { "Klasik", "Hızlı Maç", "Bulaşma", "Tek Avcı", "Gece", "Saklambaç", "Çılgın" };
        public static readonly string[] About =
        {
            "10 harf, 2 avcı, 8 dakika",
            "6 harf, 1 avcı, 4 dakika",
            "Yakalanan harf avcıya dönüşür, son kalan harfler kazanır",
            "Hızlı ve güçlü tek avcıya karşı 10 harf",
            "Karanlıkta fener ışığıyla av",
            "Görev yok, kelime yok: süre bitene kadar saklan",
            "Düşük yer çekimi, dev ve minik karakterler"
        };

        public static Rules Of(GameMode m)
        {
            var r = new Rules { Mode = m };
            switch (m)
            {
                case GameMode.Quick: r.LetterCount = 6; r.HunterCount = 1; r.MatchTime = 240f; r.HeadStart = 20f; r.TasksToWin = 3; r.EscapesToWin = 2; r.MinWord = 4; r.MaxWord = 4; r.HunterSpeed = 1.1f; r.HunterCooldown = 0.55f; r.TaskFactor = 1.7f; r.RescueFactor = 2f; r.StunFactor = 0.5f; break;
                case GameMode.Infection: r.HunterCount = 1; r.MatchTime = 170f; r.HeadStart = 20f; r.HasWord = r.HasTasks = r.HasGate = false; r.Infection = true; r.InfectedSpeed = 0.9f; break;
                case GameMode.Solo: r.HunterCount = 1; r.HunterSpeed = 1.12f; r.HunterCooldown = 0.45f; r.TaskFactor = 1.8f; r.RescueFactor = 2f; r.StunFactor = 0.4f; break;
                case GameMode.Night: r.Vision = 0.72f; r.RescueFactor = 0.88f; break;
                case GameMode.Hide: r.RescueFactor = 1.55f; r.MatchTime = 270f; r.HeadStart = 25f; r.HasWord = r.HasTasks = r.HasGate = false; break;
                case GameMode.Crazy: r.Gravity = 0.45f; r.Speed = 1.15f; r.RescueFactor = 0.85f; break;
            }
            return r;
        }
    }
}
