using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace GoldRaid
{
    // HUD：血条/护甲/弹药/背包/小地图/提示/命中闪/伤害闪/按钮
    public static class HUD
    {
        public static Canvas Cv;
        public static float CrateProgress, Extract, HitMark, DamageFlash;

        // 触屏按钮命中区（InputCtrl 读取）
        public static RectTransform fireRt, reloadRt, healRt, jumpRt, crouchRt, swapRt, bagRt;

        static Image hpFill, armorFill, extractFill, crateFill;
        static Text ammo, bag, stats, title;
        static RectTransform mmRoot;
        static readonly List<RectTransform> mmEnemy = new List<RectTransform>();
        static readonly List<RectTransform> mmExt = new List<RectTransform>();
        static RectTransform mmPlayer;
        static readonly List<(Text t, float tm)> Toasts = new List<(Text, float)>();
        static Image flash;
        static Text bagBtnTxt;
        static Sprite whiteSpr;

        static Font Font() => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static void Init()
        {
            if (Cv != null) return;
            var go = new GameObject("Canvas");
            Object.DontDestroyOnLoad(go);
            Cv = go.AddComponent<Canvas>();
            Cv.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = go.AddComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1080, 2400);
            go.AddComponent<GraphicRaycaster>();

            whiteSpr = MakeSprite();

            // 伤害闪（全屏）
            flash = Stretch(go.transform, new Color(1f, 0.15f, 0.15f, 0f));

            // 血条 / 护甲
            Rect(go.transform, 40, -70, 560, 26, new Color(0.05f, 0.07f, 0.09f, 0.8f));
            hpFill = Bar(go.transform, 42, -68, 556, 22, new Color(0.27f, 0.75f, 0.38f));
            Rect(go.transform, 40, -44, 560, 16, new Color(0.05f, 0.07f, 0.09f, 0.8f));
            armorFill = Bar(go.transform, 42, -42, 556, 12, new Color(0.35f, 0.65f, 0.9f));
            armorFill.gameObject.SetActive(false);
            title = Txt(go.transform, "血 100", 640, -60, 30, TextAnchor.MiddleLeft, Color.white, 400, 50);

            // 弹药 / 背包 / 击杀
            ammo = Txt(go.transform, "30 / 240", -60, 380, 44, TextAnchor.MiddleRight, Color.white, 500, 70);
            bag = Txt(go.transform, "背包 0/6", 40, 320, 26, TextAnchor.MiddleLeft, new Color(0.94f, 0.7f, 0.16f), 600, 40);
            stats = Txt(go.transform, "击杀 0 · 剩敌 0", 40, 290, 22, TextAnchor.MiddleLeft, new Color(0.6f, 0.64f, 0.7f), 600, 36);

            // 撤离 / 开箱进度条
            Rect(Cv.transform, -150, -620, 300, 40, new Color(0.05f, 0.07f, 0.09f, 0.75f));
            extractFill = Bar(Cv.transform, -148, -618, 296, 16, new Color(0.94f, 0.7f, 0.16f));
            extractFill.gameObject.SetActive(false);
            Txt(Cv.transform, "撤离点：站 6 秒", 0, -655, 20, TextAnchor.MiddleCenter, new Color(0.94f, 0.7f, 0.16f), 400, 30);
            Rect(Cv.transform, -125, -556, 250, 26, new Color(0.05f, 0.07f, 0.09f, 0.75f));
            crateFill = Bar(Cv.transform, -123, -554, 246, 12, new Color(0.94f, 0.85f, 0.54f));
            crateFill.gameObject.SetActive(false);
            Txt(Cv.transform, "搜刮中…", 0, -584, 16, TextAnchor.MiddleCenter, new Color(1f, 0.9f, 0.54f), 300, 26);

            BuildMinimap();
            BuildButtons();
        }

        static void BuildMinimap()
        {
            var mm = new GameObject("Minimap");
            mm.transform.SetParent(Cv.transform, false);
            var mmI = mm.AddComponent<Image>();
            mmI.sprite = MakeMapSprite();
            mmI.color = new Color(1, 1, 1, 0.85f);
            mmI.raycastTarget = false;
            mmRoot = mm.transform as RectTransform;
            SetRT(mmRoot, 130, -870, 180, 180);
            mmPlayer = Dot(mmRoot, Color.white, 8);
        }

        static void BuildButtons()
        {
            // 右下：开火（大）
            BagBtn("btnFire", "开火", -320, 260, 150, 150, r => fireRt = r);
            BagBtn("btnReload", "换弹", -480, 400, 96, 96, r => reloadRt = r);
            BagBtn("btnHeal", "医疗", -500, 180, 96, 96, r => healRt = r);
            BagBtn("btnJump", "跳", -260, 430, 96, 96, r => jumpRt = r);
            BagBtn("btnCrouch", "蹲", -460, 530, 84, 84, r => crouchRt = r);
            BagBtn("btnSwap", "切刀", -280, 560, 84, 84, r => swapRt = r);
            // 右上：背包
            BagBtn("btnBag", "背包", 380, -940, 120, 120, r => { bagRt = r; });
            var bagGo = FindChild(Cv.transform, "btnBag");
            if (bagGo != null) bagBtnTxt = bagGo.GetComponentInChildren<Text>();
        }
        static GameObject FindChild(Transform p, string n)
        {
            for (int i = 0; i < p.childCount; i++) if (p.GetChild(i).name == n) return p.GetChild(i).gameObject;
            return null;
        }

        // ---------- uGUI 小工具 ----------
        static Sprite MakeSprite()
        {
            var t = new Texture2D(2, 2) { name = "white" };
            var px = new Color[4];
            for (int i = 0; i < 4; i++) px[i] = Color.white;
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f));
        }
        static GameObject Rect(Transform parent, float x, float y, float w, float h, Color c)
        {
            var go = new GameObject("r");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = whiteSpr;
            img.color = c;
            img.raycastTarget = false;
            SetRT(go.transform as RectTransform, x, y, w, h);
            return go;
        }
        static Image Bar(Transform parent, float x, float y, float w, float h, Color c)
        {
            var go = Rect(parent, x, y, w, h, c);
            var img = go.GetComponent<Image>();
            img.type = Image.Type.Filled;
            img.fillAmount = 1f;
            return img;
        }
        static void SetRT(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }
        static Image Stretch(Transform parent, Color c)
        {
            var go = new GameObject("full");
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = whiteSpr;
            img.color = c;
            img.raycastTarget = false;
            var rt = go.transform as RectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return img;
        }
        static Text Txt(Transform parent, string s, float x, float y, float size, TextAnchor anchor, Color c, float w, float h)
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
            SetRT(go.transform as RectTransform, x, y, w, h);
            return t;
        }
        static RectTransform Dot(Transform parent, Color c, float s)
        {
            var go = Rect(parent, 0, 0, s, s, c);
            return go.transform as RectTransform;
        }
        static void BagBtn(string name, string label, float x, float y, float w, float h, System.Action<RectTransform> onReady)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Cv.transform, false);
            var img = go.AddComponent<Image>();
            img.sprite = whiteSpr;
            img.color = new Color(0.06f, 0.09f, 0.12f, 0.72f);
            var rt = go.transform as RectTransform;
            SetRT(rt, x, y, w, h);
            go.AddComponent<Button>().targetGraphic = img;
            var t = Txt(go.transform, label, 0, 0, h * 0.42f, TextAnchor.MiddleCenter, Color.white, w, h);
            t.raycastTarget = false;
            onReady(rt);
        }

        static Sprite MakeMapSprite()
        {
            int n = 64;
            var t = new Texture2D(n, n) { name = "minimap" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float h = MapGen.H(x * MapGen.Tile, y * MapGen.Tile);
                    px[y * n + x] = h < MapGen.WaterLevel + 0.4f
                        ? new Color(0.13f, 0.34f, 0.52f)
                        : new Color(0.30f, 0.36f, 0.26f);
                }
            t.SetPixels(px);
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
        }

        // ---------- 每帧 ----------
        public static void Update()
        {
            if (Cv == null || GameManager.I == null || !GameManager.I.RaidActive) return;
            var P = PlayerCtrl.I;
            if (P == null) return;

            hpFill.fillAmount = P.hp / P.maxhp;
            hpFill.color = P.hp > 30 ? new Color(0.27f, 0.75f, 0.38f) : new Color(0.9f, 0.28f, 0.3f);
            armorFill.gameObject.SetActive(P.armor > 0.5f);
            armorFill.fillAmount = P.armor / 40f;
            title.text = "血 " + Mathf.Ceil(P.hp);
            ammo.text = P.knife ? "匕 首" : P.mag + " / " + P.reserve;
            bag.text = "背包 " + LootBag.Items.Count + "/6 · " + GameData.Money(LootBag.Value());
            stats.text = "击杀 " + GameManager.I.Kills + " · 剩敌 " + GameManager.I.AliveEnemies();

            if (bagBtnTxt != null)
                bagBtnTxt.color = GameManager.I.BagOpen ? new Color(0.9f, 0.28f, 0.3f) : new Color(0.94f, 0.7f, 0.16f);

            if (HitMark > 0)
            {
                HitMark -= Time.unscaledDeltaTime;
                SetMark(true);
            }
            else SetMark(false);

            if (DamageFlash > 0)
            {
                DamageFlash -= Time.unscaledDeltaTime * 1.6f;
                flash.color = new Color(1f, 0.15f, 0.15f, Mathf.Clamp01(DamageFlash) * 0.5f);
            }
            else
            {
                float low = P.hp < 30 && P.hp > 0 ? (Mathf.Sin(Time.time * 6f) + 1f) * 0.5f * 0.12f * (1f - P.hp / 30f) : 0f;
                flash.color = new Color(0.67f, 0.13f, 0.13f, low);
            }

            if (extractFill != null)
            {
                extractFill.fillAmount = Extract;
                extractFill.gameObject.SetActive(Extract > 0.01f);
            }
            if (crateFill != null)
            {
                crateFill.fillAmount = CrateProgress;
                crateFill.gameObject.SetActive(CrateProgress > 0.01f);
            }

            if (mmRoot != null)
            {
                float mapW = MapGen.Grid * MapGen.Tile;
                float s = 180f / mapW;
                float px2 = Mathf.Clamp(P.transform.position.x, 0, mapW) * s - 90f;
                float pz2 = Mathf.Clamp(P.transform.position.z, 0, mapW) * s - 90f;
                mmPlayer.anchoredPosition = new Vector2(px2, pz2);

                for (int i = mmEnemy.Count - 1; i >= 0; i--)
                    if (i >= GameManager.I.EnemyDots.Count) { Object.Destroy(mmEnemy[i].gameObject); mmEnemy.RemoveAt(i); }
                while (mmEnemy.Count < GameManager.I.EnemyDots.Count)
                    mmEnemy.Add(Dot(mmRoot, new Color(1f, 0.35f, 0.29f), 6));
                for (int i = 0; i < GameManager.I.EnemyDots.Count; i++)
                    mmEnemy[i].anchoredPosition = new Vector2(GameManager.I.EnemyDots[i].x * s - 90f, GameManager.I.EnemyDots[i].z * s - 90f);

                if (mmExt.Count != GameManager.I.ExtractDots.Count)
                {
                    foreach (var d in mmExt) if (d != null) Object.Destroy(d.gameObject);
                    mmExt.Clear();
                    for (int i = 0; i < GameManager.I.ExtractDots.Count; i++)
                        mmExt.Add(Dot(mmRoot, new Color(1f, 0.85f, 0.3f), 7));
                }
                for (int i = 0; i < mmExt.Count; i++)
                    mmExt[i].anchoredPosition = new Vector2(GameManager.I.ExtractDots[i].x * s - 90f, GameManager.I.ExtractDots[i].z * s - 90f);
            }

            for (int i = Toasts.Count - 1; i >= 0; i--)
            {
                var (t, tm) = Toasts[i];
                float n = tm - Time.unscaledDeltaTime;
                if (n <= 0 || t == null)
                {
                    if (t != null) Object.Destroy(t.gameObject);
                    Toasts.RemoveAt(i);
                }
                else
                {
                    t.color = new Color(t.color.r, t.color.g, t.color.b, Mathf.Clamp01(n));
                    Toasts[i] = (t, n);
                }
            }
        }

        static bool markShown;
        static Text markTxt;
        static void SetMark(bool on)
        {
            if (on == markShown) return;
            markShown = on;
            if (on)
            {
                if (markTxt == null)
                {
                    markTxt = Txt(Cv.transform, "✕", 0, 0, 64, TextAnchor.MiddleCenter, new Color(1f, 0.29f, 0.23f), 120, 120);
                    markTxt.raycastTarget = false;
                }
                markTxt.gameObject.SetActive(true);
            }
            else if (markTxt != null)
                markTxt.gameObject.SetActive(false);
        }

        public static void Toast(string s, Color c)
        {
            if (Cv == null) return;
            var t = Txt(Cv.transform, s, -300, 620 - Toasts.Count * 40, 24, TextAnchor.MiddleLeft, c, 800, 40);
            Toasts.Add((t, 2.5f));
        }
    }
}
