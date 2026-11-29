using UnityEngine;
using UnityEngine.UI;

namespace GoldRaid
{
    // 背包面板：3x2 格子 + 「丢」按钮 + 关闭。打开时世界不冻结。
    public static class BagUI
    {
        static GameObject panel;
        static RectTransform[] dropBtns = new RectTransform[6];

        public static void Toggle()
        {
            if (GameManager.I.BagOpen) Close();
            else Open();
        }

        public static void Open()
        {
            if (panel != null) { Rebuild(); return; }
            panel = new GameObject("BagPanel");
            panel.transform.SetParent(HUD.Cv.transform, false);
            var pRt = panel.AddComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.offsetMin = Vector2.zero;
            pRt.offsetMax = Vector2.zero;

            // 全屏点击层：点面板以外任意处 = 关包
            var backdrop = new GameObject("backdrop");
            backdrop.transform.SetParent(panel.transform, false);
            var bimg = backdrop.AddComponent<Image>();
            bimg.color = new Color(0, 0, 0, 0.55f);
            var brt = backdrop.transform as RectTransform;
            brt.anchorMin = Vector2.zero; brt.anchorMax = Vector2.one;
            brt.offsetMin = Vector2.zero; brt.offsetMax = Vector2.zero;
            var bb = backdrop.AddComponent<Button>();
            bb.targetGraphic = bimg;
            bb.onClick.AddListener(Close);

            // 面板主体
            var body = new GameObject("body");
            body.transform.SetParent(panel.transform, false);
            var bimg2 = body.AddComponent<Image>();
            bimg2.color = new Color(0.04f, 0.05f, 0.07f, 0.97f);
            var brt2 = body.transform as RectTransform;
            brt2.anchorMin = new Vector2(0.5f, 0.5f); brt2.anchorMax = new Vector2(0.5f, 0.5f);
            brt2.pivot = new Vector2(0.5f, 0.5f);
            brt2.anchoredPosition = Vector2.zero;
            brt2.sizeDelta = new Vector2(640f, 560f);

            AddText(panel.transform, "🎒 背包", 0, 230, 34, new Color(0.94f, 0.7f, 0.16f), TextAnchor.MiddleCenter);
            AddText(panel.transform, "点「丢」扔到脚边 · 走上去自动捡回（满包捡不回）", 0, 195, 20, new Color(0.55f, 0.58f, 0.63f), TextAnchor.MiddleCenter);

            // 3x2 格子
            for (int i = 0; i < 6; i++)
            {
                int col = i % 3, row = i / 3;
                float x = (col - 1) * 210f;
                float y = -40f - row * 240f;
                var cell = new GameObject("cell" + i);
                cell.transform.SetParent(body.transform, false);
                var cimg = cell.AddComponent<Image>();
                cimg.color = new Color(0.08f, 0.1f, 0.13f, 1f);
                var crt = cell.transform as RectTransform;
                crt.anchorMin = new Vector2(0.5f, 0.5f); crt.anchorMax = new Vector2(0.5f, 0.5f);
                crt.anchoredPosition = new Vector2(x, y);
                crt.sizeDelta = new Vector2(190f, 210f);
                cimg.color = new Color(0.1f, 0.12f, 0.15f, 1f);
                dropBtns[i] = null;
                var label = AddText(cell.transform, "", 0, 55, 40, Color.white, TextAnchor.MiddleCenter);
                label.name = "emoji";
                var nm = AddText(cell.transform, "", 0, -5, 20, Color.white, TextAnchor.MiddleCenter);
                nm.name = "nm";
                var val = AddText(cell.transform, "", 0, -40, 24, Color.yellow, TextAnchor.MiddleCenter);
                val.name = "val";
                // 「丢」按钮
                var dgo = new GameObject("drop");
                dgo.transform.SetParent(cell.transform, false);
                var dimg = dgo.AddComponent<Image>();
                dimg.color = new Color(0.23f, 0.15f, 0.13f, 1f);
                var drt = dgo.transform as RectTransform;
                drt.anchorMin = new Vector2(0.5f, 0f); drt.anchorMax = new Vector2(0.5f, 0f);
                drt.pivot = new Vector2(0.5f, 0f);
                drt.anchoredPosition = new Vector2(0, 8f);
                drt.sizeDelta = new Vector2(110f, 56f);
                var db = dgo.AddComponent<Button>();
                db.targetGraphic = dimg;
                int idx = i;
                db.onClick.AddListener(() => Drop(idx));
                AddText(dgo.transform, "丢", 0, 0, 24, new Color(1f, 0.6f, 0.54f), TextAnchor.MiddleCenter);
                dropBtns[i] = drt;
            }
            AddText(panel.transform, "点空白 / 按 B / 点右上「背包」关包", 0, -250, 18, new Color(0.45f, 0.48f, 0.53f), TextAnchor.MiddleCenter);
            Rebuild();
        }

        static void Rebuild()
        {
            if (panel == null) return;
            for (int i = 0; i < 6; i++)
            {
                var cell = panel.transform.Find("body/cell" + i);
                if (cell == null) continue;
                var img = cell.GetComponent<Image>();
                Text eT = null, nT = null, vT = null;
                foreach (Transform ch in cell)
                {
                    var t = ch.GetComponent<Text>();
                    if (t == null) continue;
                    if (ch.name == "emoji") eT = t;
                    else if (ch.name == "nm") nT = t;
                    else if (ch.name == "val") vT = t;
                }
                if (i < LootBag.Items.Count)
                {
                    var it = LootBag.Items[i];
                    img.color = Color.Lerp(new Color(0.1f, 0.12f, 0.15f), it.col, 0.25f);
                    if (eT != null) eT.text = it.emo;
                    if (nT != null) { nT.text = it.n; nT.color = Color.white; }
                    if (vT != null) { vT.text = GameData.Money(it.v); vT.color = it.col; }
                }
                else
                {
                    img.color = new Color(0.06f, 0.075f, 0.09f, 1f);
                    if (eT != null) eT.text = "·";
                    if (nT != null) nT.text = "";
                    if (vT != null) vT.text = "";
                }
                var dgo = cell.Find("drop");
                if (dgo != null) dgo.gameObject.SetActive(i < LootBag.Items.Count);
            }
        }

        static void Drop(int i)
        {
            if (i >= LootBag.Items.Count) return;
            var it = LootBag.Drop(i);
            var P = PlayerCtrl.I;
            if (P != null)
            {
                Vector3 drop = P.transform.position + P.transform.forward * 1.5f + Vector3.up * 0.5f;
                drop.y = MapGen.H(drop.x, drop.z) + 0.5f;
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "drop";
                go.transform.position = drop;
                go.transform.localScale = Vector3.one * 0.4f;
                var c = go.GetComponent<BoxCollider>();
                if (c != null) c.isTrigger = true;
                var di = go.AddComponent<DroppedItem>();
                di.it = it;
            }
            GameManager.I.Toast("丢 " + it.n, new Color(1f, 0.7f, 0.48f));
            Rebuild();
        }

        public static void Close()
        {
            if (panel != null)
            {
                Object.Destroy(panel);
                panel = null;
            }
            for (int i = 0; i < 6; i++) dropBtns[i] = null;
        }

        static Text AddText(Transform parent, string s, float x, float y, float size, Color c, TextAnchor anchor)
        {
            var go = new GameObject("t");
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = s;
            t.fontSize = (int)size;
            t.color = c;
            t.alignment = anchor;
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var rt = go.transform as RectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(900, 100);
            t.raycastTarget = false;
            return t;
        }
    }
}
