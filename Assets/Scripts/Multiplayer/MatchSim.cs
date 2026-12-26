using System.Collections.Generic;
using UnityEngine;

namespace LetterHunt
{
    public enum Role { Letter, Hunter }
    public enum Phase { HeadStart, Hunt, Over }
    public enum EventKind { HuntersReleased, Caught, Rescued, TaskOpened, TaskDone, WrongWord, WordSolved, TimeUp, Radar, Invisible, CatchMiss, ItemTaken, ItemUsed, Boost, Trapped, DecoyPopped, Passage, Scan, HintLetter, FinalMinute, Escaped, SnareSet, Snared, PartTaken, PartDelivered, RoundWon, Emote, Infected, ShieldBroken, SelfFreed, HintBought }
    public enum HunterClass { Runner, Tracker, Trapper }
    public enum TaskKind { Crystal, Wires, Code, Timing, Carry }
    public enum Item { None, Speed, Energy, Trap, Decoy, Smoke, Shield, Orb, Pad }
    public enum GuessResult { Correct, Wrong, NeedMoreLetters, Locked, NotAllowed }

    public struct GameEvent { public EventKind Kind; public Agent Who; public int Index; public string Text; }

    /// <summary>Bir oyuncunun tek karelik girdisi. Online sürümde ağdan gidecek tek şey bu olacak.</summary>
    public struct PlayerInput
    {
        public Vector2 Move;      // dünya yönünde, uzunluğu en fazla 1
        public bool Sneak, Sprint, Jump, Use, Catch, Ability, Second, Boost;
        public int Emote; // 1-6; 0: yok
        // Second: harfte eşya, avcıda alan taraması
    }

    public class Agent
    {
        public int Id;
        public Role Role;
        public char Letter;
        public string Name;
        public bool Human;
        public Vector2 Pos, Vel;
        public float Y, VelY, Yaw;
        public float Stamina;
        public bool Exhausted, Sprinting, Grounded = true;
        public bool Caught, Hidden, Working, InHazard, Sneaking, Paired, Sabotaging, Infected, UseHeld, SelfFreeUsed;
        public float Shield, SelfFree;
        public int MissStreak;
        // Maç sonu ödülleri için sayaçlar
        public int Catches, Rescues; public float HiddenTime, WorkTime, Distance;
        public bool Vowel { get { return "AEIİOÖUÜ".IndexOf(Letter) >= 0; } }
        public Item Item;
        public HunterClass Class;
        public Power Power;
        public bool Escaped;
        /// <summary>Oyun dışında mı: hapiste ya da kaçış kapısından çıkmış.</summary>
        public bool Out { get { return Caught || Escaped; } }
        public int ItemUses, Part = -1, Emote;
        public float Rooted, EmoteLeft, EmoteCooldown, GateTime;
        public float SpeedLeft, SlowLeft, Revealed, ScanCooldown, BoostCooldown, PassageCooldown, TrackDistance;
        public float Stun, Immune, AbilityLeft, AbilityCooldown, CatchCooldown, StillTime;
        public PlayerInput Input;
        public float MaxStamina { get { return Role == Role.Letter ? GameConfig.LetterStamina + (Power == Power.Marathon ? GameConfig.PowerStamina : 0f) : GameConfig.HunterStamina + (Class == HunterClass.Runner ? GameConfig.RunnerStamina : 0f); } }
        public bool Invisible { get { return Role == Role.Letter && AbilityLeft > 0f; } }
        public bool RadarOn { get { return Role == Role.Hunter && AbilityLeft > 0f; } }
    }

    public class ItemBox { public Vector2 Pos; public float Respawn; public bool Ready { get { return Respawn <= 0f; } } }
    public class Trap { public Vector2 Pos; }
    public class Smoke { public Vector2 Pos; public float Life; }
    public class Decoy { public Agent Body; public float Life; public Vector2 Dir; }
    public class CarryPart { public Vector2 Pos; public int Task; public Agent Carrier; public bool Done; }
    public struct Track { public Vector2 Pos; public float Yaw, Age; }

    public class TaskStation { public Vector2 Pos; public float Progress; public bool Open, Done; public int Workers; public TaskKind Kind; public float RoundWait; }

    /// <summary>
    /// Maçın bütün kuralları. Unity sahnesine hiç dokunmaz; bu yüzden ileride olduğu gibi sunucuda çalıştırılabilir.
    /// </summary>
    public class MatchSim
    {
        public readonly ForestLayout Map;
        public readonly NavGrid Nav;
        public readonly System.Random Rng;
        public readonly List<Agent> Agents = new List<Agent>();
        public readonly List<TaskStation> Tasks = new List<TaskStation>();
        public readonly List<Agent> Prisoners = new List<Agent>(); // yakalanma sırasıyla
        public readonly List<GameEvent> Events = new List<GameEvent>();
        public readonly List<ItemBox> Boxes = new List<ItemBox>();
        public readonly List<Trap> Traps = new List<Trap>();
        public readonly List<Decoy> Decoys = new List<Decoy>();
        public readonly List<Smoke> Smokes = new List<Smoke>();
        public readonly List<Vector2> Pads = new List<Vector2>();
        public readonly Rules R;
        public readonly bool Turkish;
        /// <summary>Avcılara açılmış harf yerleri (ipucu, satın alma ya da yanlış tahminde doğru yer).</summary>
        public readonly bool[] Known;
        public readonly List<Track> Tracks = new List<Track>();
        public int LetterScore { get; private set; }
        public int HunterScore { get; private set; }
        /// <summary>Maçın yarısında avcılara gösterilen harfin yeri; henüz açılmadıysa -1.</summary>
        public int HintIndex { get; private set; }
        public readonly List<Vector2> Snares = new List<Vector2>();
        public readonly List<CarryPart> Parts = new List<CarryPart>();
        public bool Final { get; private set; }
        public Vector2 Gate { get; private set; }
        public int Escapes { get; private set; }
        public readonly bool Training;
        public readonly int Skill;
        readonly Role? humanRole;
        public readonly string Word, Clue;
        public Phase Phase { get; private set; }
        public Role Winner { get; private set; }
        public string WinReason { get; private set; }
        public float Time { get; private set; }
        public float RescueProgress { get; private set; }
        public float GuessLock { get; private set; }
        public int TasksDone { get; private set; }
        public float TimeLeft { get { return Mathf.Max(0f, R.MatchTime - Time); } }

