using UnityEngine;
using System.Collections.Generic;

namespace GoldRaid
{
    // 程序化地图：高度场地形 / 水面 / 树 / 房子 / 油桶沙袋 / 物资箱 / 撤离点 / 敌人
    public static class MapGen
    {
        public const float Tile = 1.5f;
        public const int Grid = 64;
        public const float WaterLevel = -1.5f;
        static int seed = 1;

        public static Vector3 SpawnPos = new Vector3(12, 0, 12);
        static List<Vector3> Extracts = new List<Vector3>();

        // 高度场
        public static float H(float x, float z)
        {
            float h = Mathf.Sin(x * 0.06f) * 2.2f + Mathf.Cos(z * 0.05f + x * 0.03f) * 1.8f;
            h += Mathf.Sin((x + z) * 0.11f) * 1.2f;
            // 水道：靠近 (30, 58) 的下凹
            float dx = x - 30, dz = z - 58;
            h -= 4.0f * Mathf.Exp(-(dx * dx * 0.006f + dz * dz * 0.010f));
            // 出生点与撤离点压平
            float dS = (x - SpawnPos.x) * (x - SpawnPos.x) + (z - SpawnPos.z) * (z - SpawnPos.z);
            h = Mathf.Lerp(0f, h, Clamp01(dS / 64f));
            for (int i = 0; i < Extracts.Count; i++)
            {
                float dx2 = x - Extracts[i].x, dz2 = z - Extracts[i].z;
                float d = dx2 * dx2 + dz2 * dz2;
                h = Mathf.Lerp(0f, h, Clamp01(d / 80f));
            }
            return h;
        }
        static float Clamp01(float f) { f *= 1.8f; return f < 0 ? 0f : (f > 1 ? 1f : f); }

        // 世界根
        public static Transform Root;
        public static void Build(int tier, out List<GameObject> crates, out List<GameObject> enemies, out List<GameObject> pads)
        {
            Random.InitState(seed + tier * 77);
            seed++;
            Root = new GameObject("World_t" + tier).transform;
            // 先定 4 个撤离点（四角偏内），再压平/建地形
            Extracts.Clear();
            AddExtract(8, 88); AddExtract(88, 8); AddExtract(88, 88); AddExtract(8, 46);
            BuildTerrain();
            BuildWater();
            BuildProps(tier);
            BuildHouses(tier);
            BuildTrees();
            BuildCrates(tier, out crates);
            BuildPads(out pads);
            BuildEnemies(tier, out enemies);
        }
        static void AddExtract(int x, int z)
        {
            float wx = x * Tile, wz = z * Tile;
            Extracts.Add(new Vector3(wx, 0, wz));
        }

        static Material Mat(Color c, bool emissive = false)
        {
            var m = new Material(Shader.Find("Standard")) { color = c };
            if (emissive) m.EnableKeyword("_EMISSION");
            return m;
        }

        static void BuildTerrain()
        {
            int n = Grid, v = n + 1;
            var mesh = new Mesh { name = "terrain" };
            Vector3[] pos = new Vector3[v * v];
            Color[] col = new Color[v * v];
            int[] tri = new int[n * n * 6];
            var dirt = new Color(0.55f, 0.47f, 0.36f);
            var grass = new Color(0.34f, 0.48f, 0.28f);
            var sand = new Color(0.76f, 0.70f, 0.52f);
            for (int y = 0; y < v; y++)
                for (int x = 0; x < v; x++)
                {
                    int i = y * v + x;
                    float wx = x * Tile, wz = y * Tile;
                    float h = H(wx, wz);
                    pos[i] = new Vector3(wx, h, wz);
                    var c = h < WaterLevel + 0.4f ? sand : (h < 0.3f ? dirt : grass);
                    float nse = 0.9f + 0.2f * Mathf.Sin(x * 12.9898f) * Mathf.Sin(y * 78.233f);
                    col[i] = c * nse;
                }
            int t = 0;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    int a = y * v + x, b = a + 1, c2 = (y + 1) * v + x, d = c2 + 1;
                    tri[t++] = a; tri[t++] = c2; tri[t++] = b;
                    tri[t++] = b; tri[t++] = c2; tri[t++] = d;
                }
            mesh.vertices = pos;
            mesh.colors = col;
            mesh.triangles = tri;
            mesh.RecalculateNormals();
            var go = new GameObject("Terrain") { layer = LayerMask.NameToLayer("Default") };
            go.transform.SetParent(Root);
            go.transform.position = new Vector3(0, 0, 0);
            var mf = go.AddComponent<MeshFilter>(); mf.mesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = new Material(Shader.Find("Standard")) { color = Color.white, enableInstancing = true };
            mr.sharedMaterial.SetFloat("_Glossiness", 0.1f);
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            // 出生点标记
            var sp = Cube("SpawnPad", SpawnPos + Vector3.up * 0.05f, new Vector3(3, 0.1f, 3), new Color(0.9f, 0.7f, 0.2f), true);
            sp.GetComponent<BoxCollider>().isTrigger = true;
        }

