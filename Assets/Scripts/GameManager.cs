using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

namespace GoldRaid
{
    // 主流程：菜单 → 出击 → 撤离/阵亡 → 结算。单脚本驱动，场景里只挂这一个。
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I;

        public bool RaidActive, Paused, BagOpen;
        public int Kills;
        public readonly List<Vector3> EnemyDots = new List<Vector3>();
        public readonly List<Vector3> ExtractDots = new List<Vector3>();

        GameObject worldRoot, menuRoot, pauseRoot, resultRoot;
        int selectedMap = 0;
        List<GameObject> liveEnemies;

        void Awake()
        {
            I = this;
            SaveSystem.Load();
            BuildEnvironment();
            HUD.Init();
            BuildMenu();
        }

        void BuildEnvironment()
        {
            // 太阳
            if (GameObject.Find("Sun") == null)
            {
                var sun = new GameObject("Sun");
                sun.AddComponent<Light>().type = LightType.Directional;
                sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            }
            RenderSettings.ambientLight = new Color(0.5f, 0.52f, 0.58f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.55f, 0.62f, 0.7f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 260f;
        }

        // ---------- 菜单 ----------
        void BuildMenu()
        {
            menuRoot = new GameObject("Menu");
            menuRoot.transform.SetParent(HUD.Cv.transform, false);
            UIG.Label(menuRoot.transform, "摸金行动", 0, 950, 54, new Color(0.94f, 0.7f, 0.16f));
            var money = UIG.Label(menuRoot.transform, "钱 " + GameData.Money((int)SaveSystem.Money) + " · 出击 " + SaveSystem.Raids + " · 撤离 " + SaveSystem.Ext, 0, 880, 24, Color.white);
            var maps = UIG.Panel(menuRoot.transform, "maps", 0, 700, 900, 320, new Color(0.05f, 0.07f, 0.09f, 0.9f));
            UIG.Label(maps.transform, "选择战区", 0, 140, 26, new Color(0.8f, 0.85f, 0.9f));
            for (int i = 0; i < GameData.Maps.Length; i++)
            {
                int idx = i;
                var m = GameData.Maps[i];
                bool locked = SaveSystem.Ext < m.need;
                var card = UIG.Button(maps.transform, m.name + (locked ? "（需撤离 " + m.need + " 次）" : ""), -280 + i * 280, 40, 250, 120, new Color(0.12f, 0.15f, 0.19f),
                    () => { if (!Locked(idx)) { selectedMap = idx; RefreshMenu(); } });
            }
            var gear = UIG.Panel(menuRoot.transform, "gear", 0, 330, 900, 260, new Color(0.05f, 0.07f, 0.09f, 0.9f));
            UIG.Label(gear.transform, "装备", 0, 100, 24, new Color(0.8f, 0.85f, 0.9f));
            // 武器
            for (int i = 0; i < GameData.Weapons.Length; i++)
            {
                int wIdx = i;
                var w = GameData.Weapons[i];
                bool owned = SaveSystem.OwnsWeapon(w.id);
                string label = w.name + (owned ? (SaveSystem.Weapon == w.id ? " ✓" : "") : " $" + (int)(w.dmg * 20f));
                UIG.Button(gear.transform, label, -280 + i * 190, 10, 180, 60, owned ? new Color(0.1f, 0.3f, 0.2f) : new Color(0.15f, 0.15f, 0.2f),
                    () =>
                    {
                        if (owned) { SaveSystem.Weapon = w.id; SaveSystem.Save(); }
                        else SaveSystem.BuyWeapon(w.id, w.dmg * 20f);
                        RefreshMenu();
                    });
            }
            // 护甲
            UIG.Label(gear.transform, "护甲", 0, -50, 20, Color.gray);
            for (int i = 0; i < GameData.Armors.Length; i++)
            {
                int aIdx = i;
                var a = GameData.Armors[i];
                bool owned = SaveSystem.OwnsArmor(a.id);
                UIG.Button(gear.transform, a.name + (owned ? (SaveSystem.Armor == a.id ? " ✓" : "") : " $" + (int)a.price), -280 + i * 190, -90, 180, 50, owned ? new Color(0.1f, 0.3f, 0.2f) : new Color(0.15f, 0.15f, 0.2f),
                    () =>
                    {
                        if (owned) { SaveSystem.Armor = a.id; SaveSystem.Save(); }
                        else SaveSystem.BuyArmor(a.id, a.price);
                        RefreshMenu();
                    });
            }
            UIG.Button(menuRoot.transform, "出 击", 0, 120, 400, 90, new Color(0.85f, 0.65f, 0.15f), () => StartRaid(selectedMap));
            UIG.Button(menuRoot.transform, "清空存档", 0, 20, 300, 50, new Color(0.4f, 0.15f, 0.15f), () => { SaveSystem.ResetAll(); RefreshMenu(); });
        }
        bool Locked(int i) => SaveSystem.Ext < GameData.Maps[i].need;
        void RefreshMenu()
        {
            if (menuRoot == null) return;
            Destroy(menuRoot);
            BuildMenu();
        }

        // ---------- 出击 ----------
        public void StartRaid(int mapIdx)
        {
            if (menuRoot != null) Destroy(menuRoot);
            LootBag.Clear();
            Kills = 0;
            SaveSystem.Raids++;
            var map = GameData.Maps[mapIdx];
            List<GameObject> _crates;
            MapGen.Build(map.tier, out _crates, out var enemies, out var pads);
            liveEnemies = new List<GameObject>(enemies);
            ExtractDots.Clear();
            foreach (var p in pads) ExtractDots.Add(p.transform.position);

            // 玩家
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            player.transform.position = MapGen.SpawnPos + Vector3.up * 1f;
            player.transform.rotation = Quaternion.identity;
            Destroy(player.GetComponent<Collider>());
            var prb = player.GetComponent<Rigidbody>();
            if (prb != null) Destroy(prb);
            var pctrl = player.AddComponent<PlayerCtrl>();
            var camGo = new GameObject("Cam");
            camGo.transform.SetParent(player.transform);
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.backgroundColor = new Color(0.55f, 0.62f, 0.7f);
            camGo.transform.localPosition = new Vector3(0, 1.6f, 0);
            pctrl.Init();
            pctrl.armor = GameData.ArmOf(SaveSystem.Armor).def;
            pctrl.meds = SaveSystem.Meds;
            pctrl.ResetAmmo();

            // 出生保护：前 5 秒不掉血
            Invoke("BeginRaid", 0.2f);
            menuRoot = null;
            RaidActive = true;
            Paused = false;
            BagOpen = false;
            HUD.Toast("进入 " + map.name, new Color(0.6f, 0.9f, 0.6f));
        }
        void BeginRaid() { }

        public void Won()
        {
            if (!RaidActive) return;
            RaidActive = false;
            SaveSystem.Ext++;
            SaveSystem.Kills += Kills;
            int total = LootBag.Value();
            SaveSystem.Money += total * 0.85f;
            SaveSystem.Save();
            ShowResult("撤离成功", "带出物资价值 " + GameData.Money(total) + "（按 85% 折价）", new Color(0.6f, 0.9f, 0.6f));
        }
        public void Lost()
        {
            if (!RaidActive) return;
            RaidActive = false;
            SaveSystem.Deaths++;
            SaveSystem.Kills += Kills;
            int saved = 0;
            if (LootBag.Items.Count > 0)
            {
                saved = LootBag.Items[0].v;
                SaveSystem.Money += saved * 0.85f;
            }
            SaveSystem.Save();
            ShowResult("阵 亡", saved > 0 ? "保险带出 1 件 " + GameData.Money(saved) + "（按 85% 折价）" : "全部物资损失", new Color(0.9f, 0.4f, 0.35f));
        }

        public void OnEnemyKilled(Enemy e)
        {
            Kills++;
            if (Random.value < 0.7f && LootBag.Items.Count < LootBag.Max)
            {
                var it = LootItem.Make(e.tier, 0);
                LootBag.TryAdd(it);
                HUD.Toast("缴获 " + it.n + " " + GameData.Money(it.v), new Color(0.62f, 0.9f, 0.63f));
            }
        }

        public int AliveEnemies()
        {
            int n = 0;
            foreach (var e in liveEnemies)
                if (e != null) n++;
            return n;
        }

        // 每帧：收集存活敌人位置（小地图点）
        void Update()
        {
            HUD.Update();
            EnemyDots.Clear();
            for (int i = liveEnemies != null ? liveEnemies.Count - 1 : -1; i >= 0; i--)
            {
                var e = liveEnemies[i];
                if (e == null) { liveEnemies.RemoveAt(i); continue; }
                var en = e.GetComponent<Enemy>();
                if (en != null && en.IsDead) { liveEnemies.RemoveAt(i); continue; }
                EnemyDots.Add(e.transform.position);
            }
        }

        public void ToggleBag()
        {
            if (!RaidActive || Paused) return;
            BagOpen = !BagOpen;
            if (BagOpen) BagUI.Open();
            else BagUI.Close();
        }

        public void TogglePause()
        {
            if (!RaidActive) return;
            Paused = !Paused;
            if (Paused)
            {
                var p = UIG.Panel(HUD.Cv.transform, "pause", 0, 0, 600, 360, new Color(0.03f, 0.04f, 0.05f, 0.92f));
                pauseRoot = p;
                UIG.Label(p.transform, "已暂停", 0, 120, 40, new Color(0.94f, 0.7f, 0.16f));
                UIG.Label(p.transform, "击杀 " + Kills + " · 背包 " + LootBag.Items.Count + "/6 · " + GameData.Money(LootBag.Value()), 0, 60, 20, Color.gray);
                UIG.Button(p.transform, "继续行动", 0, -30, 300, 60, new Color(0.85f, 0.65f, 0.15f), () => { Paused = false; Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; if (pauseRoot != null) Destroy(pauseRoot); pauseRoot = null; });
                UIG.Button(p.transform, "放弃撤离（丢货保装备）", 0, -110, 300, 50, new Color(0.45f, 0.2f, 0.2f), () => { if (pauseRoot != null) Destroy(pauseRoot); pauseRoot = null; Paused = false; Lost(); });
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
            {
                if (pauseRoot != null) { Destroy(pauseRoot); pauseRoot = null; }
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        void ShowResult(string title, string sub, Color c)
        {
            if (resultRoot != null) Destroy(resultRoot);
            var r = UIG.Panel(HUD.Cv.transform, "result", 0, 0, 700, 400, new Color(0.03f, 0.04f, 0.05f, 0.95f));
            resultRoot = r;
            UIG.Label(r.transform, title, 0, 110, 48, c);
            UIG.Label(r.transform, sub, 0, 40, 24, Color.white);
            UIG.Label(r.transform, "钱 " + GameData.Money((int)SaveSystem.Money), 0, -10, 26, new Color(0.94f, 0.7f, 0.16f));
            UIG.Button(r.transform, "返 回 基 地", 0, -130, 300, 64, new Color(0.85f, 0.65f, 0.15f), () => BackToMenu());
        }

        void BackToMenu()
        {
            for (int t = 1; t <= 3; t++)
            {
                var wo = GameObject.Find("World_t" + t);
                if (wo != null) Destroy(wo);
            }
            var fx = GameObject.Find("FxRoot");
            if (fx != null) Destroy(fx);
            var pl = GameObject.Find("Player");
            if (pl != null) Destroy(pl);
            if (PlayerCtrl.I != null) PlayerCtrl.I = null;
            LootBag.Clear();
            BagOpen = false;
            BagUI.Close();
            BuildMenu();
            SaveSystem.Save();
        }

        public void Toast(string s, Color c) => HUD.Toast(s, c);
    }
}