        readonly List<BotBrain> bots = new List<BotBrain>();
        float botGuessTimer;

        /// <param name="human">İnsan oyuncunun takımı; null ise herkes bot (denge testi).</param>
        public MatchSim(int seed, Role? human, MapKind map = MapKind.Forest, HunterClass? hunterClass = null, int skill = 1, bool training = false, GameMode mode = GameMode.Classic, bool turkish = false)
        {
            R = Rules.Of(training ? GameMode.Classic : mode); Turkish = turkish;
            Training = training; Skill = skill; humanRole = human;
            Rng = new System.Random(seed);
            Map = new ForestLayout(seed, map);
            Nav = new NavGrid(Map);
            var entry = WordBank.Pick(Rng, turkish, R.MinWord, R.MaxWord);
            Word = entry.Word; Clue = entry.Clue; Known = new bool[Word.Length];

            var letters = WordBank.DealLetters(Word, R.LetterCount, Rng, turkish);
            for (int i = 0; i < R.LetterCount; i++)
                Spawn(Role.Letter, letters[i], Map.LetterSpawns[i], human == Role.Letter && i == 0);
            for (int i = 0; i < R.HunterCount; i++)
                Spawn(Role.Hunter, ' ', new Vector2(i == 0 ? -4.2f : 4.2f, 0f), human == Role.Hunter && i == 0);
            HintIndex = -1;
            var first = hunterClass ?? (HunterClass)Rng.Next(3);
            Agents[R.LetterCount].Class = first;
            if (R.HunterCount > 1) Agents[R.LetterCount + 1].Class = (HunterClass)(((int)first + 1 + Rng.Next(2)) % 3);
            foreach (var a in Agents) a.Stamina = a.MaxStamina;
            foreach (var p in Map.ItemSpots) Boxes.Add(new ItemBox { Pos = p });
            foreach (var p in Map.Stations) Tasks.Add(new TaskStation { Pos = p });
            for (int i = 0; i < Tasks.Count; i++) Tasks[i].Kind = (TaskKind)i;
            for (int i = Tasks.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = Tasks[i].Kind; Tasks[i].Kind = Tasks[j].Kind; Tasks[j].Kind = t; }
            if (training) Phase = Phase.Hunt;
            // Görevlerin açılma sırası her maçta değişsin
            for (int i = Tasks.Count - 1; i > 0; i--) { int j = Rng.Next(i + 1); var t = Tasks[i]; Tasks[i] = Tasks[j]; Tasks[j] = t; }
        }

        void Spawn(Role role, char letter, Vector2 pos, bool human)
        {
            var a = new Agent { Id = Agents.Count, Role = role, Letter = letter, Pos = pos, Human = human };
            a.Name = human ? "Sen" : role == Role.Letter ? letter.ToString() : "Avcı " + (Agents.Count - R.LetterCount + 1);
            if (role == Role.Letter) a.Power = LetterPowers.Of(letter);
            a.Yaw = Mathf.Atan2(pos.x, pos.y) * Mathf.Rad2Deg;
            Agents.Add(a);
            if (!human && !Training) bots.Add(new BotBrain(this, a));
        }

        void Emit(EventKind k, Agent who = null, int index = 0, string text = null)
        {
            Events.Add(new GameEvent { Kind = k, Who = who, Index = index, Text = text });
        }

        public void Tick(float dt)
        {
            if (Phase == Phase.Over) return;
            if (!Training) Time += dt;
            GuessLock = Mathf.Max(0f, GuessLock - dt);
            if (Phase == Phase.HeadStart && Time >= R.HeadStart) { Phase = Phase.Hunt; Emit(EventKind.HuntersReleased); }

            if (R.HasWord && HintIndex < 0 && Time >= R.MatchTime / 2f) { HintIndex = Rng.Next(Word.Length); Known[HintIndex] = true; Emit(EventKind.HintLetter, null, HintIndex); }

            if (R.HasGate && !Final && !Training && TimeLeft <= GameConfig.FinalTime) StartFinal();
            foreach (var b in bots) b.Think(dt);
            foreach (var a in Agents) Move(a, dt);
            TickItems(dt);
            TickTasks(dt);
            TickRescue(dt);
            if (Phase != Phase.Over && Final) TickGate(dt);
            if (Phase != Phase.Over && R.HasWord) TickBotGuess(dt);
            if (Phase != Phase.Over && R.CatchAll && !Agents.Exists(a => a.Role == Role.Letter && !a.Out)) End(Role.Hunter, R.Infection ? "Bütün harfler avcıya dönüştü!" : "Bütün harfler yakalandı!");
            if (Phase != Phase.Over && Time >= R.MatchTime)
            {
                Emit(EventKind.TimeUp);
                End(Role.Letter, R.HasWord ? "Süre doldu, kelime çözülemedi!" : "Süre doldu, harfler dayandı!");
            }
        }

