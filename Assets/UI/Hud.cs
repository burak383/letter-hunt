using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LetterHunt
{
    /// <summary>Menü, maç ekranı, bulmaca tahtası ve sonuç ekranı.</summary>
    public class Hud : MonoBehaviour
    {
        public Action OnPlay;
        public Action OnMenu, OnMap, OnClass, OnTutorial, OnMode, OnRole, OnLanguage;
        public Func<bool> OnHint;
        /// <summary>Hapisteyken izlenen arkadaş.</summary>
        public Agent Watching;
        public MenuPanels Panels { get; private set; }
        public MiniGame Mini { get; private set; }
        public Tutorial Guide;
        public Func<string, GuessResult> OnGuess;
        public bool BoardOpen { get; private set; }
        public bool Paused { get; private set; }

        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f), TL = new Vector2(0, 1), TR = new Vector2(1, 1), BL = Vector2.zero, BR = new Vector2(1, 0);

        GameInput input;
        bool touch;
        RectTransform root, menu, game, touchUi, board, result, pause, markerRoot;
        Text modeLabel, roleLabel, languageLabel, fps, hintLabel, classLabel, levelLabel, guideText, powerText, mapLabel, boost, second, timer, phase, tasks, count, toast, prompt, ability, badge, clue, pool, boardInfo, resultTitle, resultBody, poolMini;
        Image xpFill, guideBox, staminaFill, promptFill, promptBack, danger, badgeBack, boardBack;
        class Card3 { public RectTransform Root; public Text Label; public Image Fill; public float Max; }
        Card3 abilityCard, boostCard, secondCard;
        RectTransform keyRoot;
        bool keysTurkish;
        readonly List<Text> slots = new List<Text>();
        readonly List<Image> slotBoxes = new List<Image>();
        readonly Dictionary<char, Image> keys = new Dictionary<char, Image>();
        readonly List<Text> markers = new List<Text>();
        GameObject boostButton, useButton, catchButton, boardButton;
        string guess = "";
        float toastLeft;
        MatchSim sim;
        Agent me;

        public void Build(GameInput gi, bool touchControls)
        {
            input = gi; touch = touchControls;
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = gameObject.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            gameObject.AddComponent<GraphicRaycaster>();
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
                es.AddComponent<StandaloneInputModule>();
#endif
            }
            root = (RectTransform)transform;
            BuildGame(); BuildBoard(); BuildMenu(); BuildResult(); BuildPause();
            Mini = gameObject.AddComponent<MiniGame>();
            Mini.Build(root, () => Mini.Close());
            Panels = gameObject.AddComponent<MenuPanels>();
            Panels.Build(root);
            ShowMenu();
        }

        public static readonly string[] EmoteNames = { "", "Dans", "El salla", "Alay", "Yardım!", "Avcı burada!", "Beni izle" };

        RectTransform Screen_(string n) { return Ui.Fill(Ui.Node(n, root, Mid, Mid, Vector2.zero, Vector2.zero)); }

        // ------------------------------------------------------------ MENÜ
        void BuildMenu()
        {
            menu = Screen_("Menu");
            Ui.Fill(Ui.Box("Karartma", menu, Mid, Mid, Vector2.zero, Vector2.zero, new Color(0.05f, 0.04f, 0.12f, 0.55f), false).rectTransform);
            Ui.Label(menu, Mid, Mid, new Vector2(0, 330), new Vector2(1500, 180), "<color=#FFC93C>LETTER</color> HUNT", 150, Color.white);
            Ui.Label(menu, Mid, Mid, new Vector2(0, 215), new Vector2(1400, 60), "10 harf kaçar, 2 avcı kovalar, 1 gizli kelime kazananı belirler", 38, Ui.Soft, TextAnchor.MiddleCenter, false);
            Card(-285, "HARF", Ui.Blue, "Saklan, görevleri tamamla,\nhapisteki arkadaşlarını kurtar.");
            Card(285, "AVCI", Ui.Red, "Harfleri yakala, ipucuna bak,\ngizli İngilizce kelimeyi çöz.");
            Ui.Button(menu, Mid, new Vector2(0, -160), new Vector2(480, 100), "OYNA", 54, Ui.Green, () => OnPlay());
            modeLabel = Ui.Button(menu, Mid, new Vector2(-285, -253), new Vector2(550, 74), "", 25, Ui.Blue, () => OnMode()).GetComponentInChildren<Text>();
            roleLabel = Ui.Button(menu, Mid, new Vector2(285, -253), new Vector2(550, 74), "", 28, Ui.Panel, () => OnRole()).GetComponentInChildren<Text>();
            languageLabel = Ui.Button(menu, Mid, new Vector2(-285, -417), new Vector2(550, 74), "", 28, Ui.Panel, () => OnLanguage()).GetComponentInChildren<Text>();
            Ui.Button(menu, Mid, new Vector2(285, -417), new Vector2(550, 74), "BAŞARIMLAR VE USTALIK", 28, Ui.Panel, () => Panels.OpenBadges());
            mapLabel = Ui.Button(menu, Mid, new Vector2(-285, -335), new Vector2(550, 74), "", 28, Ui.Panel, () => OnMap()).GetComponentInChildren<Text>();
            classLabel = Ui.Button(menu, Mid, new Vector2(285, -335), new Vector2(550, 74), "", 28, Ui.Panel, () => OnClass()).GetComponentInChildren<Text>();

            var lv = Ui.Box("Seviye", menu, TL, TL, new Vector2(28, -24), new Vector2(400, 104), Ui.Panel);
            levelLabel = Ui.Label(lv.transform, TL, TL, new Vector2(20, -12), new Vector2(360, 44), "", 30, Color.white, TextAnchor.MiddleLeft);
            var xb = Ui.Box("Cubuk", lv.transform, BL, BL, new Vector2(20, 18), new Vector2(360, 20), Ui.Dim);
            xpFill = Ui.Box("Dolgu", xb.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 20), Ui.Accent, false);
            string[] names = { "KOSTÜMLER", "GÜNLÜK GÖREV", "KELİME DEFTERİ", "AYARLAR", "NASIL OYNANIR" };
            var acts = new Action[] { () => Panels.OpenWardrobe(), () => Panels.OpenQuests(), () => Panels.OpenWords(), () => Panels.OpenSettings(), () => OnTutorial() };
            for (int i = 0; i < 5; i++) Ui.Button(menu, TR, new Vector2(-185, -70 - i * 92), new Vector2(316, 78), names[i], 28, i == 4 ? Ui.Blue : Ui.Panel, acts[i]);
            string help = touch
                ? "Sol taraf: hareket (sonuna kadar it: koş)   ·   Sağ taraf: kamera"
                : "WASD hareket  ·  Shift koş  ·  Boşluk zıpla  ·  E görev / kurtar / geçit  ·  Q yetenek  ·  R eşya / tarama  ·  F avcı hızlanması  ·  1-6 dans ve mesaj  ·  Sol tık yakala  ·  Tab bulmaca  ·  Ctrl sessiz yürü  ·  V omuz değiştir  ·  Esc menü";
            Ui.Label(menu, Mid, Mid, new Vector2(0, -496), new Vector2(1860, 76), help, 23, Ui.Soft, TextAnchor.MiddleCenter, false);
        }

        public void SetOptionLabels()
        {
            int m = Save.Data.mode;
            modeLabel.text = "MOD:  <color=#FFC93C>" + Rules.Names[m] + "</color>   >\n<size=19>" + Rules.About[m] + "</size>";
            roleLabel.text = "TAKIM:  " + (Save.Data.rolePref == 0 ? "Rastgele" : Save.Data.rolePref == 1 ? "Harf" : "Avcı") + "   >";
            languageLabel.text = "KELİMELER:  " + (Save.Data.turkish ? "Türkçe" : "İngilizce") + "   >";
        }

        public void ShowFps(int v) { fps.text = v < 0 ? "" : v + " FPS"; }

        public void SetMapLabel(int map) { mapLabel.text = "HARİTA:  " + (map < 0 ? "Rastgele" : MapNames.All[map]) + "   >"; }

        public void SetClassLabel(int c) { classLabel.text = "AVCI SINIFI:  " + (c < 0 ? "Rastgele" : HunterClasses.Names[c]) + "   >"; }

        void RefreshLevel()
        {
            int l, into, need; Save.LevelOf(Save.Data.xp, out l, out into, out need);
            levelLabel.text = "SEVİYE " + l + "   <size=24><color=#FFC93C>" + into + " / " + need + " XP</color></size>";
            xpFill.rectTransform.sizeDelta = new Vector2(360f * into / need, 20);
        }

        void Card(float x, string title, Color c, string body)
        {
            var p = Ui.Box("Kart", menu, Mid, Mid, new Vector2(x, 25), new Vector2(550, 260), Ui.Panel);
            Ui.Label(p.transform, Top, Top, new Vector2(0, -45), new Vector2(560, 80), title, 64, c);
            Ui.Label(p.transform, Top, Top, new Vector2(0, -140), new Vector2(560, 110), body, 32, Color.white, TextAnchor.MiddleCenter, false);
        }

        // ------------------------------------------------------------ MAÇ EKRANI
        void BuildGame()
        {
            game = Screen_("MacEkrani");
            danger = Ui.Box("Tehlike", game, Mid, Mid, Vector2.zero, Vector2.zero, Color.clear, false);
            Ui.Fill(danger.rectTransform);
            if (touch) BuildTouch();
            markerRoot = Ui.Fill(Ui.Node("Isaretler", game, Mid, Mid, Vector2.zero, Vector2.zero));

            var top = Ui.Box("Sure", game, Top, Top, new Vector2(0, -20), new Vector2(330, 120), Ui.Panel);
            timer = Ui.Label(top.transform, Top, Top, new Vector2(0, -8), new Vector2(320, 70), "", 60, Color.white);
            phase = Ui.Label(top.transform, Bottom, Bottom, new Vector2(0, 8), new Vector2(320, 34), "", 25, Ui.Accent);

            var left = Ui.Box("Gorevler", game, TL, TL, new Vector2(24, -20), new Vector2(400, 310), Ui.Panel);
            tasks = Ui.Label(left.transform, TL, TL, new Vector2(24, -18), new Vector2(360, 280), "", 27, Color.white, TextAnchor.UpperLeft, false);

            var right = Ui.Box("Sayac", game, TR, TR, new Vector2(-24, -20), new Vector2(400, 220), Ui.Panel);
            count = Ui.Label(right.transform, TR, TR, new Vector2(-20, -14), new Vector2(360, 130), "", 28, Color.white, TextAnchor.UpperRight);
            poolMini = Ui.Label(right.transform, BR, BR, new Vector2(-20, 14), new Vector2(360, 60), "", 36, Ui.Accent, TextAnchor.LowerRight);

            guideBox = Ui.Box("Ogretici", game, Top, Top, new Vector2(0, -300), new Vector2(1120, 130), new Color(0.12f, 0.1f, 0.3f, 0.93f));
            guideText = Ui.Label(guideBox.transform, Mid, Mid, Vector2.zero, new Vector2(1070, 120), "", 33, Color.white, TextAnchor.MiddleCenter, false);
            toast = Ui.Label(game, Top, Top, new Vector2(0, -165), new Vector2(1100, 110), "", 42, Color.white);
            toast.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);

            // Alt orta: istem, dayanıklılık, yetenek
            promptBack = Ui.Box("Istem", game, Bottom, Bottom, new Vector2(0, 190), new Vector2(620, 72), Ui.Panel);
            promptFill = Ui.Box("Dolgu", promptBack.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 72), new Color(0.3f, 0.94f, 1f, 0.45f), false);
            prompt = Ui.Label(promptBack.transform, Mid, Mid, Vector2.zero, new Vector2(600, 72), "", 32, Color.white);
            var st = Ui.Box("Dayaniklilik", game, Bottom, Bottom, new Vector2(0, 60), new Vector2(420, 26), Ui.Panel);
            staminaFill = Ui.Box("Dolgu", st.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(412, 18), Ui.Green, false);
            abilityCard = SkillCard(-222); boostCard = SkillCard(0); secondCard = SkillCard(222);
            ability = abilityCard.Label; boost = boostCard.Label; second = secondCard.Label;
            fps = Ui.Label(root, BR, BR, new Vector2(-14, 8), new Vector2(200, 34), "", 24, Ui.Soft, TextAnchor.LowerRight);
            fps.gameObject.AddComponent<Outline>().effectColor = Color.black;

            badgeBack = Ui.Box("Rozet", game, BL, BL, new Vector2(24, 24), new Vector2(130, 130), Ui.Blue);
            powerText = Ui.Label(game, BL, BL, new Vector2(168, 30), new Vector2(420, 120), "", 24, Color.white, TextAnchor.LowerLeft, false);
            powerText.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.8f);
            badge = Ui.Label(badgeBack.transform, Mid, Mid, Vector2.zero, new Vector2(130, 130), "", 92, Color.white);
        }

        /// <summary>Yetenek kartı: koyu zemin, beklerken saat gibi dolan örtü, konturlu yazı.</summary>
        Card3 SkillCard(float x)
        {
            var back = Ui.Box("Yetenek", game, Bottom, Bottom, new Vector2(x, 94), new Vector2(210, 84), Ui.Panel);
            var fill = Ui.Box("Bekleme", back.transform, Mid, Mid, Vector2.zero, new Vector2(210, 84), new Color(1f, 1f, 1f, 0.2f));
            fill.type = Image.Type.Filled; fill.fillMethod = Image.FillMethod.Radial360; fill.fillOrigin = (int)Image.Origin360.Top; fill.fillAmount = 0f;
            var t = Ui.Label(back.transform, Mid, Mid, Vector2.zero, new Vector2(200, 80), "", 24, Color.white);
            t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.9f);
            return new Card3 { Root = back.rectTransform, Label = t, Fill = fill };
        }

        static void SetCard(Card3 c, float cooldown)
        {
            c.Max = cooldown <= 0f ? 0f : Mathf.Max(c.Max, cooldown);
            c.Fill.fillAmount = c.Max > 0f ? cooldown / c.Max : 0f;
        }

        void BuildTouch()
        {
            touchUi = Ui.Fill(Ui.Node("Dokunmatik", game, Mid, Mid, Vector2.zero, Vector2.zero));
            var l = Ui.Box("SolAlan", touchUi, Mid, Mid, Vector2.zero, Vector2.zero, Color.clear, false);
            l.rectTransform.anchorMin = Vector2.zero; l.rectTransform.anchorMax = new Vector2(0.42f, 0.75f); l.rectTransform.offsetMin = l.rectTransform.offsetMax = Vector2.zero;
            l.raycastTarget = true;
            var stick = l.gameObject.AddComponent<TouchStick>();
            stick.Input = input;
            stick.Ring = Ui.Box("Halka", l.transform, Mid, Mid, Vector2.zero, new Vector2(250, 250), Ui.Dim).rectTransform;
            stick.Knob = Ui.Box("Topuz", stick.Ring, Mid, Mid, Vector2.zero, new Vector2(110, 110), Ui.Soft).rectTransform;
            stick.Ring.gameObject.SetActive(false);
            var r = Ui.Box("SagAlan", touchUi, Mid, Mid, Vector2.zero, Vector2.zero, Color.clear, false);
            r.rectTransform.anchorMin = new Vector2(0.42f, 0f); r.rectTransform.anchorMax = Vector2.one; r.rectTransform.offsetMin = r.rectTransform.offsetMax = Vector2.zero;
            r.raycastTarget = true;
            r.gameObject.AddComponent<TouchLookArea>().Input = input;
            Hold("ZIPLA", new Vector2(-130, 130), Ui.Panel, v => { if (v) input.TouchJump = true; });
            Hold("KOŞ", new Vector2(-330, 130), Ui.Panel, v => input.TouchSprint = v);
            Hold("YETENEK", new Vector2(-130, 330), Ui.Panel, v => { if (v) input.TouchAbility = true; });
            for (int i = 1; i <= 6; i++)
            {
                int id = i;
                Ui.Button(touchUi, TL, new Vector2(95 + (i - 1) % 3 * 135, -385 - (i - 1) / 3 * 80), new Vector2(128, 72), EmoteNames[i], 20, Ui.Panel, () => input.TouchEmote = id);
            }
            Hold("SESSİZ", new Vector2(-130, 530), Ui.Panel, v => input.TouchSneak = v);
            Hold("EŞYA /\nTARAMA", new Vector2(-530, 130), Ui.Panel, v => { if (v) input.TouchSecond = true; });
            useButton = Hold("GÖREV", new Vector2(-330, 330), Ui.Blue, v => input.TouchUse = v);
            boostButton = Hold("HIZLAN", new Vector2(-530, 330), Ui.Accent, v => { if (v) input.TouchBoost = true; });
            catchButton = Hold("YAKALA", new Vector2(-330, 330), Ui.Red, v => { if (v) input.TouchCatch = true; });
            boardButton = Ui.Button(touchUi, TR, new Vector2(-224, -300), new Vector2(400, 90), "BULMACA", 36, Ui.Accent, ToggleBoard).gameObject;
            Ui.Button(touchUi, TL, new Vector2(500, -70), new Vector2(110, 90), "II", 40, Ui.Panel, TogglePause);
        }

        GameObject Hold(string text, Vector2 pos, Color c, Action<bool> changed)
        {
            var im = Ui.Box(text, touchUi, BR, Mid, pos, new Vector2(170, 170), c);
            im.raycastTarget = true;
            im.gameObject.AddComponent<HoldButton>().Changed = changed;
            Ui.Label(im.transform, Mid, Mid, Vector2.zero, new Vector2(170, 170), text, 28, Color.white);
            return im.gameObject;
        }

        // ------------------------------------------------------------ BULMACA
        void BuildBoard()
        {
            board = Screen_("Bulmaca");
            boardBack = Ui.Box("Pano", board, Mid, Mid, new Vector2(0, -40), new Vector2(1180, 760), new Color(0.09f, 0.08f, 0.16f, 0.96f));
            boardBack.raycastTarget = true;
            var p = boardBack.transform;
            clue = Ui.Label(p, Top, Top, new Vector2(0, -24), new Vector2(1100, 56), "", 38, Ui.Accent);
            for (int i = 0; i < 6; i++)
            {
                var b = Ui.Box("Kutu", p, Top, Top, Vector2.zero, new Vector2(110, 120), Ui.Dim);
                slotBoxes.Add(b);
                slots.Add(Ui.Label(b.transform, Mid, Mid, Vector2.zero, new Vector2(110, 120), "", 76, Color.white));
            }
            pool = Ui.Label(p, Top, Top, new Vector2(0, -236), new Vector2(1100, 50), "", 34, Color.white);
            BuildKeys(false);
            Ui.Button(p, Bottom, new Vector2(-435, 70), new Vector2(250, 88), "SİL", 36, Ui.Panel, Erase);
            Ui.Button(p, Bottom, new Vector2(-155, 70), new Vector2(280, 88), "ONAYLA", 36, Ui.Green, Submit);
            hintLabel = Ui.Button(p, Bottom, new Vector2(155, 70), new Vector2(310, 88), "", 25, Ui.Blue, () => { if (!OnHint()) Toast("İpucu için " + GameConfig.HintCost + " takım puanı gerekir"); }).GetComponentInChildren<Text>();
            hintLabel.text = "HARF AÇ\n<size=20>" + GameConfig.HintCost + " puan</size>";
            Ui.Button(p, Bottom, new Vector2(445, 70), new Vector2(240, 88), "KAPAT", 34, Ui.Panel, ToggleBoard);
            boardInfo = Ui.Label(board, Mid, Mid, new Vector2(0, 385), new Vector2(1300, 50), "", 32, Color.white);
            boardInfo.gameObject.AddComponent<Outline>().effectColor = Color.black;
        }

        /// <summary>Ekran klavyesi; Türkçe kelimelerde Ç Ğ İ Ö Ş Ü eklenir.</summary>
        void BuildKeys(bool tr)
        {
            if (keyRoot != null) Destroy(keyRoot.gameObject);
            keys.Clear(); keysTurkish = tr;
            keyRoot = Ui.Node("Tuslar", boardBack.transform, Top, Top, Vector2.zero, new Vector2(1180, 0));
            string[] rows = tr ? new[] { "ERTYUIOPĞÜ", "ASDFGHJKLŞİ", "ZCVBNMÖÇ" } : new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" };
            for (int r = 0; r < 3; r++)
                for (int i = 0; i < rows[r].Length; i++)
                {
                    char c = rows[r][i];
                    var b = Ui.Button(keyRoot, Top, new Vector2((i - (rows[r].Length - 1) / 2f) * 104f, -350 - r * 98f), new Vector2(95, 88), c.ToString(), 42, Ui.Dim, () => Type(c));
                    keys[c] = b.GetComponent<Image>();
                }
        }

        void Type(char c) { if (sim != null && guess.Length < sim.Word.Length) guess += c; }
        void Erase() { if (guess.Length > 0) guess = guess.Substring(0, guess.Length - 1); }

        void Submit()
        {
            if (sim == null) return;
            if (guess.Length < sim.Word.Length) { Toast("Kelime " + sim.Word.Length + " harfli, eksik yazdın"); return; }
            var r = OnGuess(guess);
            if (r == GuessResult.NeedMoreLetters) Toast("Tahmin için hapiste en az " + GameConfig.MinLettersToGuess + " harf olmalı");
            else if (r == GuessResult.Locked) Toast("Yeni tahmin için " + Mathf.CeilToInt(sim.GuessLock) + " sn bekle");
            else guess = "";
        }

        public void ToggleBoard()
        {
            if (!BoardOpen && (me == null || !sim.R.HasWord || me.Role != Role.Hunter || sim.Phase == Phase.Over || Paused)) return;
            BoardOpen = !BoardOpen;
            board.gameObject.SetActive(BoardOpen);
        }

        // ------------------------------------------------------------ SONUÇ / DURAKLATMA
        void BuildResult()
        {
            result = Screen_("Sonuc");
            var p = Ui.Box("Panel", result, Mid, Mid, Vector2.zero, new Vector2(1250, 940), new Color(0.09f, 0.08f, 0.16f, 0.95f));
            resultTitle = Ui.Label(p.transform, Top, Top, new Vector2(0, -50), new Vector2(1000, 120), "", 100, Color.white);
            resultBody = Ui.Label(p.transform, Top, Top, new Vector2(0, -180), new Vector2(1180, 600), "", 33, Color.white, TextAnchor.UpperCenter, false);
            Ui.Button(p.transform, Bottom, new Vector2(-230, 85), new Vector2(400, 100), "TEKRAR OYNA", 40, Ui.Green, () => OnPlay());
            Ui.Button(p.transform, Bottom, new Vector2(230, 85), new Vector2(400, 100), "MENÜ", 40, Ui.Dim, () => OnMenu());
        }

        void BuildPause()
        {
            pause = Screen_("Durakla");
            var p = Ui.Box("Panel", pause, Mid, Mid, Vector2.zero, new Vector2(620, 520), new Color(0.09f, 0.08f, 0.16f, 0.95f));
            Ui.Label(p.transform, Top, Top, new Vector2(0, -36), new Vector2(600, 80), "DURAKLATILDI", 56, Color.white);
            Ui.Button(p.transform, Mid, new Vector2(0, 60), new Vector2(420, 92), "DEVAM ET", 40, Ui.Green, TogglePause);
            Ui.Button(p.transform, Mid, new Vector2(0, -50), new Vector2(420, 92), "AYARLAR", 40, Ui.Blue, () => Panels.OpenSettings());
            Ui.Button(p.transform, Mid, new Vector2(0, -160), new Vector2(420, 96), "MENÜYE DÖN", 40, Ui.Red, () => OnMenu());
        }

        public void TogglePause()
        {
            if (sim == null || sim.Phase == Phase.Over) return;
            if (Panels.AnyOpen) { Panels.Close(); return; }
            if (Mini.IsOpen) { Mini.Close(); return; }
            if (BoardOpen) { ToggleBoard(); return; }
            Paused = !Paused;
            pause.gameObject.SetActive(Paused);
        }

        void Only(RectTransform t)
        {
            foreach (var s in new[] { menu, game, board, result, pause }) s.gameObject.SetActive(s == t);
            BoardOpen = Paused = false;
            if (Mini != null) Mini.Close();
            if (Panels != null) Panels.Close();
        }

        public void ShowMenu() { sim = null; me = null; Guide = null; Only(menu); RefreshLevel(); }

        /// <summary>Kostüm paneli açıkken menünün kalanını gizler ki karakterler görünsün.</summary>
        public void MenuVisible(bool on) { menu.gameObject.SetActive(on); if (on) RefreshLevel(); }

        public void ShowMatch(MatchSim s, Agent player)
        {
            sim = s; me = player; guess = ""; Guide = null; toastLeft = 0f; toast.text = "";
            Only(game);
            bool hunter = me.Role == Role.Hunter;
            badge.text = hunter ? "?" : me.Letter.ToString();
            badgeBack.color = hunter ? ModelFactory.HunterCoat : Color.Lerp(ModelFactory.LetterColor(me.Letter), Color.black, 0.2f);
            if (touch) { useButton.SetActive(!hunter); catchButton.SetActive(hunter); boostButton.SetActive(hunter); boardButton.SetActive(hunter); }
            powerText.text = hunter ? "<b><color=#FFC93C>" + HunterClasses.Names[(int)me.Class] + "</color></b>\n" + HunterClasses.About[(int)me.Class] : "<b><color=#FFC93C>" + LetterPowers.Names[(int)me.Power] + "</color></b>\n" + me.Letter + " " + LetterPowers.About[(int)me.Power];
            if (touch) boardButton.SetActive(hunter && sim.R.HasWord);
            Watching = null; abilityCard.Max = boostCard.Max = secondCard.Max = 0f;
            if (keysTurkish != sim.Turkish) BuildKeys(sim.Turkish);
            int n = sim.Word.Length;
            for (int i = 0; i < slots.Count; i++)
            {
                slotBoxes[i].gameObject.SetActive(i < n);
                slotBoxes[i].rectTransform.anchoredPosition = new Vector2((i - (n - 1) / 2f) * 126f, -96);
            }
            clue.text = "İPUCU: " + sim.Clue + "  ·  " + n + (sim.Turkish ? " harfli Türkçe kelime" : " harfli İngilizce kelime");
        }

        public void ShowResult(int caught, int rescued, string reward)
        {
            if (BoardOpen) ToggleBoard();
            bool won = sim.Winner == me.Role;
            resultTitle.text = won ? "KAZANDIN!" : "KAYBETTİN";
            resultTitle.color = won ? Ui.Accent : Ui.Red;
            resultBody.text = sim.WinReason + (sim.R.HasWord ? "\n\nGizli kelime: <b><color=#FFC93C>" + sim.Word + "</color></b>  =  " + WordBank.Meaning(sim.Word) + "  (" + sim.Clue + ")" : "\n") + "\nPuan:  Harfler " + sim.LetterScore + "  ·  Avcılar " + sim.HunterScore + "\nYakalama: " + caught + "   ·   Kurtarma: " + rescued + "   ·   Görev: " + sim.TasksDone + "/" + sim.R.TasksToWin + "\n" + Awards() + "\n<color=#8BE04E>" + reward + "</color>";
            result.gameObject.SetActive(true);
        }

        /// <summary>Maçın öne çıkanları: en sinsi, en hızlı avcı, kahraman, çalışkan ve gezgin.</summary>
        string Awards()
        {
            var sb = new System.Text.StringBuilder();
            Award(sb, "En usta avcı", a => a.Catches, 1f, " yakalama");
            Award(sb, "Kahraman", a => a.Rescues, 1f, " kurtarma");
            Award(sb, "En sinsi harf", a => a.HiddenTime, 5f, " sn saklandı");
            Award(sb, "En çalışkan", a => a.WorkTime, 5f, " sn görev yaptı");
            Award(sb, "Gezgin", a => a.Distance, 50f, " m koştu");
            return sb.ToString();
        }

        void Award(System.Text.StringBuilder sb, string title, Func<Agent, float> score, float min, string unit)
        {
            Agent best = null; float bs = min;
            foreach (var a in sim.Agents) if (score(a) >= bs && (best == null || score(a) > bs)) { bs = score(a); best = a; }
            if (best != null) sb.Append("\n<color=#FFC93C>").Append(title).Append(":</color>  ").Append(best.Human ? "<b>Sen</b>" : best.Name).Append("  ·  ").Append(Mathf.RoundToInt(bs)).Append(unit);
        }

        public void Toast(string s, float time = 3f) { toast.text = s; toastLeft = time; }

        // ------------------------------------------------------------ HER KARE
        public void Refresh(Camera cam, float dt)
        {
            if (sim == null) return;
            bool hunter = me.Role == Role.Hunter;
            toastLeft -= dt;
            toast.color = new Color(1, 1, 1, Mathf.Clamp01(toastLeft * 2f));

            int left = Mathf.CeilToInt(sim.TimeLeft);
            timer.text = left / 60 + ":" + (left % 60).ToString("00");
            timer.color = left <= 60 ? Ui.Red : Color.white;
            phase.text = sim.Phase == Phase.HeadStart ? (hunter ? "Serbest kalmana " : "Avcılar gelmeden ") + Mathf.CeilToInt(sim.R.HeadStart - sim.Time) + " sn" : sim.Training ? "ÖĞRETİCİ" : sim.Final ? "SON DAKİKA! Kaçan: " + sim.Escapes + "/" + sim.R.EscapesToWin : "AV BAŞLADI";
            guideBox.gameObject.SetActive(Guide != null && !Guide.Finished && !BoardOpen);
            if (Guide != null) guideText.text = Guide.Text;

            var sb = new System.Text.StringBuilder(!sim.R.HasTasks ? "<b>" + Rules.Names[(int)sim.R.Mode].ToUpper(new System.Globalization.CultureInfo("tr-TR")) + "</b>\n" + Rules.About[(int)sim.R.Mode] + "\n\n" + (hunter ? "Süre bitmeden bütün harfleri yakala." : "Süre bitene kadar dayan.") : "<b>GÖREVLER " + sim.TasksDone + "/" + sim.R.TasksToWin + "</b>\n");
            for (int i = 0; sim.R.HasTasks && i < sim.Tasks.Count; i++)
            {
                var t = sim.Tasks[i];
                sb.Append(ModelFactory.TaskNames[(int)t.Kind]).Append(":  ");
                if (t.Done) sb.Append("<color=#8BE04E>tamam</color>");
                else if (t.Open) sb.Append("<color=#4DF0FF>%").Append(Mathf.FloorToInt(t.Progress * 100)).Append("</color>");
                else sb.Append("<color=#9AA0AE>").Append(Mathf.CeilToInt(sim.TaskOpensAt(i) - sim.Time)).Append(" sn sonra</color>");
                sb.Append('\n');
            }
            tasks.text = sb.ToString();
            count.text = "Serbest: " + sim.Agents.FindAll(a => a.Role == Role.Letter && !a.Out).Count + "   Hapiste: " + sim.Prisoners.Count + "\n<color=#8FC4FF>Harfler " + sim.LetterScore + "</color>  ·  <color=#FF8A80>Avcılar " + sim.HunterScore + "</color>";
            string jail = "";
            foreach (var p in sim.Prisoners) jail += p.Letter + " ";
            poolMini.text = jail;

            staminaFill.rectTransform.sizeDelta = new Vector2(412f * me.Stamina / me.MaxStamina, 18);
            staminaFill.color = me.Exhausted ? Ui.Red : Ui.Green;
            string q = touch ? "" : "[Q] ", rk = touch ? "" : "[R] ", f = touch ? "" : "[F] ";
            bool trapper = hunter && me.Class == HunterClass.Trapper;
            string an = trapper ? "Ağ tuzağı" : hunter ? "Radar" : "Görünmezlik";
            ability.text = q + an + "\n" + (me.AbilityLeft > 0 ? "açık: " + me.AbilityLeft.ToString("0.0") : me.AbilityCooldown > 0 ? Mathf.CeilToInt(me.AbilityCooldown) + " sn" : "HAZIR");
            ability.color = me.AbilityCooldown > 0 && me.AbilityLeft <= 0 ? Ui.Soft : Ui.Accent;
            SetCard(abilityCard, me.AbilityLeft > 0 ? 0f : me.AbilityCooldown);

            boostCard.Root.gameObject.SetActive(hunter);
            boost.text = f + "Hızlanma\n" + (me.SpeedLeft > 0f ? "açık: " + me.SpeedLeft.ToString("0.0") : me.BoostCooldown > 0f ? Mathf.CeilToInt(me.BoostCooldown) + " sn" : "HAZIR");
            boost.color = me.SpeedLeft <= 0f && me.BoostCooldown > 0f ? Ui.Soft : Ui.Accent;
            SetCard(boostCard, me.SpeedLeft > 0f ? 0f : me.BoostCooldown);
            if (hunter) { second.text = rk + "Tarama\n" + (me.ScanCooldown > 0 ? Mathf.CeilToInt(me.ScanCooldown) + " sn" : "HAZIR"); second.color = me.ScanCooldown > 0 ? Ui.Soft : Ui.Accent; SetCard(secondCard, me.ScanCooldown); }
            else
            {
                SetCard(secondCard, 0f);
                if (me.Shield > 0f) { second.text = "KALKAN\n" + me.Shield.ToString("0.0"); second.color = ModelFactory.ItemColors[(int)Item.Shield]; }
                else if (me.SpeedLeft > 0f) { second.text = "HIZ\n" + me.SpeedLeft.ToString("0.0"); second.color = ModelFactory.ItemColors[1]; }
                else { second.text = me.Item == Item.None ? "Eşya yok\nkutu bul" : rk + ModelFactory.ItemNames[(int)me.Item] + (me.ItemUses > 1 ? " x" + me.ItemUses : "") + "\nHAZIR"; second.color = me.Item == Item.None ? Ui.Soft : ModelFactory.ItemColors[(int)me.Item]; }
            }

            RefreshPrompt(hunter);
            RefreshDanger(hunter);
            RefreshMarkers(cam, hunter);
            if (BoardOpen) RefreshBoard();
        }

        void SetPrompt(string text, float fill)
        {
            promptBack.gameObject.SetActive(text != null);
            if (text == null) return;
            prompt.text = text;
            promptFill.rectTransform.sizeDelta = new Vector2(620f * Mathf.Clamp01(fill), 72);
        }

        void RefreshPrompt(bool hunter)
        {
            string e = touch ? "GÖREV'i basılı tut: " : "E'yi basılı tut: ";
            if (hunter)
            {
                if (me.SlowLeft > 0f) SetPrompt("Tuzağa yapıştın!", me.SlowLeft / GameConfig.TrapSlowTime);
                else if (me.Stun > 0f) SetPrompt(me.Stun <= 1.6f ? "Toparlanıyorsun..." : "Harf hapse gönderiliyor...", 1f - me.Stun / (GameConfig.CatchStun * sim.R.StunFactor));
                else if (me.Sabotaging) SetPrompt("Görevi bozuyorsun...", 1f - NearTask().Progress);
                else if (NearTask() != null && NearTask().Progress > 0f && NearTask().Workers == 0) SetPrompt("E'yi basılı tut: görevi boz", 1f - NearTask().Progress);
                else if (sim.Phase == Phase.HeadStart && !touch) SetPrompt("M: haritayı kuşbakışı gez", 0f);
                else if (Sense()) SetPrompt("Yakında bir kıpırtı var...", 0f);
                else if (sim.R.HasWord && sim.Prisoners.Count >= GameConfig.MinLettersToGuess && !BoardOpen) SetPrompt(touch ? "Kelimeyi tahmin edebilirsin: BULMACA" : "Kelimeyi tahmin edebilirsin: Tab", 0f);
                else SetPrompt(null, 0f);
                return;
            }
            if (me.Escaped) { SetPrompt("Kaçmayı başardın! Arkadaşlarını izliyorsun", 0f); return; }
            if (me.Rooted > 0f) { SetPrompt("Ağa takıldın!", me.Rooted / GameConfig.SnareRoot); return; }
            if (me.GateTime > 0f) { SetPrompt("Kapıdan kaçıyorsun, dayan!", me.GateTime / GameConfig.GateTime); return; }
            if (me.Caught)
            {
                if (Watching != null) SetPrompt("İzlenen: " + Watching.Letter + "  ·  " + (touch ? "YETENEK" : "sol tık") + ": sıradaki", sim.RescueProgress);
                else if (!me.SelfFreeUsed) SetPrompt((touch ? "GÖREV'e" : "E'ye") + " hızlı hızlı bas: kaç!", me.SelfFree);
                else SetPrompt((touch ? "YETENEK" : "Sol tık") + ": arkadaşlarını izle", sim.RescueProgress);
                return;
            }
            foreach (var t in sim.Tasks)
                if (t.Open && !t.Done && (t.Pos - me.Pos).magnitude < GameConfig.TaskRange) { SetPrompt(MiniGame.Has(t.Kind) ? (touch ? "GÖREV'e bas: " : "E'ye bas: ") + ModelFactory.TaskNames[(int)t.Kind] + " oyunu" : e + (t.Kind == TaskKind.Carry ? "çalıştır (pil getirirsen hızlanır)" : "kristali şarj et"), t.Progress); return; }
            if (sim.Prisoners.Count > 0 && (me.Pos - sim.Map.Jail).magnitude < GameConfig.RescueRange) { SetPrompt(e + sim.Prisoners[0].Letter + " harfini kurtar", sim.RescueProgress); return; }
            if (me.InHazard) { SetPrompt("Asit! Yavaşlıyorsun", 0f); return; }
            foreach (var p in sim.Map.Passages)
                if ((p - me.Pos).magnitude < GameConfig.PassageRange) { SetPrompt(me.PassageCooldown > 0f ? "Geçit " + Mathf.CeilToInt(me.PassageCooldown) + " sn sonra açılır" : touch ? "GÖREV'e bas: gizli geçit" : "E: gizli geçide gir", 0f); return; }
            SetPrompt(me.Revealed > 0f ? "Tarandın, saklanma işe yaramaz!" : me.Hidden ? "Gizlendin, kıpırdama" : me.Sneaking ? "Sessiz yürüyorsun" : null, 0f);
        }

        TaskStation NearTask() { foreach (var t in sim.Tasks) if (t.Open && !t.Done && (t.Pos - me.Pos).magnitude < GameConfig.TaskRange) return t; return null; }

        /// <summary>Avcı, çok yakındaki saklanmış harfi sezer ama yerini görmez.</summary>
        bool Sense() { foreach (var a in sim.Agents) if (a.Role == Role.Letter && a.Hidden && !a.Out && (a.Pos - me.Pos).magnitude < GameConfig.SenseRange) return true; return false; }

        /// <summary>0 güvende, 1 avcı dibinde; kalp atışı da bunu kullanır.</summary>
        public float Danger { get; private set; }

        void RefreshDanger(bool hunter)
        {
            float d = 99f;
            if (!hunter && !me.Out && sim.Phase == Phase.Hunt)
                foreach (var a in sim.Agents) if (a.Role == Role.Hunter) d = Mathf.Min(d, (a.Pos - me.Pos).magnitude);
            float k = Mathf.Clamp01((13f - d) / 11f);
            Danger = k;
            danger.color = new Color(0.9f, 0.1f, 0.1f, k * (0.13f + 0.07f * Mathf.Sin(Time.time * (5f + k * 9f))));
        }

        void RefreshMarkers(Camera cam, bool hunter)
        {
            int n = 0;
            if (Guide != null && Guide.Target.HasValue) Mark(cam, ref n, Guide.Target.Value, 2.6f, "BURAYA", Ui.Accent, true);
            if (sim.Final && (!hunter || (sim.Gate - me.Pos).magnitude < 200f)) Mark(cam, ref n, sim.Gate, 3.6f, "KAÇIŞ KAPISI", Ui.Green, true);
            if (!hunter && !me.Out)
                foreach (var c in sim.Parts)
                    if (!c.Done && c.Carrier == null && !sim.Tasks[c.Task].Done && (c.Pos - me.Pos).magnitude < 26f) Mark(cam, ref n, c.Pos, 1.2f, "Pil", ModelFactory.TaskColors[4], true);
            foreach (var a in sim.Agents) // konuşma balonları: yazılı mesajları yalnızca takım arkadaşı görür
            {
                if (a.EmoteLeft <= 0f || a.Emote <= 3 || a == me || a.Role != me.Role || a.Out || (a.Pos - me.Pos).magnitude > 45f) continue;
                Mark(cam, ref n, a.Pos, 2.9f, "<b>" + (hunter ? "" : a.Letter + ": ") + (hunter && a.Emote == 5 ? "Harf burada!" : EmoteNames[a.Emote]) + "</b>", Color.white, true);
            }
            for (int i = 0; i < sim.Tasks.Count; i++)
                if (sim.Tasks[i].Open && !sim.Tasks[i].Done) Mark(cam, ref n, sim.Tasks[i].Pos, 2.8f, ModelFactory.TaskNames[(int)sim.Tasks[i].Kind], ModelFactory.TaskColors[(int)sim.Tasks[i].Kind], true);
            if (!hunter && !me.Out && sim.Prisoners.Count > 0) Mark(cam, ref n, sim.Map.Jail, 5.4f, "Hapishane (" + sim.Prisoners.Count + ")", Ui.Accent, true);
            if (hunter && sim.RescueProgress > 0.05f) Mark(cam, ref n, sim.Map.Jail, 5.4f, "KAFES ALARMI!", Ui.Accent, true);
            if (hunter && !me.RadarOn)
                foreach (var a in sim.Agents) if (a.Role == Role.Letter && a.Revealed > 0f && !a.Out) Mark(cam, ref n, a.Pos, 1.2f, "HARF", Ui.Red, true);
            if (hunter && me.RadarOn)
                foreach (var a in sim.Agents)
                    if (a.Role == Role.Letter && !a.Out && (a.Pos - me.Pos).magnitude < GameConfig.RadarRange) Mark(cam, ref n, a.Pos, 1.2f, "HARF", Ui.Red, true);
            for (; n < markers.Count; n++) markers[n].gameObject.SetActive(false);
        }

        void Mark(Camera cam, ref int n, Vector2 pos, float height, string text, Color c, bool dist)
        {
            if (n == markers.Count)
            {
                var t = Ui.Label(markerRoot, Mid, Mid, Vector2.zero, new Vector2(300, 70), "", 25, Color.white);
                t.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, 0.85f);
                markers.Add(t);
            }
            var m = markers[n++];
            m.gameObject.SetActive(true);
            m.text = text + "\n" + Mathf.RoundToInt((pos - me.Pos).magnitude) + " m";
            m.color = c;
            var v = cam.WorldToViewportPoint(new Vector3(pos.x, height, pos.y));
            var p = new Vector2(v.x - 0.5f, v.y - 0.5f);
            if (v.z < 0f) { p = -p; p.y = -0.5f; if (Mathf.Abs(p.x) < 0.3f) p.x = p.x < 0 ? -0.45f : 0.45f; }
            var size = markerRoot.rect.size;
            p = new Vector2(p.x * size.x, p.y * size.y);
            p.x = Mathf.Clamp(p.x, -size.x / 2 + 110, size.x / 2 - 110);
            p.y = Mathf.Clamp(p.y, -size.y / 2 + 270, size.y / 2 - 190);
            m.rectTransform.anchoredPosition = p;
        }

        void RefreshBoard()
        {
            foreach (char raw in input.Typed)
            {
                char c = WordBank.Upper(raw, sim.Turkish);
                if (keys.ContainsKey(c)) Type(c);
            }
            if (input.Backspace) Erase();
            if (input.Enter) Submit();
            for (int i = 0; i < sim.Word.Length; i++) { slots[i].text = i < guess.Length ? guess[i].ToString() : sim.Known[i] ? sim.Word[i].ToString() : "_"; slots[i].color = i < guess.Length ? Color.white : sim.Known[i] ? Ui.Accent : Color.white; }
            string s = "";
            foreach (var p in sim.Prisoners) s += p.Letter + "  ";
            pool.text = s.Length == 0 ? "Henüz harf yakalanmadı" : "Yakalananlar:  <color=#FFC93C>" + s + "</color>";
            foreach (var kv in keys)
            {
                bool has = false;
                foreach (var p in sim.Prisoners) if (p.Letter == kv.Key) has = true;
                kv.Value.color = has ? new Color(0.85f, 0.6f, 0.1f) : Ui.Dim;
            }
            boardInfo.text = sim.GuessLock > 0 ? "Yanlış tahmin cezası: " + Mathf.CeilToInt(sim.GuessLock) + " sn" : "Dikkat: harflerin bazıları tuzak! Yanlış tahmin bir harfi serbest bırakır ama doğru yerdeki harfleri açar.";
        }
    }
}
