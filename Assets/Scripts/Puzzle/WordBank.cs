using System.Collections.Generic;

namespace LetterHunt
{
    public struct WordEntry
    {
        public string Word, Clue;
        public WordEntry(string w, string c) { Word = w; Clue = c; }
    }

    /// <summary>
    /// Gizli kelimeler. Kural: kelimede aynı harf iki kez geçmemeli, çünkü her harf tek oyuncudur.
    /// Yeni kelimeyi listeye eklemen yeterli; kurala uymayanlar otomatik atlanır.
    /// </summary>
    public static class WordBank
    {
        static readonly string[] Raw =
        {
            "Doğa:WATER,RIVER,STORM,CLOUD,OCEAN,FOREST,ISLAND,DESERT,WINTER,FLOWER,STONE,BEACH,PLANT",
            "Uzay:PLANET,COMET,ORBIT,ROCKET,SATURN,EARTH,VENUS,COSMIC,GALAXY",
            "Hayvan:TIGER,HORSE,SHARK,WHALE,MONKEY,TURTLE,ZEBRA,CAMEL,SNAKE,EAGLE,MOUSE,SPIDER,DONKEY",
            "Yiyecek:BREAD,LEMON,PEACH,GRAPE,ORANGE,HONEY,SUGAR,PASTE,BACON,OLIVE",
            "Eşya:CHAIR,TABLE,CLOCK,PHONE,PENCIL,CANDLE,KNIFE,BRUSH,BUCKET,PLATE,TOWEL",
            "Meslek:PILOT,BAKER,NURSE,FARMER,PAINTER,JUDGE,ARTIST,WRITER,DANCER,SINGER"
        };

        // Kelime defterinde ve maç sonunda gösterilen Türkçe anlamlar
        const string Meanings = "WATER=su,STORM=fırtına,CLOUD=bulut,OCEAN=okyanus,FOREST=orman,ISLAND=ada,WINTER=kış,FLOWER=çiçek,STONE=taş,BEACH=plaj,PLANT=bitki,PLANET=gezegen,COMET=kuyruklu yıldız,ORBIT=yörünge,ROCKET=roket,SATURN=Satürn,EARTH=Dünya,VENUS=Venüs,TIGER=kaplan,HORSE=at,SHARK=köpek balığı,WHALE=balina,MONKEY=maymun,ZEBRA=zebra,CAMEL=deve,SNAKE=yılan,MOUSE=fare,SPIDER=örümcek,DONKEY=eşek,BREAD=ekmek,LEMON=limon,PEACH=şeftali,GRAPE=üzüm,ORANGE=portakal,HONEY=bal,SUGAR=şeker,PASTE=ezme,BACON=pastırma,OLIVE=zeytin,CHAIR=sandalye,TABLE=masa,PHONE=telefon,PENCIL=kurşun kalem,CANDLE=mum,KNIFE=bıçak,BRUSH=fırça,BUCKET=kova,PLATE=tabak,TOWEL=havlu,PILOT=pilot,BAKER=fırıncı,NURSE=hemşire,JUDGE=yargıç,DANCER=dansçı,SINGER=şarkıcı";

        /// <summary>Kelimenin Türkçesi; eklenmemişse boş.</summary>
        public static string Meaning(string word)
        {
            foreach (var m in Meanings.Split(','))
                if (m.StartsWith(word + "=", System.StringComparison.Ordinal)) return m.Substring(word.Length + 1);
            return "";
        }

        static List<WordEntry> words;

        public static List<WordEntry> Words
        {
            get
            {
                if (words != null) return words;
                words = new List<WordEntry>();
                foreach (var line in Raw)
                {
                    var p = line.Split(':');
                    foreach (var w in p[1].Split(','))
                        if (w.Length >= 5 && w.Length <= 6 && IsValid(w)) words.Add(new WordEntry(w, p[0]));
                }
                return words;
            }
        }

        public static bool IsValid(string w)
        {
            int seen = 0;
            foreach (char c in w)
            {
                if (c < 'A' || c > 'Z') return false;
                int bit = 1 << (c - 'A');
                if ((seen & bit) != 0) return false;
                seen |= bit;
            }
            return true;
        }

        /// <summary>Kelimenin harfleri + tuzak harfler, karışık sırayla.</summary>
        public static char[] DealLetters(string word, int count, System.Random rng)
        {
            var list = new List<char>(word);
            const string pool = "AEIOURSTLNMDCPHBGKFWYVJXQZ";
            while (list.Count < count)
            {
                // Sık kullanılan harflere ağırlık ver ki tuzaklar inandırıcı olsun
                int i = System.Math.Min(rng.Next(pool.Length), rng.Next(pool.Length));
                if (!list.Contains(pool[i])) list.Add(pool[i]);
            }
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                char t = list[i]; list[i] = list[j]; list[j] = t;
            }
            return list.ToArray();
        }
    }
}