        void Move(Agent a, float dt)
        {
            var inp = a.Input;
            a.Immune = Mathf.Max(0f, a.Immune - dt);
            a.AbilityLeft = Mathf.Max(0f, a.AbilityLeft - dt);
            a.AbilityCooldown = Mathf.Max(0f, a.AbilityCooldown - dt);
            a.CatchCooldown = Mathf.Max(0f, a.CatchCooldown - dt);
            a.Stun = Mathf.Max(0f, a.Stun - dt);
            a.SpeedLeft = Mathf.Max(0f, a.SpeedLeft - dt);
            a.SlowLeft = Mathf.Max(0f, a.SlowLeft - dt);
            a.Revealed = Mathf.Max(0f, a.Revealed - dt);
            a.ScanCooldown = Mathf.Max(0f, a.ScanCooldown - dt);
            a.PassageCooldown = Mathf.Max(0f, a.PassageCooldown - dt);
            a.BoostCooldown = Mathf.Max(0f, a.BoostCooldown - dt * (Final ? 1.6f : 1f));
            a.Rooted = Mathf.Max(0f, a.Rooted - dt);
            a.EmoteLeft = Mathf.Max(0f, a.EmoteLeft - dt);
            a.EmoteCooldown = Mathf.Max(0f, a.EmoteCooldown - dt);
            if (inp.Emote > 0 && a.EmoteCooldown <= 0f && !a.Escaped)
            {
                a.Emote = inp.Emote; a.EmoteLeft = 2.5f; a.EmoteCooldown = 3f;
                Emit(EventKind.Emote, a, inp.Emote);
            }
            a.Shield = Mathf.Max(0f, a.Shield - dt);
            TickSelfFree(a, inp.Use, dt);
            bool frozen = a.Out || a.Stun > 0f || (a.Role == Role.Hunter && Phase == Phase.HeadStart);
            if (frozen) { a.Vel = Vector2.zero; a.Sprinting = false; a.Working = a.Hidden = a.Sneaking = a.Paired = a.Sabotaging = false; return; }

            var mv = inp.Move.sqrMagnitude > 1f ? inp.Move.normalized : inp.Move;
            bool moving = mv.sqrMagnitude > 0.01f;
            a.Sneaking = inp.Sneak && a.Role == Role.Letter;
            a.Sprinting = inp.Sprint && !a.Sneaking && moving && !a.Exhausted;
            if (a.Sprinting)
            {
                a.Stamina -= dt;
                if (a.Stamina <= 0f) { a.Stamina = 0f; a.Exhausted = true; }
            }
            else
            {
                a.Stamina = Mathf.Min(a.MaxStamina, a.Stamina + dt * GameConfig.StaminaRegen * (a.Paired ? GameConfig.PairRegen : 1f));
                if (a.Exhausted && a.Stamina > a.MaxStamina * 0.3f) a.Exhausted = false;
            }
            bool letter = a.Role == Role.Letter;
            float speed = a.Sprinting ? (letter ? GameConfig.LetterSprint : GameConfig.HunterSprint) : (letter ? GameConfig.LetterWalk : GameConfig.HunterWalk);
            if (a.Sneaking) speed = GameConfig.SneakSpeed;
            speed *= R.Speed * (letter ? 1f : a.Infected ? R.InfectedSpeed : R.HunterSpeed);
            a.Paired = false;
            if (letter) foreach (var o in Agents) if (o != a && o.Role == Role.Letter && !o.Out && (o.Pos - a.Pos).sqrMagnitude < GameConfig.PairRange * GameConfig.PairRange) { a.Paired = true; break; }
            if (letter && a.Vowel) a.AbilityCooldown = Mathf.Max(0f, a.AbilityCooldown - dt * GameConfig.VowelBonus);
            if (!letter && R.HunterCooldown < 1f) { float extra = dt * (1f / R.HunterCooldown - 1f); a.AbilityCooldown = Mathf.Max(0f, a.AbilityCooldown - extra); a.BoostCooldown = Mathf.Max(0f, a.BoostCooldown - extra); a.ScanCooldown = Mathf.Max(0f, a.ScanCooldown - extra); }
            if (letter && a.Immune > 0f) speed *= 1.15f;
            if (a.SpeedLeft > 0f) speed *= letter ? GameConfig.SpeedBoost : GameConfig.HunterBoost;
            if (a.SlowLeft > 0f) speed *= GameConfig.TrapSlow;
            if (a.Power == Power.Swift && letter) speed *= GameConfig.PowerSpeed;
            if (Final && !letter) speed *= GameConfig.FinalHunterSpeed;
            if (humanRole.HasValue && humanRole.Value != a.Role) speed *= GameConfig.SkillSpeed[Skill];
            if (a.Rooted > 0f) speed = 0f;
            if (!letter && a.CatchCooldown > 0f) speed *= 0.55f; // ıskalayan avcı kısa süre yavaşlar
            a.InHazard = a.Y < 0.4f && Map.InHazard(a.Pos);
            if (a.InHazard) speed *= GameConfig.HazardSlow;
            a.Vel = Vector2.Lerp(a.Vel, mv * speed, 1f - Mathf.Exp(-14f * dt));
            var before = a.Pos;
            a.Pos = Map.Resolve(a.Pos + (a.Y < 0.3f ? a.Vel + Map.PushAt(a.Pos) : a.Vel) * dt, a.Y);
            if (moving) a.Yaw = Mathf.MoveTowardsAngle(a.Yaw, Mathf.Atan2(mv.x, mv.y) * Mathf.Rad2Deg, 720f * dt);

            if (inp.Jump && a.Grounded) { a.VelY = GameConfig.JumpSpeed * (letter && a.Power == Power.Jump ? GameConfig.PowerJump : 1f); a.Grounded = false; }
            float ground = Map.GroundAt(a.Pos, a.Y);
            if (a.Grounded && a.Y > ground + 0.01f) a.Grounded = false;
            if (!a.Grounded)
            {
                a.VelY -= GameConfig.Gravity * R.Gravity * dt;
                a.Y += a.VelY * dt;
                if (a.Y <= ground && a.VelY <= 0f) { a.Y = ground; a.VelY = 0f; a.Grounded = true; }
            }

            if (letter && a.Grounded)
                foreach (var p in Pads) if ((p - a.Pos).sqrMagnitude < 0.8f) { a.VelY = GameConfig.PadJump; a.Grounded = false; break; }
            a.Distance += (a.Pos - before).magnitude;
            a.StillTime = (a.Pos - before).magnitude < 0.6f * dt ? a.StillTime + dt : 0f;
            a.Hidden = letter && a.StillTime > 0.4f && a.Grounded && Map.InBush(a.Pos);

            if (a.Hidden) a.HiddenTime += dt;
            if (inp.Ability && !letter && a.Class == HunterClass.Trapper)
            {
                if (a.AbilityCooldown <= 0f)
                {
                    a.AbilityCooldown = GameConfig.SnareCooldown;
                    if (Snares.Count >= GameConfig.MaxSnares) Snares.RemoveAt(0);
                    Snares.Add(a.Pos);
                    Emit(EventKind.SnareSet, a);
                }
            }
            else if (inp.Ability && a.AbilityCooldown <= 0f)
            {
                a.AbilityLeft = letter ? GameConfig.InvisibleTime + (a.Power == Power.Invisible ? GameConfig.PowerInvisible : 0f) : GameConfig.RadarTime;
                a.AbilityCooldown = letter ? GameConfig.InvisibleCooldown : GameConfig.RadarCooldown * (a.Class == HunterClass.Tracker ? GameConfig.TrackerRadarFactor : 1f);
                Emit(letter ? EventKind.Invisible : EventKind.Radar, a);
            }
            if (!letter && inp.Boost && a.BoostCooldown <= 0f)
            {
                a.SpeedLeft = GameConfig.HunterBoostTime;
                a.BoostCooldown = GameConfig.HunterBoostCooldown * (a.Class == HunterClass.Runner ? GameConfig.RunnerBoostFactor : 1f);
                a.Exhausted = false; a.Stamina = Mathf.Max(a.Stamina, GameConfig.HunterBoostTime); // hızlanırken nefesi yetsin
                Emit(EventKind.Boost, a);
            }
            if (inp.Second) { if (letter) UseItem(a); else Scan(a); }
            if (letter && inp.Use && a.PassageCooldown <= 0f) TryPassage(a);
            if (letter && a.Sprinting && a.Grounded && a.Power != Power.Silent)
            {
                a.TrackDistance += (a.Pos - before).magnitude;
                if (a.TrackDistance > GameConfig.TrackStep) { a.TrackDistance = 0f; Tracks.Add(new Track { Pos = a.Pos, Yaw = a.Yaw }); }
            }
            if (!letter && inp.Catch && a.CatchCooldown <= 0f) TryCatch(a);
        }