        static void BuildWater()
        {
            var tex = new Texture2D(4, 4) { name = "water" };
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = new Color(0.13f, 0.34f, 0.52f, 0.8f);
            tex.SetPixels(px);
            var c = new Color[16]; for (int i = 0; i < 16; i++) c[i] = Color.white;
            tex.SetPixels(c);
            tex.Apply();
            var m = new Material(Shader.Find("Standard")) { mainTexture = tex, color = new Color(0.2f, 0.5f, 0.7f, 0.75f) };
            m.SetFloat("_Mode", 3); m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetInt("_ZWrite", 0);
            m.renderQueue = 3000;
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Water";
            go.transform.SetParent(Root);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = new Vector3(Grid * Tile * 0.5f, WaterLevel, Grid * Tile * 0.5f);
            go.transform.localScale = new Vector3(Grid * Tile, 1, Grid * Tile);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        // 道具：油桶 / 沙袋
        static void BuildProps(int tier)
        {
            int count = 24 + tier * 8;
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(4f, Grid * Tile - 4f), z = Random.Range(4f, Grid * Tile - 4f);
                float h = H(x, z);
                if (h < WaterLevel + 0.3f) continue;
                bool barrel = Random.value < 0.5f;
                GameObject go;
                if (barrel)
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    go.transform.localScale = new Vector3(0.7f, 1.2f, 0.7f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.58f, 0.32f, 0.16f));
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.localScale = new Vector3(1.6f, 0.7f, 0.9f);
                    go.GetComponent<MeshRenderer>().sharedMaterial = Mat(new Color(0.55f, 0.53f, 0.42f));
                }
                go.name = barrel ? "Barrel" : "Sandbag";
                go.transform.SetParent(Root);
                go.transform.position = new Vector3(x, h + (barrel ? 1.2f : 0.4f), z);
                if (barrel) go.transform.Rotate(0, Random.Range(0f, 360f), 0);
                var col = go.GetComponent<Collider>();
                if (col != null) col.isTrigger = false;
            }
        }

        // 房子：墙 + 门洞 + 坡屋顶
        static void BuildHouses(int tier)
        {
            int count = 2 + tier;
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(10f, Grid * Tile - 10f), z = Random.Range(10f, Grid * Tile - 10f);
                float h = H(x, z);
                if (h < 0.2f) continue;
                if ((x - SpawnPos.x) * (x - SpawnPos.x) + (z - SpawnPos.z) * (z - SpawnPos.z) < 200) continue;
                BuildHouse(x, h, z, Random.Range(0f, Mathf.PI * 2f));
            }
        }

        static void BuildHouse(float x, float h, float z, float rot)
        {
            var g = new GameObject("House");
            g.transform.SetParent(Root);
            g.transform.position = new Vector3(x, h, z);
            g.transform.Rotate(0, rot * 57.2958f, 0);
            float w = 5f, d = 5f, ht = 3f, wt = 0.3f;
            var wall = Mat(new Color(0.62f, 0.58f, 0.52f));
            var wood = Mat(new Color(0.45f, 0.30f, 0.18f));
            // 后/左/右 三面整墙
            Wall(g, 0, ht / 2, -d / 2 + wt / 2, w, ht, wt, wall);
            Wall(g, -w / 2 + wt / 2, ht / 2, 0, wt, ht, d, wall);
            Wall(g, w / 2 - wt / 2, ht / 2, 0, wt, ht, d, wall);
            // 前墙：门洞（宽1.4 高2.2），左右两段 + 门洞上横段
            float doorW = 1.4f, doorH = 2.2f;
            Wall(g, -(w / 2 - doorW / 2) / 2 - doorW / 2 + (w - doorW) / 4f, ht / 2, d / 2 - wt / 2, (w - doorW) / 2f, ht, wt, wall);
            Wall(g, (w / 2 - doorW / 2) / 2 + doorW / 2 - (w - doorW) / 4f, ht / 2, d / 2 - wt / 2, (w - doorW) / 2f, ht, wt, wall);
            Wall(g, 0, ht - (ht - doorH) / 2, d / 2 - wt / 2, doorW, ht - doorH, wt, wall);
            // 坡屋顶：两块斜板
            var roof = Mat(new Color(0.30f, 0.22f, 0.18f));
            var r1 = Cube(g.name + "Roof1", Vector3.zero, new Vector3(w + 0.6f, 0.12f, d * 0.62f), roof, true);
            r1.transform.SetParent(g.transform);
            r1.transform.localPosition = new Vector3(0, ht + 0.5f, -d * 0.16f);
            r1.transform.Rotate(-24f, 0, 0);
            var r2 = Cube(g.name + "Roof2", Vector3.zero, new Vector3(w + 0.6f, 0.12f, d * 0.62f), roof, true);
            r2.transform.SetParent(g.transform);
            r2.transform.localPosition = new Vector3(0, ht + 0.5f, d * 0.16f);
            r2.transform.Rotate(24f, 0, 0);
        }
        static void Wall(GameObject g, float x, float y, float z, float sx, float sy, float sz, Material m)
        {
            var w = Cube(g.name + "W", Vector3.zero, new Vector3(sx, sy, sz), m, true);
            w.transform.SetParent(g.transform);
            w.transform.localPosition = new Vector3(x, y, z);
        }

        static void BuildTrees()
        {
            int count = 40;
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(3f, Grid * Tile - 3f), z = Random.Range(3f, Grid * Tile - 3f);
                float h = H(x, z);
                if (h < WaterLevel + 0.5f) continue;
                if ((x - SpawnPos.x) * (x - SpawnPos.x) + (z - SpawnPos.z) * (z - SpawnPos.z) < 100) continue;
                var g = new GameObject("Tree");
                g.transform.SetParent(Root);
                g.transform.position = new Vector3(x, h, z);
                g.transform.localScale = Vector3.one * Random.Range(0.8f, 1.4f);
                var trunk = Cube("T", Vector3.up * 0.8f, new Vector3(0.3f, 1.6f, 0.3f), Mat(new Color(0.42f, 0.28f, 0.15f)), false);
                trunk.transform.SetParent(g.transform);
                trunk.GetComponent<BoxCollider>().isTrigger = true; // 树干不挡人，只挡视觉
                var f1 = Sphere("F1", Vector3.up * 2.2f, 1.8f, Mat(new Color(0.22f, 0.45f, 0.20f)), false);
                f1.transform.SetParent(g.transform); f1.GetComponent<SphereCollider>().isTrigger = true;
                var f2 = Sphere("F2", Vector3.up * 3.1f, 1.3f, Mat(new Color(0.26f, 0.52f, 0.24f)), false);
                f2.transform.SetParent(g.transform); f2.GetComponent<SphereCollider>().isTrigger = true;
            }
        }

        static void BuildCrates(int tier, out List<GameObject> crates)
        {
            crates = new List<GameObject>();
            int count = GameData.Maps[tier - 1].crates;
            for (int i = 0; i < count; i++)
            {
                float x = Random.Range(6f, Grid * Tile - 6f), z = Random.Range(6f, Grid * Tile - 6f);
                float h = H(x, z);
                if (h < WaterLevel + 0.4f) continue;
                if ((x - SpawnPos.x) * (x - SpawnPos.x) + (z - SpawnPos.z) * (z - SpawnPos.z) < 150) continue;
                var go = Cube("Crate", Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f), Mat(new Color(0.64f, 0.46f, 0.22f)), true);
                go.transform.SetParent(Root);
                go.transform.position = new Vector3(x, h + 0.45f, z);
                go.transform.Rotate(0, Random.Range(0f, 360f), 0);
                var band = Cube("B", Vector3.up * 0.02f, new Vector3(0.95f, 0.16f, 0.95f), Mat(new Color(0.92f, 0.68f, 0.14f), true), false);
                band.transform.SetParent(go.transform);
                band.GetComponent<BoxCollider>().isTrigger = true;
                go.AddComponent<LootCrate>().tier = tier;
                crates.Add(go);
            }
        }

        static void BuildPads(out List<GameObject> pads)
        {
            pads = new List<GameObject>();
            for (int i = 0; i < Extracts.Count; i++)
            {
                var p = Extracts[i];
                var go = Cube("ExtPad", p + Vector3.up * 0.05f, new Vector3(5, 0.1f, 5), Mat(new Color(0.3f, 0.55f, 0.3f), true), true);
                go.transform.SetParent(Root);
                var ring = Cube("Ring", Vector3.up * 0.12f, new Vector3(5.6f, 0.06f, 5.6f), Mat(new Color(1f, 0.85f, 0.3f), true), false);
                ring.transform.SetParent(go.transform);
                ring.GetComponent<BoxCollider>().isTrigger = true;
                var cc = go.GetComponent<BoxCollider>();
                cc.isTrigger = true;
                var pad = go.AddComponent<ExtPad>();
                pads.Add(go);
            }
        }

        static void BuildEnemies(int tier, out List<GameObject> enemies)
        {
            enemies = new List<GameObject>();
            int count = GameData.Maps[tier - 1].enemies;
            Color[] tcol = { new Color(0.92f, 0.58f, 0.30f), new Color(0.44f, 0.72f, 0.42f), new Color(0.38f, 0.48f, 0.82f) };
            for (int i = 0; i < count; i++)
            {
                Vector3 p;
                int guard = 0;
                do
                {
                    p = new Vector3(Random.Range(8f, Grid * Tile - 8f), 0, Random.Range(8f, Grid * Tile - 8f));
                    p.y = H(p.x, p.z);
                    guard++;
                } while (((p.x - SpawnPos.x) * (p.x - SpawnPos.x) + (p.z - SpawnPos.z) * (p.z - SpawnPos.z)) < 400 || guard < 30);
                if (p.y < WaterLevel + 0.2f) continue;
                var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                go.name = "Enemy_t" + tier;
                var erb = go.GetComponent<Rigidbody>();
                if (erb != null) Object.Destroy(erb);
                go.transform.SetParent(Root);
                go.transform.position = p + Vector3.up * 0.9f;
                go.transform.localScale = Vector3.one * 1f;
                var m = Mat(tcol[tier - 1]);
                go.GetComponent<MeshRenderer>().sharedMaterial = m;
                var head = Sphere("Head", Vector3.up * 0.55f, 0.42f, Mat(new Color(0.85f, 0.7f, 0.55f)), false);
                head.transform.SetParent(go.transform);
                head.GetComponent<SphereCollider>().isTrigger = true;
                var rifle = Cube("Rifle", new Vector3(0.45f, 0.1f, 0.2f), new Vector3(0.1f, 0.1f, 1.1f), Mat(new Color(0.15f, 0.16f, 0.18f)), false);
                rifle.transform.SetParent(go.transform);
                rifle.GetComponent<BoxCollider>().isTrigger = true;
                var e = go.AddComponent<Enemy>();
                e.tier = tier;
                e.maxhp = 60f + tier * 40f;
                e.hp = e.maxhp;
                e.dmg = 8 + tier * 6;
                e.spawn = p;
                enemies.Add(go);
            }
        }

        // ---- 几何工具 ----
        static GameObject Cube(string name, Vector3 local, Vector3 size, Color c, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.localScale = size;
            go.transform.localPosition = local;
            var m = new Material(Shader.Find("Standard")) { color = c };
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            var prb = go.GetComponent<Rigidbody>();
            if (prb != null) Object.Destroy(prb);
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
        static GameObject Cube(string name, Vector3 local, Vector3 size, Material m, bool collider)
        {
            var go = Cube(name, local, size, m.color, collider);
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }
        static GameObject Sphere(string name, Vector3 local, float r, Material m, bool collider)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.localScale = Vector3.one * r;
            go.transform.localPosition = local;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (!collider) Object.Destroy(go.GetComponent<Collider>());
            return go;
        }
    }
}
