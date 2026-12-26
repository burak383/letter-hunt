using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    /// <summary>Oyunun giriş noktası. Sahnede bu bileşeni taşıyan tek nesne yeterlidir.</summary>
    public class GameManager : MonoBehaviour
    {
        [Tooltip("Bütün modellerin kopyaladığı malzeme (URP/Lit).")]
        public Material baseMaterial;
        [Tooltip("Gökyüzü (Skybox/Panoramic). Resmi oyun başlarken kodla boyanır.")]
        public Material skyMaterial;
        [Tooltip("0: her maçta farklı harita. Başka bir sayı: hep aynı harita.")]
        public int fixedSeed = 0;
        [Tooltip("Dokunmatik arayüzü bilgisayarda da göster (fare ile test için).")]
        public bool forceTouchUi = false;

        readonly GameInput input = new GameInput();
        readonly List<CharacterView> views = new List<CharacterView>();
        MatchSim sim;
        Agent me;
        Hud hud;
        Sfx sfx;
        Palette palette;
        CameraRig rig;
        Camera cam;
        ForestView forest;
        ItemView items;
        GameObject world;
        bool touch, inMenu;
        int caught, rescued, gained;
        Tutorial guide;
        GameObject dressRoom;
        int miniTask = -1;

        void Start()
        {
            Application.targetFrameRate = 60;
            touch = Application.isMobilePlatform || forceTouchUi;
            cam = Camera.main;
            if (cam == null)
            {
                var go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
                go.tag = "MainCamera";
                cam = go.GetComponent<Camera>();
            }
            cam.nearClipPlane = 0.12f;
            cam.fieldOfView = 62f;
            if (baseMaterial == null)
            {
                var sh = Shader.Find("Universal Render Pipeline/Lit");
                baseMaterial = new Material(sh != null ? sh : Shader.Find("Standard"));
            }
            ApplySettings();
            BuildScenery();
            rig = new CameraRig(cam.transform);
            sfx = new Sfx(gameObject);
            var ui = new GameObject("Arayuz", typeof(RectTransform));
            hud = ui.AddComponent<Hud>();
            hud.Build(input, touch);
            hud.OnPlay = Play;
            hud.OnMenu = OpenMenu;
            hud.OnMap = NextMap;
            hud.OnClass = () => { Save.Data.hunterClass = Save.Data.hunterClass >= 2 ? -1 : Save.Data.hunterClass + 1; Save.Write(); hud.SetClassLabel(Save.Data.hunterClass); };
            hud.OnTutorial = () => StartTutorial(Role.Letter);
            hud.Panels.OnSettings = ApplySettings;
            hud.Panels.OnWardrobe = ShowDressRoom;
            hud.Panels.OnClosed = () => { if (dressRoom != null) { Destroy(dressRoom); dressRoom = null; } if (inMenu) hud.MenuVisible(true); };
            hud.Mini.OnBeep = ok => { if (ok) sfx.Tick(); else sfx.Bad(); };
            hud.Mini.OnWin = () => { bool ok = sim.WinRound(me, miniTask); if (ok) { sfx.Good(); Reward(10); Quest(QuestType.Rounds); } return ok; };
            Save.Data.map = Mathf.Clamp(Save.Data.map, -1, 3);
            hud.SetMapLabel(Save.Data.map);
            hud.SetClassLabel(Save.Data.hunterClass);
            hud.OnGuess = w => sim.Guess(me, w);
            OpenMenu();
        }

        void OnDestroy() { input.Dispose(); Save.Write(); }
        void OnApplicationPause(bool paused) { if (paused) Save.Write(); }

        void ApplySettings()
        {
            ModelFactory.Detail = Save.Data.quality == 0 ? 0.35f : Save.Data.quality == 1 ? 0.65f : 1f;
            // URP şablonunda 0: mobil, son: PC kalitesi
            QualitySettings.SetQualityLevel(Save.Data.quality == 0 ? 0 : QualitySettings.names.Length - 1, true);
            Application.targetFrameRate = 60;
            if (sfx != null) sfx.Volumes();
        }

        void Reward(int xp) { if (sim.Training) return; Save.Data.xp += xp; gained += xp; }

        void Quest(QuestType t)
        {
            if (sim.Training) return;
            var done = Save.Progress(t);
            if (done != null) { hud.Toast(done, 4f); sfx.Good(); }
        }

        /// <summary>Kostüm odası: haritanın çok üstünde iki karakter ve kendi kamerası.</summary>
        void ShowDressRoom()
        {
            if (dressRoom != null) Destroy(dressRoom);
            hud.MenuVisible(false);
            dressRoom = new GameObject("KostumOdasi");
            var letter = new Agent { Id = 0, Role = Role.Letter, Letter = 'A', Pos = new Vector2(-2.1f, 0f), Y = 200f, Yaw = 180f };
            var hunter = new Agent { Id = 10, Role = Role.Hunter, Pos = new Vector2(-0.1f, 0f), Y = 200f, Yaw = 180f };
            CharacterView.Create(letter, dressRoom.transform, palette, Save.Data.hat).name = "Harf";
            CharacterView.Create(hunter, dressRoom.transform, palette, 0, Save.Data.outfit).name = "Avci";
            new MeshKit().Tube(new Vector3(-1.1f, 199.6f, 0), new Vector3(-1.1f, 200f, 0), 3f, 2.8f, ModelFactory.HunterCoat, 40).ToObject("Kursu", dressRoom.transform, palette);
        }

        /// <summary>Her maçta aynı kalan şeyler: ışık, gökyüzü, uzak orman ve dağlar. Bir kez kurulur.</summary>
        void BuildScenery()
        {
            var sun = RenderSettings.sun != null ? RenderSettings.sun : FindAnyObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(42f, -38f, 0f);
                sun.color = new Color(1f, 0.93f, 0.78f);
                sun.intensity = 1.55f;
                sun.shadowStrength = 0.82f;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.76f, 0.92f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.64f, 0.58f);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.42f, 0.28f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = ModelFactory.FogColor;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 420f;
            cam.farClipPlane = 420f;
            cam.backgroundColor = ModelFactory.FogColor;

            var sky = skyMaterial != null ? skyMaterial.shader : Shader.Find("Skybox/Panoramic");
            if (sky != null)
            {
                const int w = 1024, h = 512;
                var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
                var px = new Color[w * h];
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++) px[y * w + x] = ModelFactory.SkyColor((x + 0.5f) / w, (y + 0.5f) / h);
                t.SetPixels(px); t.Apply();
                var m = new Material(sky);
                m.SetTexture("_MainTex", t);
                RenderSettings.skybox = m;
                cam.clearFlags = CameraClearFlags.Skybox;
            }
        }

        readonly GameObject[] backdrops = new GameObject[4];

        /// <summary>Haritanın çevresini gösterir; ilk kullanımda kurar, sonra saklar.</summary>
        void ShowBackdrop(MapKind kind)
        {
            int k = (int)kind;
            if (backdrops[k] == null)
            {
                var kit = new MeshKit();
                ModelFactory.AddBackdrop(kit, ModelFactory.Detail, kind);
                backdrops[k] = kit.ToObject("Ufuk_" + kind, transform, new Palette(baseMaterial));
            }
            for (int i = 0; i < backdrops.Length; i++) if (backdrops[i] != null) backdrops[i].SetActive(i == k);
        }

        /// <summary>Menüdeki harita düğmesi: Rastgele > Orman > Şehir > Fabrika > Park.</summary>
        void NextMap()
        {
            Save.Data.map = Save.Data.map >= 3 ? -1 : Save.Data.map + 1;
            Save.Write();
            CreateWorld(null);
            hud.SetMapLabel(Save.Data.map);
        }

        void CreateWorld(Role? human, bool training = false)
        {
            if (world != null)
            {
                foreach (var f in world.GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
                Destroy(world);
            }
            if (palette != null) palette.Dispose();
            palette = new Palette(baseMaterial);
            views.Clear();
            world = new GameObject("Dunya");
            int seed = fixedSeed != 0 ? fixedSeed : System.Environment.TickCount & 0x7fffffff;
            var kind = training ? MapKind.Forest : Save.Data.map < 0 ? (MapKind)Random.Range(0, 4) : (MapKind)Save.Data.map;
            if (training) seed = 7;
            sim = new MatchSim(seed, human, kind, training ? HunterClass.Runner : Save.Data.hunterClass < 0 ? (HunterClass?)null : (HunterClass)Save.Data.hunterClass, Save.Data.skill, training);
            ShowBackdrop(kind);
            forest = ForestView.Create(sim, world.transform, palette);
            items = ItemView.Create(sim, world.transform, palette);
            foreach (var a in sim.Agents) views.Add(CharacterView.Create(a, world.transform, palette, a.Human ? Save.Data.hat : 0, a.Human ? Save.Data.outfit : 0));
            caught = rescued = gained = 0;
            guide = null; miniTask = -1;
        }

        /// <summary>Menünün arkasında botların kendi maçı oynar.</summary>
        void OpenMenu()
        {
            if (sim != null && sim.Training) { Save.Data.tutorialDone = true; Save.Write(); } // öğreticiden çıkan bir daha zorlanmaz
            inMenu = true;
            me = null;
            CreateWorld(null);
            hud.ShowMenu();
            sfx.Music(4);
        }

        /// <summary>İlk açılışta önce öğretici oynanır.</summary>
        void Play() { if (Save.Data.tutorialDone) StartMatch(); else StartTutorial(Role.Letter); }

        void StartTutorial(Role role)
        {
            inMenu = false;
            CreateWorld(role, true);
            me = sim.Agents.Find(a => a.Human);
            rig.Yaw = me.Yaw; rig.Pitch = 16f;
            hud.ShowMatch(sim, me);
            guide = hud.Guide = new Tutorial(sim, me, touch);
            hud.Toast(role == Role.Letter ? "Öğretici: harf nasıl oynanır?" : "Öğretici: avcı nasıl oynanır?", 3f);
            sfx.Music(0);
        }

        void TickTutorial(float dt)
        {
            if (guide == null) return;
            if (guide.Tick(dt)) sfx.Good();
            if (!guide.Finished) return;
            if (me.Role == Role.Letter) { StartTutorial(Role.Hunter); return; }
            if (!Save.Data.tutorialDone) Save.Data.xp += 150; // ilk kez bitirme ödülü
            Save.Data.tutorialDone = true;
            Save.Write();
            OpenMenu();
        }

        void StartMatch()
        {
            var role = Random.value < GameConfig.HunterChance ? Role.Hunter : Role.Letter;
            inMenu = false;
            CreateWorld(role);
            me = sim.Agents.Find(a => a.Human);
            rig.Yaw = me.Yaw; rig.Pitch = 16f;
            hud.ShowMatch(sim, me);
            sfx.Music((int)sim.Map.Kind);
            hud.Toast(MapNames.All[(int)sim.Map.Kind] + "\n" + (role == Role.Letter ? "Sen " + me.Letter + " harfisin! " + (sim.Map.Kind == MapKind.Factory ? "Kutu yığınına" : sim.Map.Kind == MapKind.Park ? "Çalıya ya da balonlara" : "Çalıya") + " gir ve kıpırdama, avcılar 30 sn sonra geliyor" : "Avcısın! 30 saniye sonra serbest kalacaksın"), 6f);
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            input.Poll();
            // Tıklanan düğme seçili kalmasın; yoksa Enter/Boşluk ona bir daha basar
            var es = UnityEngine.EventSystems.EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
            if (inMenu) { MenuCamera(dt); return; }

            if (input.Menu) hud.TogglePause();
            if (input.Board) hud.ToggleBoard();
            bool over = sim.Phase == Phase.Over;
            bool free = !hud.BoardOpen && !hud.Paused && !over && !hud.Mini.IsOpen;
            if (!touch)
            {
                Cursor.lockState = free ? CursorLockMode.Locked : CursorLockMode.None;
                Cursor.visible = !free;
            }

            if (!hud.Paused && !over)
            {
                var cmd = new PlayerInput();
                if (free)
                {
                    rig.Look(input.Look * (Save.Data.look / 5f));
                    cmd.Emote = input.Emote;
                    cmd.Move = rig.ToWorld(input.Move);
                    cmd.Sprint = input.Sprint; cmd.Jump = input.Jump; cmd.Use = input.Use; cmd.Catch = input.Catch; cmd.Ability = input.Ability; cmd.Second = input.Second; cmd.Boost = input.Boost;
                    if (cmd.Catch && me.Role == Role.Hunter && me.CatchCooldown <= 0f && me.Stun <= 0f && sim.Phase == Phase.Hunt) me.Yaw = rig.Yaw;
                }
                TickMiniGame(dt, ref cmd);
                me.Input = cmd;
                sim.Tick(dt);
            }
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, me.SpeedLeft > 0f && !me.Caught ? 66f : 62f, 1f - Mathf.Exp(-7f * dt)); // hızlanınca görüş açılır
            hud.Refresh(cam, dt); // bulmaca paneli tahmini burada gönderir
            sfx.Footsteps(hud.Paused ? 0f : dt, me.Out || over ? 0f : me.Vel.magnitude, me.Grounded, me.Power == Power.Silent);
            sfx.Heartbeat(dt, over || hud.Paused ? 0f : hud.Danger);
            HandleEvents();
            TickTutorial(dt);
            if (inMenu) return;
            var target = new Vector3(me.Pos.x, me.Y, me.Pos.y);
            // Hapisteyken kafesin dışından bak
            rig.Follow(me.Caught ? new Vector3(0, 1f, 0) : target, me.Role == Role.Hunter ? 2.0f : 1.55f, me.Out ? null : sim.Map, dt);
            if (me.Out) { rig.Look(new Vector2(dt * 6f, 0)); cam.transform.position -= cam.transform.forward * 5f; }
            Draw(dt, me.Role, target);
        }

        void MenuCamera(float dt)
        {
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            if (dressRoom != null)
            {
                cam.transform.position = new Vector3(0.9f, 201.6f, -5.6f);
                cam.transform.rotation = Quaternion.Euler(5f, 0f, 0f);
                foreach (var v in dressRoom.GetComponentsInChildren<CharacterView>()) { v.Agent.Yaw = 180f + Mathf.Sin(Time.time * 0.8f) * 32f; v.Refresh(dt, true, cam.transform.position); }
                return;
            }
            sim.Tick(dt);
            if (sim.Phase == Phase.Over) { CreateWorld(null); return; }
            foreach (var e in sim.Events)
                if (e.Kind == EventKind.Caught) PlaySwing(e.Who); else if (e.Kind == EventKind.Scan) items.Pulse(e.Who.Pos, sim.ScanRadiusOf(e.Who));
            sim.Events.Clear();
            float t = Time.time * 0.05f;
            cam.transform.position = new Vector3(Mathf.Sin(t) * 26f, 15f, Mathf.Cos(t) * 26f);
            cam.transform.LookAt(new Vector3(0, 1f, 0));
            Draw(dt, Role.Letter, new Vector3(99, 0, 99));
        }

        void Draw(float dt, Role side, Vector3 focus)
        {
            foreach (var v in views) v.Refresh(hud.Paused ? 0f : dt, v.Agent.Role == side, cam.transform.position);
            forest.Refresh(focus);
            items.Refresh(hud.Paused ? 0f : dt, side == Role.Hunter, cam.transform.position, me);
        }

        /// <summary>E'ye basınca görevin mini oyununu açar; açıkken görev de kendi hızında ilerler.</summary>
        void TickMiniGame(float dt, ref PlayerInput cmd)
        {
            if (!hud.Mini.IsOpen)
            {
                if (!input.UsePressed || me.Role != Role.Letter || me.Out || hud.BoardOpen) return;
                miniTask = sim.Tasks.FindIndex(t => t.Open && !t.Done && MiniGame.Has(t.Kind) && (t.Pos - me.Pos).magnitude < GameConfig.TaskRange);
                if (miniTask < 0) return;
                hud.Mini.Open(sim.Tasks[miniTask].Kind);
                return;
            }
            var task = sim.Tasks[miniTask];
            // Yürümeye başlayınca, yakalanınca ya da görev bitince kapanır
            if (me.Out || task.Done || (task.Pos - me.Pos).magnitude > GameConfig.TaskRange || input.Move.magnitude > 0.5f || input.UsePressed) { hud.Mini.Close(); return; }
            cmd.Use = true;
            hud.Mini.Tick(dt, task.Progress, input);
        }

        void PlaySwing(Agent victim)
        {
            CharacterView best = null; float bd = 1e9f;
            foreach (var v in views)
                if (v.Agent.Role == Role.Hunter && v.Agent.Stun > GameConfig.CatchStun - 0.2f && v.Agent.CatchCooldown < bd) { bd = v.Agent.CatchCooldown; best = v; }
            if (best != null) best.PlayCatch();
        }

        void HandleEvents()
        {
            bool hunter = me.Role == Role.Hunter;
            // Döngü sırasında yeni olay eklenmesin diye önce kopyalıyoruz
            var list = sim.Events.ToArray();
            sim.Events.Clear();
            foreach (var e in list)
                switch (e.Kind)
                {
                    case EventKind.HuntersReleased: hud.Toast("AVCILAR SERBEST!"); sfx.Horn(); break;
                    case EventKind.TaskOpened: if (!sim.Training) hud.Toast("Yeni görev: " + ModelFactory.TaskNames[(int)sim.Tasks[e.Index].Kind] + (hunter ? " (harfler oraya gelecek)" : "")); sfx.Tick(); break;
                    case EventKind.TaskDone: hud.Toast(ModelFactory.TaskNames[(int)sim.Tasks[e.Index].Kind] + " görevi tamamlandı!"); if (!hunter && (sim.Tasks[e.Index].Pos - me.Pos).magnitude < 4f) Reward(20); if (hunter) sfx.Bad(); else sfx.Good(); break;
                    case EventKind.Caught:
                        caught++;
                        PlaySwing(e.Who);
                        sfx.Pop();
                        if (e.Index == me.Id) { Reward(15); Quest(QuestType.Catch); }
                        hud.Toast(e.Who == me ? "Yakalandın! Kurtarılmayı bekle" : e.Who.Letter + " yakalandı");
                        if (hunter) sfx.Good(); else sfx.Bad();
                        break;
                    case EventKind.Rescued:
                        rescued++;
                        if (e.Index == me.Id) { Reward(25); Quest(QuestType.Rescue); }
                        if (e.Who == me) { rig.Yaw = me.Yaw; hud.Toast("Kurtarıldın, kaç!"); } else hud.Toast(e.Who.Letter + " kurtarıldı!");
                        if (hunter) sfx.Bad(); else sfx.Good();
                        break;
                    case EventKind.WrongWord:
                        hud.Toast("\"" + e.Text + "\" yanlış! " + e.Who.Letter + " serbest kaldı", 4f);
                        if (hunter) sfx.Bad(); else sfx.Good();
                        break;
                    case EventKind.CatchMiss:
                        foreach (var v in views) if (v.Agent == e.Who) v.PlayCatch();
                        if (e.Who == me) sfx.Whoosh();
                        break;
                    case EventKind.ItemTaken: if (e.Who == me) { hud.Toast(ModelFactory.ItemNames[e.Index] + " aldın!", 2f); sfx.Good(); } break;
                    case EventKind.ItemUsed: if (e.Who == me) { hud.Toast(ModelFactory.ItemNames[e.Index] + (e.Index == (int)Item.Trap ? " kuruldu" : " kullanıldı"), 2f); sfx.Whoosh(); Quest(QuestType.Items); lastTrick = Time.time; } break;
                    case EventKind.Boost:
                        if (e.Who == me) sfx.Whoosh();
                        else if (!hunter && !me.Caught && (e.Who.Pos - me.Pos).magnitude < 14f) { hud.Toast("Avcı hızlandı, kaç!", 2f); sfx.Bad(); }
                        break;
                    case EventKind.Trapped:
                        if (e.Who == me) { hud.Toast("Tuzağa bastın, yavaşladın!"); sfx.Bad(); } else if (!hunter) { hud.Toast("Bir avcı tuzağa bastı!"); sfx.Good(); if (Time.time - lastTrick < 60f) { Reward(15); Quest(QuestType.Trick); } }
                        break;
                    case EventKind.DecoyPopped:
                        foreach (var v in views) if (v.Agent == e.Who) v.PlayCatch();
                        if (e.Who == me) { hud.Toast("Bu " + e.Text + " sahteymiş!"); sfx.Bad(); } else if (!hunter) { hud.Toast("Avcı sahte harfe kandı!"); sfx.Good(); if (e.Text == me.Letter.ToString()) { Reward(15); Quest(QuestType.Trick); } }
                        break;
                    case EventKind.Passage: if (e.Who == me) { rig.Yaw = Mathf.Atan2(-me.Pos.x, -me.Pos.y) * Mathf.Rad2Deg; hud.Toast("Gizli geçitten çıktın", 2f); sfx.Whoosh(); } break;
                    case EventKind.Scan:
                        items.Pulse(e.Who.Pos, sim.ScanRadiusOf(e.Who));
                        if (e.Who == me) { hud.Toast(e.Index > 0 ? "Tarama: " + e.Index + " harf bulundu!" : "Tarama: burada kimse yok", 2f); sfx.Horn(); }
                        else if (!hunter && me.Revealed > 0f) { hud.Toast("Tarandın, avcılar seni görüyor!"); sfx.Bad(); }
                        break;
                    case EventKind.FinalMinute:
                        hud.Toast(hunter ? "SON DAKİKA! Kaçış kapısı açıldı, " + GameConfig.EscapesToWin + " harf kaçarsa kaybedersin" : "SON DAKİKA! Yeşil kapıya koş, " + GameConfig.EscapesToWin + " harf kaçarsa kazanırsınız", 5f);
                        sfx.Horn(); sfx.Hurry(true);
                        break;
                    case EventKind.Escaped:
                        hud.Toast(e.Who == me ? "KAÇTIN!" : e.Who.Letter + " kapıdan kaçtı! (" + sim.Escapes + "/" + GameConfig.EscapesToWin + ")");
                        if (e.Who == me) { Reward(40); Quest(QuestType.Escape); }
                        if (hunter) sfx.Bad(); else sfx.Good();
                        break;
                    case EventKind.Emote:
                        if (e.Who == me) { if (e.Index > 3) hud.Toast("Takımına: " + (hunter && e.Index == 5 ? "Harf burada!" : Hud.EmoteNames[e.Index]), 1.5f); }
                        else if (e.Index > 3 && e.Who.Role == me.Role && (e.Who.Pos - me.Pos).magnitude < 25f) sfx.Pop();
                        break;
                    case EventKind.SnareSet: if (e.Who == me) { hud.Toast("Ağ kuruldu", 1.5f); sfx.Snap(); } break;
                    case EventKind.Snared:
                        if (e.Who == me) { hud.Toast("Ağa takıldın!"); sfx.Snap(); } else if (hunter) { hud.Toast(e.Who.Letter + " ağa takıldı, koş!"); sfx.Good(); }
                        break;
                    case EventKind.PartTaken: if (e.Who == me) { hud.Toast("Pili aldın, görev noktasına götür", 3f); sfx.Good(); } break;
                    case EventKind.PartDelivered: if (e.Who == me) { hud.Toast("Pil takıldı! +%25"); sfx.Good(); Reward(15); } break;
                    case EventKind.WordSolved: if (hunter) { Reward(60); Quest(QuestType.Solve); } break;
                    case EventKind.HintLetter: if (hunter) { hud.Toast("Yeni ipucu: kelimenin " + (e.Index + 1) + ". harfi açıldı", 4f); sfx.Good(); } break;
                    case EventKind.Radar: if (e.Who == me) sfx.Tick(); break;
                    case EventKind.Invisible: if (e.Who == me) sfx.Whoosh(); break;
                }
            if (sim.Training) return; // öğreticide sonuç ekranı yok
            if (sim.Phase == Phase.Over && !resultShown)
            {
                resultShown = true;
                bool won = sim.Winner == me.Role;
                int before = Save.Level;
                hud.Mini.Close();
                Reward(won ? 150 : 50);
                Save.Data.matches++;
                if (won) Save.Data.wins++;
                Save.LearnWord(sim.Word);
                string quest = Save.Progress(QuestType.Play);
                if (won) quest = Save.Progress(QuestType.Win) ?? quest;
                Save.Write();
                hud.ShowResult(caught, rescued, "+" + gained + " XP" + (Save.Level > before ? "   ·   SEVİYE ATLADIN: " + Save.Level + "!" : "") + (quest != null ? "\n" + quest : ""));
                sfx.Hurry(false);
                sfx.End(won);
            }
            else if (sim.Phase != Phase.Over) resultShown = false;
        }
        float lastTrick = -99f;
        bool resultShown;
    }
}