        void TryCatch(Agent h)
        {
            h.CatchCooldown = GameConfig.CatchCooldown;
            Agent best = null; float bd = GameConfig.CatchRange;
            var fwd = new Vector2(Mathf.Sin(h.Yaw * Mathf.Deg2Rad), Mathf.Cos(h.Yaw * Mathf.Deg2Rad));
            foreach (var l in Agents)
            {
                if (l.Role != Role.Letter || l.Out || l.Immune > 0f) continue;
                var d = l.Pos - h.Pos;
                float m = d.magnitude;
                if (m > bd || Mathf.Abs(l.Y - h.Y) > 1.3f) continue;
                if (m > 0.7f && Vector2.Dot(d / m, fwd) < 0.3f) continue; // arkadakini yakalayamaz
                if (Map.Blocked(h.Pos, l.Pos, 0f, 1f)) continue;          // duvarın arkasından da
                bd = m; best = l;
            }
            if (best == null)
            {
                foreach (var d in Decoys)
                    if ((d.Body.Pos - h.Pos).magnitude < GameConfig.CatchRange)
                    {
                        Decoys.Remove(d);
                        h.Stun = 1.6f; // sahte harfe kanan avcı afallar
                        LetterScore += GameConfig.ScoreTrick;
                        Emit(EventKind.DecoyPopped, h, 0, d.Body.Letter.ToString());
                        return;
                    }
                h.MissStreak++;
                h.CatchCooldown = GameConfig.CatchCooldown * (1f + 0.3f * Mathf.Min(h.MissStreak - 1, 2)); // gelişigüzel sallayan avcı yorulur
                Emit(EventKind.CatchMiss, h);
                return;
            }
            h.MissStreak = 0;
            if (best.Shield > 0f)
            {
                best.Shield = 0f; best.Immune = 1.5f; h.Stun = 1.2f;
                LetterScore += GameConfig.ScoreTrick;
                Emit(EventKind.ShieldBroken, best, h.Id);
                return;
            }
            h.Catches++;
            h.BoostCooldown = Mathf.Max(0f, h.BoostCooldown - GameConfig.CatchRefund); // yakalayan avcı hız kazanır
            if (R.Infection) { Infect(h, best); return; }
            h.CatchCooldown = GameConfig.CatchCooldown; h.Stun = GameConfig.CatchStun * R.StunFactor;
            best.Caught = true; best.Working = false; best.AbilityLeft = 0f; best.Y = 0f; best.VelY = 0f; best.Grounded = true;
            best.Revealed = best.SpeedLeft = 0f; best.Item = Item.None; best.GateTime = 0f; DropPart(best);
            HunterScore += GameConfig.ScoreCatch;
            Prisoners.Add(best);
            PlacePrisoners();
            Emit(EventKind.Caught, best, h.Id);
        }

