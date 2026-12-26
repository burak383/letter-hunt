using System.Collections.Generic;

namespace LetterHunt
{
    public struct WordEntry
    {
        public string Word, Clue, Meaning;
        public WordEntry(string w, string c, string m) { Word = w; Clue = c; Meaning = m; }
    }

    /// <summary>
    /// Gizli kelimeler, "KELİME=anlamı" biçiminde. Kural: 4-6 harf ve aynı harf iki kez geçmemeli, çünkü her harf tek oyuncudur.
    /// Yeni kelimeyi listeye eklemen yeterli; kurala uymayanlar otomatik atlanır.
    /// </summary>
    public static class WordBank
    {
        public const string English = "ABCDEFGHIJKLMNOPQRSTUVWXYZ", TurkishAbc = "ABCÇDEFGĞHIİJKLMNOÖPRSŞTUÜVYZ";

        static readonly string[] RawEnglish =
        {
            "Doğa:WATER=su,STORM=fırtına,CLOUD=bulut,OCEAN=okyanus,FOREST=orman,ISLAND=ada,WINTER=kış,FLOWER=çiçek,STONE=taş,BEACH=plaj,PLANT=bitki,FIELD=tarla,FROST=don,FLAME=alev,SMOKE=duman,STREAM=dere,BRANCH=dal,ROCKY=kayalık,SHORE=kıyı,DUNES=kumullar,RAIN=yağmur,SNOW=kar,WIND=rüzgar,LAKE=göl,LEAF=yaprak,FIRE=ateş,ROSE=gül,SAND=kum,CAVE=mağara,WAVE=dalga,SPRING=ilkbahar,JUNGLE=balta girmemiş orman,GARDEN=bahçe",
            "Uzay:PLANET=gezegen,COMET=kuyruklu yıldız,ORBIT=yörünge,ROCKET=roket,SATURN=Satürn,EARTH=Dünya,VENUS=Venüs,MARS=Mars,LUNAR=aya ait,SOLAR=güneşe ait,PLUTO=Plüton,STAR=yıldız,ALIEN=uzaylı",
            "Hayvan:TIGER=kaplan,HORSE=at,SHARK=köpek balığı,WHALE=balina,MONKEY=maymun,ZEBRA=zebra,CAMEL=deve,SNAKE=yılan,MOUSE=fare,SPIDER=örümcek,DONKEY=eşek,BIRD=kuş,FISH=balık,LION=aslan,WOLF=kurt,BEAR=ayı,DUCK=ördek,GOAT=keçi,FROG=kurbağa,CRAB=yengeç,LAMB=kuzu,SWAN=kuğu,LIZARD=kertenkele,PIGEON=güvercin,FALCON=şahin,SQUID=mürekkep balığı,BISON=bizon,HYENA=sırtlan,CRANE=turna,WASP=eşek arısı,TURKEY=hindi",
            "Yiyecek:BREAD=ekmek,LEMON=limon,PEACH=şeftali,GRAPE=üzüm,ORANGE=portakal,HONEY=bal,SUGAR=şeker,PASTE=ezme,BACON=pastırma,OLIVE=zeytin,CAKE=pasta,MILK=süt,RICE=pirinç,SOUP=çorba,SALT=tuz,CORN=mısır,MEAT=et,PLUM=erik,LIME=misket limonu,MELON=kavun,MANGO=mango,CREAM=krema,JUICE=meyve suyu,WALNUT=ceviz,ALMOND=badem,GARLIC=sarımsak,YOGURT=yoğurt,SPICY=acılı,FLOUR=un,WAFER=gofret",
            "Eşya:CHAIR=sandalye,TABLE=masa,PHONE=telefon,PENCIL=kurşun kalem,CANDLE=mum,KNIFE=bıçak,BRUSH=fırça,BUCKET=kova,PLATE=tabak,TOWEL=havlu,LAMP=lamba,DESK=çalışma masası,FORK=çatal,SOAP=sabun,COMB=tarak,VASE=vazo,ROPE=ip,COIN=bozuk para,CUPS=bardaklar,RING=yüzük,CLOTH=kumaş,RADIO=radyo,POCKET=cep,BASKET=sepet,MAGNET=mıknatıs,SHOVEL=kürek,SPONGE=sünger,STAPLE=zımba teli,TOWER=kule,QUILT=yorgan,SHELF=raf,CRAYON=pastel boya",
            "Meslek:PILOT=pilot,BAKER=fırıncı,NURSE=hemşire,JUDGE=yargıç,DANCER=dansçı,SINGER=şarkıcı,CHEF=aşçı,ACTOR=aktör,GUIDE=rehber,TAILOR=terzi,SAILOR=denizci,WAITER=garson,MINER=madenci,CLERK=memur,POET=şair",
            "Vücut:HAND=el,FACE=yüz,NOSE=burun,NECK=boyun,BACK=sırt,HEAD=baş,MOUTH=ağız,HEART=kalp,BRAIN=beyin,FINGER=parmak,THUMB=başparmak,ELBOW=dirsek,WRIST=bilek,ANKLE=ayak bileği,CHIN=çene,LUNGS=akciğerler,SKIN=cilt,BEARD=sakal",
            "Yer:HOUSE=ev,MARKET=pazar,BRIDGE=köprü,CASTLE=kale,CITY=şehir,PARK=park,FARM=çiftlik,HOTEL=otel,ROAD=yol,SHOP=dükkan,BANK=banka,PRISON=hapishane,MOTEL=motel",
            "Taşıt:TRAIN=tren,PLANE=uçak,TRUCK=kamyon,BOAT=tekne,SHIP=gemi,YACHT=yat,TAXI=taksi,CANOE=kano,WAGON=vagon,TRAM=tramvay,BIKE=bisiklet,SUBWAY=metro",
            "Giysi:SHIRT=gömlek,SKIRT=etek,GLOVES=eldiven,JACKET=ceket,SCARF=atkı,SHOE=ayakkabı,COAT=palto,BELT=kemer,JEANS=kot pantolon,SHORT=şort,CROWN=taç",
            "Müzik ve oyun:PIANO=piyano,GUITAR=gitar,DRUM=davul,FLUTE=flüt,MUSIC=müzik,SONG=şarkı,DANCE=dans,CARDS=kartlar,GAMES=oyunlar,SPORT=spor,TROPHY=kupa,PRIZE=ödül,MAGIC=sihir,DICE=zar",
            "Duygu:ANGRY=kızgın,BRAVE=cesur,PROUD=gururlu,TIRED=yorgun,CALM=sakin,LOVE=sevgi,HOPE=umut,FEAR=korku,SMILE=gülümseme,DREAM=rüya,LAUGH=gülmek,PRIDE=gurur",
            "Renk ve şekil:WHITE=beyaz,BLACK=siyah,BROWN=kahverengi,GOLD=altın rengi,PINK=pembe,BLUE=mavi,SILVER=gümüş,SQUARE=kare,ROUND=yuvarlak,LINE=çizgi,CUBE=küp,VIOLET=menekşe rengi,CURVE=eğri",
            "Zaman:MONTH=ay,NIGHT=gece,TODAY=bugün,FRIDAY=cuma,SUNDAY=pazar,MONDAY=pazartesi,MARCH=mart,YEAR=yıl,HOUR=saat (süre),EARLY=erken",
            "Eylem:WRITE=yazmak,SPEAK=konuşmak,CLIMB=tırmanmak,DRIVE=araba sürmek,DRINK=içmek,THINK=düşünmek,LEARN=öğrenmek,JUMP=zıplamak,SWIM=yüzmek,WALK=yürümek,HIDE=saklanmak,THROW=fırlatmak,BUILD=inşa etmek,PAINT=boyamak,CLEAN=temizlemek,LISTEN=dinlemek,SEARCH=aramak,HUNTER=avcı,SHOUT=bağırmak,TRAVEL=seyahat etmek,CHANGE=değiştirmek"
        };

