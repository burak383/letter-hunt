using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LetterHunt
{
    /// <summary>uGUI parçalarını kodla kurmak için küçük yardımcılar.</summary>
    public static class Ui
    {
        public static readonly Color Panel = new Color(0.09f, 0.08f, 0.16f, 0.82f), Accent = new Color(1f, 0.79f, 0.24f), Red = new Color(0.91f, 0.28f, 0.25f),
            Blue = new Color(0.23f, 0.61f, 1f), Green = new Color(0.45f, 0.8f, 0.3f), Dim = new Color(1f, 1f, 1f, 0.16f), Soft = new Color(1f, 1f, 1f, 0.75f);
        static Font font;
        static Sprite round;

        static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } }

        static Sprite Round
        {
            get
            {
                if (round != null) return round;
                const int n = 64; const float r = 24f;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Max(r - x - 0.5f, x + 0.5f - (n - r))), dy = Mathf.Max(0, Mathf.Max(r - y - 0.5f, y + 0.5f - (n - r)));
                        float a = Mathf.Clamp01(r - Mathf.Sqrt(dx * dx + dy * dy) + 0.5f);
                        px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255));
                    }
                t.SetPixels32(px); t.Apply();
                round = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, Vector4.one * r);
                return round;
            }
        }

        public static RectTransform Node(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Box(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, Color c, bool rounded = true)
        {
            var im = Node(name, parent, anchor, pivot, pos, size).gameObject.AddComponent<Image>();
            if (rounded) { im.sprite = Round; im.type = Image.Type.Sliced; }
            im.color = c; im.raycastTarget = false;
            return im;
        }

        public static Text Label(Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size, string text, int fontSize, Color c, TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            var t = Node("Yazi", parent, anchor, pivot, pos, size).gameObject.AddComponent<Text>();
            t.font = Font; t.fontSize = fontSize; t.color = c; t.alignment = align; t.text = text;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        public static Button Button(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, string text, int fontSize, Color c, Action click)
        {
            var im = Box("Dugme", parent, anchor, new Vector2(0.5f, 0.5f), pos, size, c);
            im.raycastTarget = true;
            var b = im.gameObject.AddComponent<Button>();
            b.targetGraphic = im;
            b.navigation = new Navigation { mode = Navigation.Mode.None }; // boşluk/enter düğmeye basmasın
            b.onClick.AddListener(() => click());
            var t = Label(im.transform, Vector2.one * 0.5f, Vector2.one * 0.5f, Vector2.zero, size, text, fontSize, Color.white);
            Fill(t.rectTransform);
            return b;
        }
    }

    /// <summary>Basılı tutulan dokunmatik düğme.</summary>
    public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public Action<bool> Changed;
        public void OnPointerDown(PointerEventData e) { Changed(true); }
        public void OnPointerUp(PointerEventData e) { Changed(false); }
        void OnDisable() { if (Changed != null) Changed(false); }
    }

    /// <summary>Sol yarı: joystick. Parmağın değdiği yerde belirir.</summary>
    public class TouchStick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        public GameInput Input;
        public RectTransform Ring, Knob;
        const float Radius = 110f;

        Vector2 Local(PointerEventData e)
        {
            Vector2 p;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, e.position, e.pressEventCamera, out p);
            return p;
        }

        public void OnPointerDown(PointerEventData e) { Ring.localPosition = Local(e); Knob.localPosition = Vector3.zero; Ring.gameObject.SetActive(true); }
        public void OnDrag(PointerEventData e)
        {
            var d = Vector2.ClampMagnitude(Local(e) - (Vector2)Ring.localPosition, Radius);
            Knob.localPosition = d;
            Input.TouchMove = d / Radius;
        }
        public void OnPointerUp(PointerEventData e) { Release(); }
        void OnDisable() { Release(); }
        void Release() { if (Input != null) Input.TouchMove = Vector2.zero; if (Ring != null) Ring.gameObject.SetActive(false); }
    }

    /// <summary>Sağ yarı: sürükleyerek kamerayı çevirme.</summary>
    public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public GameInput Input;
        public void OnPointerDown(PointerEventData e) { }
        public void OnDrag(PointerEventData e) { Input.TouchLook += e.delta * (260f / Mathf.Max(1, Screen.height)); }
    }
}