        /// <summary>Bulaşma modu: yakalanan harf olduğu yerde avcı olur.</summary>
        void Infect(Agent h, Agent a)
        {
            DropPart(a);
            h.Stun = 1.2f;
            a.Role = Role.Hunter; a.Infected = true; a.Class = (HunterClass)Rng.Next(3);
            a.Item = Item.None; a.AbilityLeft = a.SpeedLeft = a.Revealed = a.Rooted = a.AbilityCooldown = 0f;
            a.Hidden = a.Working = a.Exhausted = false;
            a.Stamina = a.MaxStamina; a.Stun = 2.5f; a.Input = default(PlayerInput);
            HunterScore += GameConfig.ScoreCatch;
            Emit(EventKind.Infected, a, h.Id);
        }

        /// <summary>Hapisteki oyuncu E'ye hızlı basarak maçta bir kez kendi kurtulabilir.</summary>
        void TickSelfFree(Agent a, bool use, float dt)
        {
            bool press = use && !a.UseHeld;
            a.UseHeld = use;
            if (!a.Caught || a.SelfFreeUsed || Training) { a.SelfFree = 0f; return; }
            a.SelfFree = Mathf.Max(0f, a.SelfFree - dt * GameConfig.SelfFreeDecay) + (press ? GameConfig.SelfFreeStep : 0f);
            if (a.SelfFree < 1f) return;
            a.SelfFreeUsed = true; a.SelfFree = 0f;
            Free(a);
            Emit(EventKind.SelfFreed, a);
        }

        void PlacePrisoners()
        {
            for (int i = 0; i < Prisoners.Count; i++)
            {
                float a = i * Mathf.PI * 2f / R.LetterCount;
                Prisoners[i].Pos = Map.Jail + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.9f;
                Prisoners[i].Yaw = 90f - a * Mathf.Rad2Deg;
            }
        }

        void Free(Agent a)
        {
            Prisoners.Remove(a);
            a.Caught = false;
            a.Immune = GameConfig.RescueImmunity; a.Revealed = 0f; a.GateTime = 0f;
            a.Stamina = a.MaxStamina; a.Exhausted = false;
            // Avcılara en uzak taraftan çıkar
            Vector2 best = Vector2.zero; float bd = -1f;
            for (int i = 0; i < 12; i++)
            {
                float t = i * Mathf.PI / 6f;
                var p = Map.Jail + new Vector2(Mathf.Cos(t), Mathf.Sin(t)) * (ForestLayout.JailRadius + 1f);
                float d = 1e9f;
                foreach (var h in Agents) if (h.Role == Role.Hunter) d = Mathf.Min(d, (h.Pos - p).magnitude);
                if (d > bd) { bd = d; best = p; }
            }
            a.Pos = best;
            PlacePrisoners();
        }

        // ------------------------------------------------------------ GÜÇLENDİRMELER
        void UseItem(Agent a)
        {
            var item = a.Item;
            if (item == Item.None) return;
            if (--a.ItemUses <= 0) a.Item = Item.None;
            float r = a.Yaw * Mathf.Deg2Rad;
            var fwd = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
            switch (item)
            {
                case Item.Speed: a.SpeedLeft = GameConfig.SpeedTime; break;
                case Item.Energy: a.Stamina = a.MaxStamina; a.Exhausted = false; a.AbilityCooldown = 0f; break;
                case Item.Trap: Traps.Add(new Trap { Pos = a.Pos }); break;
                case Item.Smoke: Smokes.Add(new Smoke { Pos = a.Pos, Life = GameConfig.SmokeTime }); break;
                case Item.Shield: a.Shield = GameConfig.ShieldTime; break;
                case Item.Pad: if (Pads.Count >= 6) Pads.RemoveAt(0); Pads.Add(Map.Resolve(a.Pos + fwd * 1.4f, 0f)); break;
                case Item.Orb:
                    for (float d = GameConfig.OrbRange; d > 1f; d -= 0.5f)
                    {
                        var to = a.Pos + fwd * d;
                        if (Mathf.Abs(to.x) > ForestLayout.Half - 1f || Mathf.Abs(to.y) > ForestLayout.Half - 1f || to.magnitude < ForestLayout.JailRadius + 1f || !Nav.Walkable(to)) continue;
                        a.Pos = Map.Resolve(to, 0f); a.Y = 0f; a.VelY = 0f; break;
                    }
                    break;
                case Item.Decoy:
                    var body = new Agent { Id = 100 + a.Id, Role = Role.Letter, Letter = a.Letter, Name = a.Name, Pos = a.Pos, Yaw = a.Yaw };
                    Decoys.Add(new Decoy { Body = body, Life = GameConfig.DecoyTime, Dir = fwd });
                    break;
            }
            Emit(EventKind.ItemUsed, a, (int)item);
        }

