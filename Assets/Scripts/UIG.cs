using UnityEngine;
using UnityEngine.UI;

namespace GoldRaid
{
    // uGUI 通用小工具（菜单/结算面板用）
    public static class UIG
    {
        static Sprite spr;
        static Sprite Spr()
        {
            if (spr != null) return spr;
            var t = new Texture2D(2, 2);
            var px = new Color[4];
            for (int i = 0; i < 4; i++) px[i] = Color.white;
            t.SetPixels(px);
            t.Apply();
            return spr = Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }
        static Font Font() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static RectTransform RT(GameObject go, float x, float y, float w, float h)
        {
            var rt = go.GetComponent<RectTransform>();
            if (rt == null) rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static GameObject Panel(Transform parent, string name, float x, float y, float w, float h, Color c)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = Spr();
            img.color = c;
            RT(go, x, y, w, h);
            return go;
        }

        public static Text Label(Transform parent, string s, float x, float y, float size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter, float w = 900f, float h = 60f)
        {
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Font();
            t.text = s;
            t.fontSize = (int)size;
            t.color = c;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = false;
            t.raycastTarget = false;
            RT(go, x, y, w, h);
            return t;
        }

        public static GameObject Button(Transform parent, string label, float x, float y, float w, float h, Color c, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject("btn");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = Spr();
            img.color = c;
            var b = go.AddComponent<Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            RT(go, x, y, w, h);
            Label(go.transform, label, 0, 0, h * 0.4f, Color.white);
            return go;
        }
    }
}
