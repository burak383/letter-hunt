namespace LetterHunt
{
    /// <summary>Oyunun bütün denge ayarları burada. Bir şeyi değiştirmek istersen önce buraya bak.</summary>
    public static class GameConfig
    {
        // Maç
        public const int LetterCount = 10;
        public const int HunterCount = 2;
        public const float MatchTime = 480f;      // 8 dakika
        public const float HeadStart = 30f;       // avcılar bu süre boyunca bekler

        /// <summary>Tek kişilik maçta avcı çıkma ihtimali (0.5 = yarı yarıya).</summary>
        public const float HunterChance = 0.5f;

        // Hareket (metre / saniye)
        public const float LetterWalk = 4.6f, LetterSprint = 7.0f;
        public const float HunterWalk = 4.7f, HunterSprint = 7.08f;
        public const float LetterStamina = 4.5f, HunterStamina = 4.0f; // saniye
        public const float StaminaRegen = 0.55f;  // saniyede geri dolan
        public const float JumpSpeed = 6.8f, Gravity = 18f;
        public const float AgentRadius = 0.45f;

        // Yakalama ve kurtarma
        public const float CatchRange = 1.8f, CatchCooldown = 1.3f;
        public const float CatchStun = 3f;        // avcı harfi hapse gönderirken bu kadar durur
        public const float RescueTime = 4.6f, RescueRange = 5.2f, RescueImmunity = 6f;
        public static readonly float[] MapRescueFactor = { 1f, 0.86f, 0.93f, 0.93f }; // orman, şehir, fabrika, park: harita dengesini eşitler

        // Görevler: her biri belli bir anda açılır
        public const int TaskCount = 5;
        public const float TaskWork = 48f;        // tek kişinin harcayacağı saniye
        public const int TaskMaxWorkers = 2;      // aynı anda en fazla kaç kişi hızlandırır
        public const float TaskRange = 2.6f;
        public static readonly float[] TaskOpenAt = { 30f, 105f, 180f, 255f, 330f };

        // Bulmaca
        public const int MinLettersToGuess = 3;   // tahmin için hapiste en az kaç harf olmalı
        public const float WrongGuessLock = 20f;

        // Yetenekler
        public const float InvisibleTime = 4f, InvisibleCooldown = 40f;
        public const float RadarTime = 4f, RadarCooldown = 28f, RadarRange = 26f;

        public const float ScanRadius = 11f, ScanReveal = 4f, ScanCooldown = 34f;   // avcının alan taraması

        public const float HunterBoostTime = 2.5f, HunterBoost = 1.4f, HunterBoostCooldown = 32f; // avcının hızlanması

        public const float HazardSlow = 0.55f; // fabrikadaki asit birikintisi

        // Güçlendirmeler (haritadaki kutular)
        public const float ItemRespawn = 45f, ItemRange = 1.3f;
        public const float SpeedTime = 5f, SpeedBoost = 1.3f;
        public const float TrapSlowTime = 3.5f, TrapSlow = 0.4f, TrapRange = 1.1f;
        public const float DecoyTime = 12f;
        // Gizli geçit: yalnızca harfler kullanır
        public const float PassageRange = 1.5f, PassageCooldown = 50f;
        // Koşan harflerin izi; yalnızca avcılar görür
        public const float TrackLife = 9f, TrackStep = 1.15f;

        // Yeni eşyalar
        public const float SmokeTime = 7f, SmokeRadius = 3.4f, ShieldTime = 10f, OrbRange = 9f, PadJump = 11f;
        // Eğilerek yürüme, yan yana dinlenme, sesli harflerin ortak gücü
        public const float SneakSpeed = 2.6f, PairRange = 4f, PairRegen = 1.3f, VowelBonus = 0.25f;
        // Hapisten kendi başına kurtulma (maçta bir kez)
        public const float SelfFreeStep = 0.045f, SelfFreeDecay = 0.07f;
        // Avcı: sabotaj, birlikte tarama, yakalayınca hızlanma, ipucu satın alma
        public const float SabotageRate = 0.02f, TeamScan = 1.25f, CatchRefund = 4f, SenseRange = 5f;
        public const int HintCost = 100;

        // Son dakika modu
        public const float FinalTime = 60f, FinalHunterSpeed = 1.05f, GateRange = 2.2f, GateTime = 3.5f;
        public const int EscapesToWin = 3;

        // Avcı sınıfları
        public const float RunnerBoostFactor = 0.65f, RunnerStamina = 1.5f, TrackerRadarFactor = 0.6f, TrackerScanFactor = 1.3f, TrackerTrackLife = 18f;
        public const float SnareCooldown = 16f, SnareRoot = 2.2f, SnareRange = 1.1f;
        public const int MaxSnares = 3;

        // Harf güçleri
        public const float PowerJump = 1.29f, PowerWork = 1.35f, PowerRescue = 1.4f, PowerStamina = 2f, PowerSpeed = 1.06f, PowerInvisible = 2.5f;

        // Görev mini oyunları: kazanılan her tur ilerlemeyi iter
        public const float RoundBonus = 0.2f, RoundCooldown = 4f, PartBonus = 0.25f;
        public const int PartCount = 3;

        // Zorluk (kolay, orta, zor): insanın karşısındaki botların hızı ve görüşü
        public static readonly float[] SkillSpeed = { 0.92f, 1f, 1.02f }, SkillVision = { 0.7f, 1f, 1.12f };

        // Takım puanı
        public const int ScoreEscape = 80;
        public const int ScoreTask = 100, ScoreRescue = 60, ScoreTrick = 25, ScoreCatch = 50, ScoreWord = 300;

        // Botların görüşü
        public const float BotVision = 18f, BotHearing = 4f, HiddenSpot = 1.9f;
    }
}