        void Scan(Agent h)
        {
            if (h.ScanCooldown > 0f) return;
            h.ScanCooldown = GameConfig.ScanCooldown;
            int found = 0;
            float radius = ScanRadiusOf(h);
            foreach (var l in Agents)
                if (l.Role == Role.Letter && !l.Out && (l.Pos - h.Pos).magnitude < radius) { l.Revealed = GameConfig.ScanReveal; l.AbilityLeft = 0f; found++; }
            Emit(EventKind.Scan, h, found);
        }

        void TryPassage(Agent a)
        {
            for (int i = 0; i < Map.Passages.Count; i++)
            {
                if ((a.Pos - Map.Passages[i]).magnitude > GameConfig.PassageRange) continue;
                a.Pos = Map.Resolve(Map.Passages[i ^ 1] + new Vector2(0.4f, 0.4f), 0f);
                a.Vel = Vector2.zero; a.StillTime = 0f;
                a.PassageCooldown = GameConfig.PassageCooldown;
                Emit(EventKind.Passage, a, i ^ 1);
                return;
            }
        }

        void TickItems(float dt)
        {
            foreach (var b in Boxes)
            {
                b.Respawn -= dt;
                if (!b.Ready) continue;
                foreach (var a in Agents)
                {
                    if (a.Role != Role.Letter || a.Out || a.Item != Item.None || (a.Pos - b.Pos).magnitude > GameConfig.ItemRange) continue;
                    a.Item = (Item)(1 + Rng.Next(8));
                    a.ItemUses = a.Power == Power.Lucky ? 2 : 1;
                    b.Respawn = GameConfig.ItemRespawn;
                    Emit(EventKind.ItemTaken, a, (int)a.Item);
                    break;
                }
            }
            for (int i = Traps.Count - 1; i >= 0; i--)
                foreach (var h in Agents)
                {
                    if (h.Role != Role.Hunter || h.Y > 0.5f || (h.Pos - Traps[i].Pos).magnitude > GameConfig.TrapRange) continue;
                    Traps.RemoveAt(i);
                    h.SlowLeft = GameConfig.TrapSlowTime; h.Exhausted = true; h.Stamina = 0f;
                    LetterScore += GameConfig.ScoreTrick;
                    Emit(EventKind.Trapped, h);
                    break;
                }
            for (int i = Snares.Count - 1; i >= 0; i--)
                foreach (var l in Agents)
                {
                    if (l.Role != Role.Letter || l.Out || l.Power == Power.TrapSense || l.Immune > 0f || l.Y > 0.5f || (l.Pos - Snares[i]).magnitude > GameConfig.SnareRange) continue;
                    Snares.RemoveAt(i);
                    l.Rooted = l.Revealed = GameConfig.SnareRoot;
                    HunterScore += GameConfig.ScoreTrick;
                    Emit(EventKind.Snared, l);
                    break;
                }
            foreach (var c in Parts)
            {
                if (c.Done) continue;
                if (c.Carrier != null)
                {
                    c.Pos = c.Carrier.Pos;
                    var t = Tasks[c.Task];
                    if ((c.Pos - t.Pos).magnitude > GameConfig.TaskRange) continue;
                    c.Done = true; c.Carrier.Part = -1;
                    if (!t.Done) t.Progress += GameConfig.PartBonus;
                    LetterScore += GameConfig.ScoreTrick;
                    Emit(EventKind.PartDelivered, c.Carrier, c.Task);
                    continue;
                }
                foreach (var a in Agents)
                    if (a.Role == Role.Letter && !a.Out && a.Part < 0 && !Tasks[c.Task].Done && (a.Pos - c.Pos).magnitude < 1.3f)
                    { c.Carrier = a; a.Part = Parts.IndexOf(c); Emit(EventKind.PartTaken, a, c.Task); break; }
            }
            for (int i = Smokes.Count - 1; i >= 0; i--) { Smokes[i].Life -= dt; if (Smokes[i].Life <= 0f) Smokes.RemoveAt(i); }
            for (int i = Decoys.Count - 1; i >= 0; i--)
            {
                var d = Decoys[i];
                d.Life -= dt;
                if (d.Life <= 0f) { Decoys.RemoveAt(i); continue; }
                var want = d.Body.Pos + d.Dir * GameConfig.LetterWalk * dt;
                var got = Map.Resolve(want, 0f);
                if ((got - want).magnitude > 0.02f) // engele çarpınca yön değiştir
                {
                    float t = Mathf.Atan2(d.Dir.y, d.Dir.x) + 0.6f + (float)Rng.NextDouble() * 1.2f;
                    d.Dir = new Vector2(Mathf.Cos(t), Mathf.Sin(t));
                }
                d.Body.Vel = d.Dir * GameConfig.LetterWalk;
                d.Body.Pos = got;
                d.Body.Yaw = Mathf.MoveTowardsAngle(d.Body.Yaw, Mathf.Atan2(d.Dir.x, d.Dir.y) * Mathf.Rad2Deg, 400f * dt);
            }
            for (int i = Tracks.Count - 1; i >= 0; i--)
            {
                var t = Tracks[i];
                t.Age += dt;
                if (t.Age > GameConfig.TrackerTrackLife) Tracks.RemoveAt(i); else Tracks[i] = t;
            }
        }

