namespace LetterHunt
{
    public enum Power { None, Silent, Jump, TrapSense, FastWork, Rescuer, Marathon, Swift, Invisible, Lucky }

    /// <summary>Türkçe harfler, benzedikleri harfin gövdesini ve gücünü kullanır; işaretleri modele ayrıca eklenir.</summary>
    public static class ModelLetters
    {
        const string Marked = "ÇĞİÖŞÜ", Plain = "CGIOSU";
        public static char Base(char l) { int i = Marked.IndexOf(l); return i < 0 ? l : Plain[i]; }
        public static bool HasTopMark(char l) { return "ĞİÖÜ".IndexOf(l) >= 0; }
        /// <summary>0-31 arası sıra: kayıtta harf ustalığı için.</summary>
        public static int Index(char l) { int i = Marked.IndexOf(l); return i < 0 ? l - 'A' : 26 + i; }
        public static char At(int i) { return i < 26 ? (char)('A' + i) : Marked[i - 26]; }
        public const int Count = 32;
    }

    /// <summary>Her harfin kendine özgü, sürekli çalışan gücü.</summary>
    public static class LetterPowers
    {
        //                      ABCDEFGHIJKLMNOPQRSTUVWXYZ
        const string Codes = "MWSIMFIRIJJLMSLWFRSTJTWTLF";

        public static Power Of(char letter)
        {
            switch (Codes[ModelLetters.Base(letter) - 'A'])
            {
                case 'S': return Power.Silent;
                case 'J': return Power.Jump;
                case 'T': return Power.TrapSense;
                case 'W': return Power.FastWork;
                case 'R': return Power.Rescuer;
                case 'M': return Power.Marathon;
                case 'F': return Power.Swift;
                case 'I': return Power.Invisible;
                default: return Power.Lucky;
            }
        }

        public static readonly string[] Names = { "", "SESSİZ", "ZIPZIP", "KESKİN GÖZ", "USTA", "KAHRAMAN", "MARATONCU", "RÜZGÂR", "HAYALET", "ŞANSLI" };
        public static readonly string[] About =
        {
            "", "koşarken iz bırakmaz, sesi duyulmaz", "çok yükseğe zıplar, sandıkların üstüne çıkar", "avcının ağlarını görür ve onlara takılmaz", "görevleri daha hızlı yapar",
            "arkadaşlarını daha hızlı kurtarır", "daha uzun koşar", "biraz daha hızlıdır", "daha uzun süre görünmez kalır", "her eşyayı iki kez kullanır"
        };
    }

    public static class HunterClasses
    {
        public static readonly string[] Names = { "KOŞUCU", "İZ SÜRÜCÜ", "TUZAKÇI" };
        public static readonly string[] About =
        {
            "Hızlanması daha çabuk dolar, daha uzun koşar.", "İzleri iki kat uzun görür, radarı sık çalışır, taraması geniştir.", "Q ile yere ağ kurar; basan harf olduğu yere yapışır."
        };
    }
}