        static readonly string[] RawTurkish =
        {
            "Doğa:DENİZ=sea,ORMAN=forest,GÜNEŞ=sun,YAĞMUR=rain,TOPRAK=soil,NEHİR=river,FİDAN=sapling,KUMSAL=beach,GÖLET=pond,VOLKAN=volcano,DUMAN=smoke,ÇAMUR=mud,BAHÇE=garden,ATEŞ=fire,DOLU=hail,KÖMÜR=coal,ÇİMEN=grass,FUNDA=heather,POYRAZ=northeast wind",
            "Hayvan:KEDİ=cat,ZEBRA=zebra,TAVUK=chicken,YILAN=snake,SİNCAP=squirrel,DOMUZ=pig,ÖRDEK=duck,GEYİK=deer,FARE=mouse,KEÇİ=goat,İNEK=cow,BALIK=fish,ŞAHİN=falcon,BÖCEK=insect,ÇİTA=cheetah",
            "Yiyecek:PEYNİR=cheese,ZEYTİN=olive,LİMON=lemon,ÇİLEK=strawberry,KAVUN=melon,KİRAZ=cherry,ÇORBA=soup,PİLAV=rice,MANTI=dumpling,BÖREK=pastry,ARMUT=pear,CEVİZ=walnut,BADEM=almond,SOĞAN=onion,HAVUÇ=carrot,YOĞURT=yogurt,KÖFTE=meatball,ERİK=plum,HURMA=date,HELVA=halva,DÖNER=doner,NOHUT=chickpea,SÜTLAÇ=rice pudding,GÜVEÇ=stew",
            "Eşya:KİTAP=book,KALEM=pencil,BIÇAK=knife,YASTIK=pillow,YORGAN=quilt,HAVLU=towel,VİDA=screw,DOLAP=cupboard,HALI=carpet,RADYO=radio,SABUN=soap,ÇADIR=tent,DÜĞME=button,TESPİH=prayer beads,CÜZDAN=wallet,KOVA=bucket,BAVUL=suitcase,GÖZLÜK=glasses",
            "Meslek:PİLOT=pilot,ASKER=soldier,TERZİ=tailor,GARSON=waiter,BEKÇİ=watchman,ŞOFÖR=driver,HAKİM=judge,POLİS=police,DALGIÇ=diver,ÇOBAN=shepherd",
            "Yer:OKUL=school,ŞEHİR=city,KÖPRÜ=bridge,MÜZE=museum,KALE=castle,LİMAN=harbor,ÇARŞI=bazaar,MUTFAK=kitchen,SALON=hall,OTEL=hotel,MEYDAN=square,PARK=park",
            "Vücut:DİRSEK=elbow,BOYUN=neck,OMUZ=shoulder,KALP=heart,BEYİN=brain,AĞIZ=mouth,BİLEK=wrist,GÖĞÜS=chest,TIRNAK=nail",
            "Taşıt:TREN=train,UÇAK=plane,GEMİ=ship,KAMYON=truck,VAPUR=ferry,TAKSİ=taxi,METRO=subway,ROKET=rocket",
            "Giysi:ÇORAP=sock,GÖMLEK=shirt,TERLİK=slipper,PALTO=coat,ÇİZME=boot",
            "Duygu:CESUR=brave,SEVGİ=love,ÖFKE=anger,SABIR=patience",
            "Zaman:BUGÜN=today,YARIN=tomorrow,KASIM=November,ÖĞLEN=noon",
            "Renk ve şekil:BEYAZ=white,SİYAH=black,YEŞİL=green,KARE=square,ÜÇGEN=triangle,KÜRE=sphere,SARI=yellow,KONİ=cone",
            "Oyun ve müzik:GİTAR=guitar,DAVUL=drum,ŞARKI=song,MÜZİK=music,TOPAÇ=spinning top,KEMAN=violin,FLÜT=flute,OYUN=game,ZAFER=victory,KUPA=trophy,PİYANO=piano,ÖDÜL=prize,YARIŞ=race"
        };