        void TickTasks(float dt)
        {
            foreach (var a in Agents) a.Working = a.Sabotaging = false;
            if (!R.HasTasks && !Training) return;
            for (int i = 0; i < Tasks.Count; i++)
            {
                var t = Tasks[i];
                if (!Training && Time >= TaskOpensAt(i)) OpenTask(i);
                t.RoundWait = Mathf.Max(0f, t.RoundWait - dt);
                float hands = 0f;
                t.Workers = 0;
                if (!t.Open || t.Done) continue;
                foreach (var a in Agents)
                    if (a.Role == Role.Letter && !a.Out && a.Input.Use && t.Workers < GameConfig.TaskMaxWorkers && (a.Pos - t.Pos).magnitude < GameConfig.TaskRange)
                    { t.Workers++; a.Working = true; a.WorkTime += dt; hands += a.Power == Power.FastWork ? GameConfig.PowerWork : 1f; }
                // Sabotaj: görevde kimse yokken avcı E'yi basılı tutarak ilerlemeyi geri alır
                if (t.Workers == 0 && t.Progress > 0f)
                    foreach (var a in Agents)
                        if (a.Role == Role.Hunter && a.Input.Use && a.Stun <= 0f && (a.Pos - t.Pos).magnitude < GameConfig.TaskRange)
                        { a.Sabotaging = a.Working = true; t.Progress = Mathf.Max(0f, t.Progress - dt * GameConfig.SabotageRate); break; }
                t.Progress += hands * dt / (GameConfig.TaskWork * R.TaskFactor);
                if (t.Progress < 1f) continue;
                t.Progress = 1f; t.Done = true; TasksDone++; LetterScore += GameConfig.ScoreTask;
                Emit(EventKind.TaskDone, null, i);
                if (TasksDone >= R.TasksToWin) { End(Role.Letter, "Bütün görevler tamamlandı!"); return; }
            }
        }

        public float TaskOpensAt(int i) { return GameConfig.TaskOpenAt[i] * R.MatchTime / GameConfig.MatchTime; }

        public void OpenTask(int i)
        {
            var t = Tasks[i];
            if (t.Open) return;
            t.Open = true;
            if (t.Kind == TaskKind.Carry)
                for (int n = 0, guard = 0; n < GameConfig.PartCount && guard < 400; guard++)
                {
                    float a = (float)Rng.NextDouble() * 6.283f, r = 9f + (float)Rng.NextDouble() * 13f;
                    var p = t.Pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (Mathf.Abs(p.x) > ForestLayout.Half - 2f || Mathf.Abs(p.y) > ForestLayout.Half - 2f || p.magnitude < 7f || !Nav.Walkable(p)) continue;
                    Parts.Add(new CarryPart { Pos = p, Task = i });
                    n++;
                }
            Emit(EventKind.TaskOpened, null, i);
        }

        /// <summary>Oyuncu mini oyunda bir turu kazandı. Kural burada denetlenir: yakında olmalı ve bekleme süresi dolmalı.</summary>
        public bool WinRound(Agent who, int index)
        {
            var t = Tasks[index];
            if (Phase == Phase.Over || who.Out || who.Role != Role.Letter || !t.Open || t.Done || t.RoundWait > 0f || (who.Pos - t.Pos).magnitude > GameConfig.TaskRange) return false;
            t.Progress += GameConfig.RoundBonus;
            t.RoundWait = GameConfig.RoundCooldown;
            Emit(EventKind.RoundWon, who, index);
            return true;
        }

        void DropPart(Agent a)
        {
            if (a.Part < 0) return;
            Parts[a.Part].Carrier = null;
            Parts[a.Part].Pos = Map.Resolve(a.Pos, 0f);
            a.Part = -1;
        }

        public float ScanRadiusOf(Agent h)
        {
            float team = 1f; // iki avcı yan yanaysa tarama genişler
            foreach (var o in Agents) if (o != h && o.Role == Role.Hunter && (o.Pos - h.Pos).magnitude < 12f) team = GameConfig.TeamScan;
            return team * GameConfig.ScanRadius * (h.Class == HunterClass.Tracker ? GameConfig.TrackerScanFactor : 1f);
        }

        /// <summary>Öğretici için: bir harfi doğrudan kafese koyar.</summary>
        public void PutInJail(Agent a) { a.Caught = true; Prisoners.Add(a); PlacePrisoners(); }

        // ------------------------------------------------------------ SON DAKİKA
        void StartFinal()
        {
            Final = true;
            float bd = -1f;
            foreach (var g in Map.Gates) // avcılara en uzak kapı açılır
            {
                float d = 1e9f;
                foreach (var h in Agents) if (h.Role == Role.Hunter) d = Mathf.Min(d, (h.Pos - g).magnitude);
                if (d > bd) { bd = d; Gate = g; }
            }
            Emit(EventKind.FinalMinute);
        }

        void TickGate(float dt)
        {
            foreach (var a in Agents)
            {
                if (a.Role != Role.Letter || a.Out) continue;
                a.GateTime = (a.Pos - Gate).magnitude < GameConfig.GateRange ? a.GateTime + dt : 0f;
                if (a.GateTime < GameConfig.GateTime) continue;
                DropPart(a);
                a.Escaped = true; a.Vel = Vector2.zero;
                Escapes++;
                LetterScore += GameConfig.ScoreEscape;
                Emit(EventKind.Escaped, a);
                if (Escapes >= R.EscapesToWin) { End(Role.Letter, R.EscapesToWin + " harf kapıdan kaçmayı başardı!"); return; }
            }
        }

