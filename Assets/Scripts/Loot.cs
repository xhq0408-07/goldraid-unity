using UnityEngine;
using System.Collections.Generic;

namespace GoldRaid
{
    public struct LootItem
    {
        public string n, emo;
        public int v;
        public int rar;
        public Color col => GameData.RarityColor(rar);
        public static LootItem Make(int tier, int v)
        {
            int idx = Mathf.Clamp(GameData.Rand(0, 2) + tier * 2, 0, 9);
            var def = GameData.Loots[idx];
            int val = (int)(def.baseVal * (1f + tier * 0.8f) * (v > 0 ? v : 1f));
            return new LootItem { n = def.n, emo = def.emo, v = val, rar = GameData.RarityOf(val) };
        }
    }

    // 背包（静态，单局内有效）
    public static class LootBag
    {
        public const int Max = 6;
        public static readonly List<LootItem> Items = new List<LootItem>();
        public static int Value() { int s = 0; foreach (var i in Items) s += i.v; return s; }
        public static bool TryAdd(LootItem it)
        {
            if (Items.Count >= Max) return false;
            Items.Add(it);
            return true;
        }
        public static LootItem Drop(int i)
        {
            if (i < 0 || i >= Items.Count) return new LootItem();
            var it = Items[i];
            Items.RemoveAt(i);
            return it;
        }
        public static void Clear() { Items.Clear(); }
    }

    // 地上的掉落物：稀有度色发光小立方，走过去自动捡回
    public class DroppedItem : MonoBehaviour
    {
        public LootItem it;
        float baseY, t;

        void Start()
        {
            baseY = transform.position.y;
            t = Random.value * 6.28f;
            var m = GetComponent<MeshRenderer>();
            var mat = new Material(m.sharedMaterial) { color = it.col };
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", it.col);
            m.material = mat;
            var c = GetComponent<BoxCollider>();
            if (c != null) c.isTrigger = true;
        }

        void Update()
        {
            t += Time.deltaTime * 3f;
            transform.position = new Vector3(transform.position.x, baseY + 0.35f + Mathf.Sin(t) * 0.12f, transform.position.z);
            transform.Rotate(0, 60f * Time.deltaTime, 0);
        }

        void OnTriggerEnter(Collider o)
        {
            if (GameManager.I == null || !GameManager.I.RaidActive) return;
            var p = o.GetComponentInParent<PlayerCtrl>();
            if (p == null) return;
            if (LootBag.TryAdd(it))
            {
                GameManager.I.Toast("+ " + it.n + "  " + GameData.Money(it.v), it.col);
                Destroy(gameObject);
            }
            else if (!warned)
            {
                warned = true;
                GameManager.I.Toast("背包满了，捡不回 " + it.n, new Color(1f, 0.6f, 0.6f));
            }
        }
        bool warned;
    }

    // 物资箱：靠近长按 1.1s 开
    public class LootCrate : MonoBehaviour
    {
        public int tier;
        public bool open;
        float progress;
        Material mat, bandMat;

        void Start()
        {
            mat = GetComponent<MeshRenderer>().material;
            var band = transform.Find("B");
            if (band != null) bandMat = band.GetComponent<MeshRenderer>().material;
            var c = GetComponent<BoxCollider>();
            if (c != null) c.isTrigger = true;
        }

        void Update()
        {
            if (open || GameManager.I == null || !GameManager.I.RaidActive) return;
            var p = PlayerCtrl.I;
            if (p == null) return;
            float d = Vector3.Distance(transform.position, p.transform.position);
            if (d < 3f)
            {
                progress += Time.deltaTime;
                HUD.CrateProgress = Mathf.Clamp01(progress / 1.1f);
                if (progress >= 1.1f) Open();
            }
            else
            {
                progress = Mathf.Max(0f, progress - Time.deltaTime * 2f);
                HUD.CrateProgress = 0f;
            }
        }

        void Open()
        {
            open = true;
            var band = transform.Find("B");
            if (band != null) band.gameObject.SetActive(false);
            mat.color = new Color(0.35f, 0.26f, 0.14f);
            GameManager.I.Toast("打开物资箱", new Color(1f, 0.85f, 0.5f));
            int n = 2 + tier;
            var P = PlayerCtrl.I;
            for (int i = 0; i < n; i++)
            {
                var it = LootItem.Make(tier, 0);
                if (LootBag.TryAdd(it))
                    GameManager.I.Toast("+ " + it.n + "  " + GameData.Money(it.v), it.col);
                else
                {
                    // 包满：掉在地上
                    Vector3 drop = P.transform.position + P.transform.forward * 1.5f + Vector3.up * 0.5f;
                    drop.y = MapGen.H(drop.x, drop.z) + 0.5f;
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "drop";
                    go.transform.position = drop;
                    go.transform.localScale = Vector3.one * 0.4f;
                    var di = go.AddComponent<DroppedItem>();
                    di.it = it;
                }
            }
            // 开完的箱子暗下去
            if (bandMat != null) bandMat.color = new Color(0.4f, 0.3f, 0.15f);
        }
    }

    // 撤离点：站在上面 6s 成功
    public class ExtPad : MonoBehaviour
    {
        public float Stay { get; private set; }
        bool inPad;
        Material ringMat;

        void Start()
        {
            var ring = transform.Find("Ring");
            if (ring != null) ringMat = ring.GetComponent<MeshRenderer>().material;
            var c = GetComponent<BoxCollider>();
            if (c != null) c.isTrigger = true;
        }

        void OnTriggerEnter(Collider o)
        {
            if (o.GetComponentInParent<PlayerCtrl>() != null) inPad = true;
        }
        void OnTriggerExit(Collider o)
        {
            if (o.GetComponentInParent<PlayerCtrl>() != null) inPad = false;
        }

        void Update()
        {
            if (GameManager.I == null || !GameManager.I.RaidActive) return;
            Stay = inPad ? Stay + Time.deltaTime : 0f;
            HUD.Extract = Stay / 6f;
            if (ringMat != null) ringMat.SetColor("_EmissionColor", new Color(1f, 0.85f, 0.3f) * (1.2f + 0.6f * Mathf.Sin(Time.time * 4f)));
            if (Stay >= 6f) GameManager.I.Won();
        }
    }
}
