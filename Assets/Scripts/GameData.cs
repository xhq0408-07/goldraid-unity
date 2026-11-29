using UnityEngine;

namespace GoldRaid
{
    // 共享数据 + 小工具。全部静态，避免脚本间循环依赖。
    public static class GameData
    {
        // ---- 稀有度（红=至宝 最高 … 白=普通） ----
        public struct Rarity
        {
            public string nm;
            public Color col;
            public Rarity(string n, Color c) { nm = n; col = c; }
        }
        public static readonly Rarity[] RarityList =
        {
            new Rarity("普通", new Color(0.85f,0.87f,0.89f)),
            new Rarity("优良", new Color(0.29f,0.87f,0.50f)),
            new Rarity("稀有", new Color(0.29f,0.66f,1.00f)),
            new Rarity("史诗", new Color(0.70f,0.42f,1.00f)),
            new Rarity("传说", new Color(1.00f,0.82f,0.12f)),
            new Rarity("至宝", new Color(1.00f,0.23f,0.19f)),
        };
        public static int RarityOf(int v) =>
            v >= 2500 ? 5 : v >= 1000 ? 4 : v >= 400 ? 3 : v >= 180 ? 2 : v >= 80 ? 1 : 0;
        public static Color RarityColor(int rar) => RarityList[rar].col;
        public static string RarityName(int rar) => RarityList[rar].nm;

        // ---- 武器 ----
        public struct Wpn
        {
            public string id, name, ds;
            public int dmg, mag;
            public float ivl, spread;
            public Wpn(string id, string name, string ds, int dmg, int mag, float ivl, float spread)
            { this.id = id; this.name = name; this.ds = ds; this.dmg = dmg; this.mag = mag; this.ivl = ivl; this.spread = spread; }
        }
        public static readonly Wpn[] Weapons =
        {
            new Wpn("p92","P92 手枪","便宜耐用",22,15,0.12f,0.008f),
            new Wpn("ak","AKM 突击步枪","均衡",34,30,0.10f,0.012f),
            new Wpn("m4","M4 卡宾枪","精准",28,30,0.09f,0.009f),
            new Wpn("mg","轻机枪","泼水",24,50,0.06f,0.020f),
        };
        public static Wpn WpnOf(string id){ foreach(var w in Weapons) if(w.id==id) return w; return Weapons[0]; }

        // ---- 护甲 ----
        public struct Arm
        {
            public string id, name;
            public int def;
            public float price;
            public Arm(string id, string name, int def, float price) { this.id = id; this.name = name; this.def = def; this.price = price; }
        }
        public static readonly Arm[] Armors =
        {
            new Arm("none","无护甲",0,0f),
            new Arm("lite","轻甲(减伤20%)",20,500f),
            new Arm("heavy","重甲(减伤40%)",40,1500f),
        };
        public static Arm ArmOf(string id){ foreach(var a in Armors) if(a.id==id) return a; return Armors[0]; }

        // ---- 地图 ----
        public struct Map
        {
            public string id, name, ds;
            public int tier, enemies, crates, need;
            public Map(string id, string name, string ds, int tier, int enemies, int crates, int need)
            { this.id = id; this.name = name; this.ds = ds; this.tier = tier; this.enemies = enemies; this.crates = crates; this.need = need; }
        }
        public static readonly Map[] Maps =
        {
            new Map("warehouse","一号仓库","开阔 · 新手友好",1,6,10,0),
            new Map("yard","露天货场","中威胁 · 显卡金条",2,9,14,1),
            new Map("depot","军事货站","高价值 · CPU密码箱",3,12,18,3),
        };

        // ---- 物资 ----
        public struct LootDef
        {
            public string n, emo;
            public int baseVal;
            public LootDef(string n, string emo, int baseVal) { this.n = n; this.emo = emo; this.baseVal = baseVal; }
        }
        public static readonly LootDef[] Loots =
        {
            new LootDef("铜零件","⚙",30), new LootDef("铁屑","铁",60),
            new LootDef("电子废料","电",120), new LootDef("银币","银",260),
            new LootDef("手表","表",520), new LootDef("医疗物资","药",900),
            new LootDef("古董花瓶","瓶",1400), new LootDef("显卡","卡",2200),
            new LootDef("金条","金",3400), new LootDef("密码箱","箱",5200),
        };

        public static float Rand(float a, float b) => Mathf.Lerp(a,b,Random.value);
        public static int Rand(int a, int b) => Random.Range(a, b+1);
        public static Vector3 RandVec(float r)
        {
            float a = Random.Range(0f, Mathf.PI*2f);
            return new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * Random.Range(0f, r);
        }
        public static string Money(int v)
        {
            if (v >= 10000) return (v/10000f).ToString("0.#") + "w";
            return v.ToString();
        }
    }
}
