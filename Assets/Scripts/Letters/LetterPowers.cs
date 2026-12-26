namespace LetterHunt
{
    public enum Power { None, Silent, Jump, TrapSense, FastWork, Rescuer, Marathon, Swift, Invisible, Lucky }

    /// <summary>Her harfin kendine özgü, sürekli çalışan gücü.</summary>
    public static class LetterPowers
    {
        //                      ABCDEFGHIJKLMNOPQRSTUVWXYZ
        const string Codes = "MWSIMFIRIJJLMSLWFRSTJTWTLF";

        public static Power Of(char letter)
        {
            switch (Codes[letter - 'A'])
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