        static List<WordEntry> english, turkish;
        public static List<WordEntry> Words { get { return english ?? (english = Parse(RawEnglish, false)); } }
        public static List<WordEntry> TurkishWords { get { return turkish ?? (turkish = Parse(RawTurkish, true)); } }

        static List<WordEntry> Parse(string[] raw, bool tr)
        {
            var list = new List<WordEntry>();
            foreach (var line in raw)
            {
                int cut = line.IndexOf(':');
                foreach (var e in line.Substring(cut + 1).Split(','))
                {
                    var p = e.Split('=');
                    if (p.Length == 2 && p[0].Length >= 4 && p[0].Length <= 6 && IsValid(p[0], tr)) list.Add(new WordEntry(p[0], line.Substring(0, cut), p[1]));
                }
            }
            return list;
        }

        /// <summary>Uzunluğu istenen aralıkta rastgele bir kelime.</summary>
        public static WordEntry Pick(System.Random rng, bool tr, int min, int max)
        {
            var fit = (tr ? TurkishWords : Words).FindAll(e => e.Word.Length >= min && e.Word.Length <= max);
            return fit[rng.Next(fit.Count)];
        }

        /// <summary>Kelimenin öteki dildeki karşılığı; yoksa boş.</summary>
        public static string Meaning(string word)
        {
            foreach (var e in Words) if (e.Word == word) return e.Meaning;
            foreach (var e in TurkishWords) if (e.Word == word) return e.Meaning;
            return "";
        }

        public static bool IsValid(string w, bool tr = false)
        {
            string abc = tr ? TurkishAbc : English;
            for (int i = 0; i < w.Length; i++)
                if (abc.IndexOf(w[i]) < 0 || w.IndexOf(w[i]) != i) return false;
            return true;
        }

        /// <summary>Klavyeden gelen harfi büyütür. Türkçede i > İ, ı > I; İngilizcede ikisi de I.</summary>
        public static char Upper(char c, bool tr)
        {
            if (c == 'ı') return 'I';
            if (c == 'i' || c == 'İ') return tr ? 'İ' : 'I';
            return char.ToUpperInvariant(c);
        }

        /// <summary>Kelimenin harfleri + tuzak harfler, karışık sırayla.</summary>
        public static char[] DealLetters(string word, int count, System.Random rng, bool tr = false)
        {
            var list = new List<char>(word);
            string pool = tr ? "AEİKLRNTMIYSUDBOÜŞZGÇHVCÖPFĞJ" : "AEIOURSTLNMDCPHBGKFWYVJXQZ";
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
