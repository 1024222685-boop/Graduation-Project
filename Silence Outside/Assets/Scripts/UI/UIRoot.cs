using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace Silence
{
    /// <summary>UI 根：画布、字体、通用控件工厂。</summary>
    public class UIRoot : MonoBehaviour
    {
        public static UIRoot I;

        public Canvas Canvas;
        public Font Font;
        public RectTransform Root;

        public static readonly Color Ink = new Color(0.88f, 0.91f, 0.93f, 1f);
        public static readonly Color Dim = new Color(0.56f, 0.62f, 0.68f, 1f);
        public static readonly Color Accent = new Color(0.60f, 0.90f, 1f, 1f);
        public static readonly Color Warn = new Color(1f, 0.74f, 0.36f, 1f);
        public static readonly Color Danger = new Color(1f, 0.32f, 0.26f, 1f);

        public void Build()
        {
            I = this;

            Font = Font.CreateDynamicFontFromOSFont(
                new string[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "SimSun", "Arial" }, 36);
            if (Font == null) Font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasGO = new GameObject("Canvas");
            canvasGO.transform.SetParent(transform, false);
            Canvas = canvasGO.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();
            Root = canvasGO.GetComponent<RectTransform>();

            if (Object.FindObjectOfType<EventSystem>() == null)
            {
                GameObject es = new GameObject("EventSystem");
                es.transform.SetParent(transform, false);
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name, typeof(RectTransform));
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        public static Image Panel(Transform parent, Color c, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            RectTransform rt = Rect(parent, "Panel", anchorMin, anchorMax, pivot, pos, size);
            Image img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            img.raycastTarget = false;
            return img;
        }

        public static Image Sprite(Transform parent, Texture2D tex, Color c, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 pivot, Vector2 pos, Vector2 size, bool fullScreenStretch)
        {
            Image img = Panel(parent, c, anchorMin, anchorMax, pivot, pos, size);
            if (tex != null)
            {
                UnityEngine.Sprite s = UnityEngine.Sprite.Create(tex, new UnityEngine.Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
                img.sprite = s;
                if (fullScreenStretch) img.type = Image.Type.Simple;
            }
            return img;
        }

        public static Text Label(Transform parent, string text, int size, Color c, TextAnchor anchor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 sizeDelta)
        {
            RectTransform rt = Rect(parent, "Label", anchorMin, anchorMax, pivot, pos, sizeDelta);
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = I != null ? I.Font : null;
            t.fontSize = size;
            t.color = c;
            t.alignment = anchor;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            Shadow sh = rt.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.75f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return t;
        }

        /// <summary>中文字间加空格，模拟字距（Death Stranding 式标题）。</summary>
        public static string Spaced(string s)
        {
            if (string.IsNullOrEmpty(s)) return s;
            System.Text.StringBuilder sb = new System.Text.StringBuilder(s.Length * 2);
            for (int i = 0; i < s.Length; i++)
            {
                sb.Append(s[i]);
                if (i < s.Length - 1) sb.Append('\u2009');
            }
            return sb.ToString();
        }
    }
}