        void TickRescue(float dt)
        {
            Agent hero = null;
            if (Prisoners.Count > 0)
                foreach (var a in Agents)
                    if (a.Role == Role.Letter && !a.Out && a.Input.Use && (a.Pos - Map.Jail).magnitude < GameConfig.RescueRange) { hero = a; a.Working = true; break; }
            if (hero == null) { RescueProgress = Mathf.Max(0f, RescueProgress - dt * 0.15f); return; }
            RescueProgress += dt * (hero.Power == Power.Rescuer ? GameConfig.PowerRescue : 1f) / (R.RescueFactor * GameConfig.RescueTime * GameConfig.MapRescueFactor[(int)Map.Kind]);
            if (RescueProgress < 1f) return;
            RescueProgress = 0f;
            var freed = Prisoners[0];
            Free(freed);
            hero.Rescues++;
            LetterScore += GameConfig.ScoreRescue;
            Emit(EventKind.Rescued, freed, hero.Id);
        }

        /// <summary>Avcı takımının kelime tahmini. Yanlış tahmin bir harfi serbest bırakır.</summary>
        public GuessResult Guess(Agent who, string word)
        {
            if (!R.HasWord || Phase == Phase.Over || who.Role != Role.Hunter) return GuessResult.NotAllowed;
            if (GuessLock > 0f) return GuessResult.Locked;
            if (Prisoners.Count < GameConfig.MinLettersToGuess) return GuessResult.NeedMoreLetters;
            if (word == Word)
            {
                HunterScore += GameConfig.ScoreWord;
                Emit(EventKind.WordSolved, who, 0, Word);
                End(Role.Hunter, "Avcılar gizli kelimeyi çözdü!");
                return GuessResult.Correct;
            }
            for (int i = 0; i < Word.Length && i < word.Length; i++) if (word[i] == Word[i]) Known[i] = true; // doğru yerdeki harfler açılır
            GuessLock = GameConfig.WrongGuessLock;
            var freed = Prisoners[Rng.Next(Prisoners.Count)];
            Free(freed);
            Emit(EventKind.WrongWord, freed, 0, word);
            return GuessResult.Wrong;
        }

        /// <summary>Avcı takımı puanıyla bir harfin yerini açar. En az bir harf hep kapalı kalır.</summary>
        public bool BuyHint(Agent who)
        {
            if (!R.HasWord || Phase != Phase.Hunt || who.Role != Role.Hunter || HunterScore < GameConfig.HintCost) return false;
            var closed = new List<int>();
            for (int i = 0; i < Known.Length; i++) if (!Known[i]) closed.Add(i);
            if (closed.Count < 2) return false;
            int k = closed[Rng.Next(closed.Count)];
            Known[k] = true; HunterScore -= GameConfig.HintCost;
            Emit(EventKind.HintBought, who, k);
            return true;
        }

        /// <summary>Takımda insan avcı varsa bulmacayı ona bırakırız; yoksa botlar çözer.</summary>
        void TickBotGuess(float dt)
        {
            foreach (var a in Agents) if (a.Human && a.Role == Role.Hunter) return;
            int missing = Word.Length;
            foreach (var p in Prisoners) if (Word.IndexOf(p.Letter) >= 0) missing--;
            if (Prisoners.Count < GameConfig.MinLettersToGuess || missing > 1) { botGuessTimer = 0f; return; }
            botGuessTimer += dt;
            var hunter = Agents[R.LetterCount];
            if (missing == 0 && botGuessTimer > 9f) Guess(hunter, Word);
            else if (missing == 1 && botGuessTimer > 25f)
            {
                botGuessTimer = 0f;
                if (Rng.NextDouble() < 0.3) Guess(hunter, Word);
            }
        }

        void End(Role winner, string reason)
        {
            Phase = Phase.Over; Winner = winner; WinReason = reason;
            foreach (var a in Agents) { a.Input = default(PlayerInput); a.Vel = Vector2.zero; }
        }

        /// <summary>Bir bot bu karakteri görebilir mi? Çalı ve görünmezlik burada işe yarar.</summary>
        public bool CanSee(Agent eye, Agent target, float range)
        {
            float d = (eye.Pos - target.Pos).magnitude;
            if (humanRole.HasValue && humanRole.Value != eye.Role) range *= GameConfig.SkillVision[Skill];
            range *= R.Vision;
            if (d > range) return false;
            if (target.Revealed > 0f) return true;
            foreach (var s in Smokes) // duman hem içindekini saklar hem içindekinin gözünü kapatır
                if (d > 2.2f && ((s.Pos - target.Pos).magnitude < GameConfig.SmokeRadius || (s.Pos - eye.Pos).magnitude < GameConfig.SmokeRadius)) return false;
            if (target.Invisible) return d < 1.6f;
            if (target.Hidden) return d < GameConfig.HiddenSpot;
            if (d < GameConfig.BotHearing && !target.Sneaking && target.Power != Power.Silent) return true;
            var fwd = new Vector2(Mathf.Sin(eye.Yaw * Mathf.Deg2Rad), Mathf.Cos(eye.Yaw * Mathf.Deg2Rad));
            if (Vector2.Dot(target.Pos - eye.Pos, fwd) < d * 0.2f) return false;
            return !Map.Blocked(eye.Pos, target.Pos, 0f, 1.4f);
        }
    }
}
