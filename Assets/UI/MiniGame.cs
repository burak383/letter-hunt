using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LetterHunt
{
    /// <summary>Görev başındaki mini oyunlar: kablo eşleme, şifre hatırlama, zamanlama.</summary>
    public class MiniGame : MonoBehaviour
    {
        public Func<bool> OnWin;          // tur kazanıldı; kural kabul ederse true
        public Action<bool> OnBeep;       // doğru / yanlış sesi
        public bool IsOpen { get; private set; }
        public TaskKind Kind { get; private set; }

        static readonly Vector2 Mid = Vector2.one * 0.5f, Top = new Vector2(0.5f, 1f), Bottom = new Vector2(0.5f, 0f);
        static readonly Color[] Wire = { new Color(0.95f, 0.28f, 0.25f), new Color(0.2f, 0.56f, 0.96f), new Color(1f, 0.8f, 0.2f), new Color(0.36f, 0.8f, 0.36f) };
        RectTransform root, content;
        Text title, info;
        Image fill;
        float wait, showLeft, needle, zoneAt, speed;
        int selected, matched, hits;
        string code = "", typed = "";
        Text codeText;
        RectTransform needleRt, zoneRt;
        readonly List<Image> left = new List<Image>(), right = new List<Image>();
        int[] order;

        public static bool Has(TaskKind k) { return k == TaskKind.Wires || k == TaskKind.Code || k == TaskKind.Timing; }

        public void Build(RectTransform parent, Action close)
        {
            root = Ui.Fill(Ui.Node("MiniOyun", parent, Mid, Mid, Vector2.zero, Vector2.zero));
            var p = Ui.Box("Pano", root, Mid, Mid, new Vector2(0, -30), new Vector2(860, 620), new Color(0.09f, 0.08f, 0.16f, 0.95f));
            p.raycastTarget = true;
            title = Ui.Label(p.transform, Top, Top, new Vector2(0, -22), new Vector2(820, 56), "", 40, Ui.Accent);
            info = Ui.Label(p.transform, Top, Top, new Vector2(0, -80), new Vector2(820, 44), "", 27, Ui.Soft, TextAnchor.MiddleCenter, false);
            content = Ui.Node("Icerik", p.transform, Mid, Mid, new Vector2(0, -10), new Vector2(820, 380));
            var bar = Ui.Box("Ilerleme", p.transform, Bottom, Bottom, new Vector2(-90, 34), new Vector2(560, 40), Ui.Dim);
            fill = Ui.Box("Dolgu", bar.transform, new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 40), new Color(0.3f, 0.94f, 1f, 0.8f), false);
            Ui.Button(p.transform, new Vector2(1, 0), new Vector2(-105, 54), new Vector2(170, 72), "ÇIK", 30, Ui.Red, close);
            root.gameObject.SetActive(false);
        }

        public void Open(TaskKind kind) { Kind = kind; IsOpen = true; wait = 0f; root.gameObject.SetActive(true); NewRound(); }
        public void Close() { IsOpen = false; root.gameObject.SetActive(false); }

        void NewRound()
        {
            for (int i = content.childCount - 1; i >= 0; i--) Destroy(content.GetChild(i).gameObject);
            left.Clear(); right.Clear();
            typed = ""; matched = 0; hits = 0; selected = -1;
            if (Kind == TaskKind.Wires) Wires(); else if (Kind == TaskKind.Code) Code(); else Timing();
        }

        static int[] Shuffle(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); int t = a[i]; a[i] = a[j]; a[j] = t; }
            return a;
        }

        void Wires()
        {
            title.text = "KABLOLARI BAĞLA"; info.text = "Soldan bir renk seç, sağdaki eşine bağla";
            var l = Shuffle(4); order = Shuffle(4);
            for (int i = 0; i < 4; i++)
            {
                int a = l[i], b = order[i]; float y = 135 - i * 90;
                left.Add(Ui.Button(content, Mid, new Vector2(-280, y), new Vector2(170, 70), "", 30, Wire[a], () => { selected = a; Paint(); }).GetComponent<Image>());
                left[i].name = a.ToString();
                right.Add(Ui.Button(content, Mid, new Vector2(280, y), new Vector2(170, 70), "", 30, Wire[b], () => Connect(b)).GetComponent<Image>());
                right[i].name = b.ToString();
            }
        }

        void Paint() { foreach (var im in left) im.rectTransform.localScale = Vector3.one * (im.name == selected.ToString() ? 1.18f : 1f); }

        void Connect(int color)
        {
            if (selected < 0 || wait > 0f) return;
            if (selected != color) { OnBeep(false); selected = -1; Paint(); return; }
            RectTransform a = null, b = null;
            foreach (var im in left) if (im.name == color.ToString()) a = im.rectTransform;
            foreach (var im in right) if (im.name == color.ToString()) b = im.rectTransform;
            var d = b.anchoredPosition - a.anchoredPosition;
            var line = Ui.Box("Kablo", content, Mid, Mid, (a.anchoredPosition + b.anchoredPosition) / 2f, new Vector2(d.magnitude - 150, 16), Wire[color]);
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            a.GetComponent<Button>().interactable = b.GetComponent<Button>().interactable = false;
            selected = -1; Paint(); OnBeep(true);
            if (++matched == 4) Won();
        }

        void Code()
        {
            title.text = "ŞİFREYİ HATIRLA"; info.text = "Sayıları aklında tut, kaybolunca yaz";
            code = "";
            for (int i = 0; i < 4; i++) code += UnityEngine.Random.Range(0, 10);
            showLeft = 2.2f;
            codeText = Ui.Label(content, Mid, Mid, new Vector2(0, 145), new Vector2(700, 100), "", 88, Color.white);
            for (int i = 0; i < 10; i++)
            {
                int n = (i + 1) % 10;
                Ui.Button(content, Mid, new Vector2((i % 5 - 2) * 130f, 30 - i / 5 * 105f), new Vector2(118, 92), n.ToString(), 44, Ui.Dim, () => Digit((char)('0' + n)));
            }
        }

        void Digit(char c)
        {
            if (showLeft > 0f || wait > 0f || typed.Length >= 4) return;
            typed += c;
            if (code.StartsWith(typed, StringComparison.Ordinal)) { OnBeep(true); if (typed.Length == 4) Won(); }
            else { OnBeep(false); typed = ""; showLeft = 1.4f; }
        }

        void Timing()
        {
            title.text = "TAM ZAMANINDA!"; info.text = "İbre yeşile gelince DUR'a bas (3 kez)";
            Ui.Box("Ray", content, Mid, Mid, new Vector2(0, 70), new Vector2(700, 70), Ui.Dim);
            zoneRt = Ui.Box("Yesil", content, Mid, Mid, new Vector2(0, 70), new Vector2(130, 70), Ui.Green, false).rectTransform;
            needleRt = Ui.Box("Ibre", content, Mid, Mid, new Vector2(0, 70), new Vector2(12, 100), Color.white, false).rectTransform;
            speed = 1f; MoveZone();
            Ui.Button(content, Mid, new Vector2(0, -90), new Vector2(330, 120), "DUR", 56, Ui.Accent, Stop);
        }

        void MoveZone() { zoneAt = UnityEngine.Random.Range(-260f, 260f); zoneRt.anchoredPosition = new Vector2(zoneAt, 70); zoneRt.sizeDelta = new Vector2(130 - hits * 22, 70); }

        void Stop()
        {
            if (wait > 0f) return;
            if (Mathf.Abs(needleRt.anchoredPosition.x - zoneAt) < zoneRt.sizeDelta.x / 2f + 8f) { OnBeep(true); hits++; speed += 0.3f; if (hits == 3) Won(); else MoveZone(); }
            else { OnBeep(false); hits = 0; speed = 1f; MoveZone(); }
        }

        void Won()
        {
            bool ok = OnWin();
            wait = GameConfig.RoundCooldown + 0.15f;
            info.text = ok ? "Harika! Görev %" + Mathf.RoundToInt(GameConfig.RoundBonus * 100) + " ilerledi" : "Tur tamam";
        }

        public void Tick(float dt, float progress, GameInput input)
        {
            if (!IsOpen) return;
            fill.rectTransform.sizeDelta = new Vector2(560f * Mathf.Clamp01(progress), 40);
            if (wait > 0f)
            {
                wait -= dt;
                title.text = "Sıradaki tur: " + Mathf.CeilToInt(Mathf.Max(0f, wait));
                if (wait <= 0f) NewRound();
                return;
            }
            if (Kind == TaskKind.Code)
            {
                showLeft -= dt;
                codeText.text = showLeft > 0f ? string.Join(" ", code.ToCharArray()) : string.Join(" ", typed.PadRight(4, '_').ToCharArray());
                codeText.color = showLeft > 0f ? Ui.Accent : Color.white;
                foreach (char c in input.Typed) if (c >= '0' && c <= '9') Digit(c);
            }
            else if (Kind == TaskKind.Timing)
            {
                needle += dt * speed * 1.7f;
                needleRt.anchoredPosition = new Vector2(Mathf.Sin(needle) * 340f, 70);
                if (input.Jump) Stop();
            }
        }
    }
}
