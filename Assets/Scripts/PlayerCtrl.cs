using UnityEngine;

namespace GoldRaid
{
    // 第一人称玩家：移动/跳/蹲 + 枪/刀 + 后坐力 + 护甲
    public class PlayerCtrl : MonoBehaviour
    {
        public static PlayerCtrl I;

        CharacterController cc;
        public Camera cam;
        GameObject vmRoot;
        float yaw, pitch;

        public float hp = 100f, maxhp = 100f, armor;
        public bool knife;
        public int mag, reserve, meds;
        float fireT, reload, kick, stab, walk, crouchK;
        GameData.Wpn W => GameData.WpnOf(SaveSystem.Weapon);

        public void Init()
        {
            I = this;
            cc = GetComponent<CharacterController>();
            if (cc == null) cc = gameObject.AddComponent<CharacterController>();
            cc.center = new Vector3(0, 0.9f, 0);
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.stepOffset = 0.6f;

            cam = GetComponentInChildren<Camera>();
            var camT = cam.gameObject;
            camT.transform.localPosition = new Vector3(0, 1.6f, 0);
            cam.fieldOfView = 70f;
            var inp = camT.GetComponent<InputCtrl>();
            if (inp == null) inp = camT.AddComponent<InputCtrl>();

            BuildViewModel();
        }

        void BuildViewModel()
        {
            if (vmRoot != null) Destroy(vmRoot);
            vmRoot = new GameObject("ViewModel");
            vmRoot.transform.SetParent(cam.transform);
            vmRoot.transform.localPosition = new Vector3(0.3f, -0.28f, -0.55f);
            if (knife)
            {
                // 刀：刀身 + 刀柄 + 护手
                Bar(vmRoot, "Blade", new Vector3(0, 0.02f, -0.25f), new Vector3(0.035f, 0.05f, 0.45f), new Color(0.8f, 0.83f, 0.9f));
                Bar(vmRoot, "Guard", new Vector3(0, 0.02f, 0.02f), new Vector3(0.09f, 0.04f, 0.03f), new Color(0.35f, 0.28f, 0.18f));
                Bar(vmRoot, "Grip", new Vector3(0, 0.02f, 0.18f), new Vector3(0.04f, 0.04f, 0.22f), new Color(0.3f, 0.2f, 0.12f));
            }
            else
            {
                // 枪：枪身 + 枪管 + 握把 + 弹匣 + 枪机
                Bar(vmRoot, "Body", Vector3.zero, new Vector3(0.07f, 0.09f, 0.42f), new Color(0.25f, 0.27f, 0.3f));
                Bar(vmRoot, "Barrel", new Vector3(0, 0.025f, -0.4f), new Vector3(0.035f, 0.035f, 0.35f), new Color(0.18f, 0.19f, 0.22f));
                Bar(vmRoot, "Grip", new Vector3(0, -0.11f, 0.1f), new Vector3(0.05f, 0.12f, 0.06f), new Color(0.2f, 0.16f, 0.12f));
                Bar(vmRoot, "Mag", new Vector3(0, -0.12f, -0.05f), new Vector3(0.045f, 0.14f, 0.07f), new Color(0.3f, 0.32f, 0.35f));
                Bar(vmRoot, "Sight", new Vector3(0, 0.07f, -0.08f), new Vector3(0.02f, 0.03f, 0.12f), new Color(0.1f, 0.1f, 0.12f));
            }
        }
        void Bar(GameObject p, string n, Vector3 local, Vector3 size, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = n;
            go.transform.SetParent(p.transform);
            go.transform.localPosition = local;
            go.transform.localScale = size;
            Destroy(go.GetComponent<Collider>());
            var m = go.GetComponent<MeshRenderer>().material;
            m.color = c;
        }

        void Update()
        {
            if (GameManager.I == null || !GameManager.I.RaidActive || GameManager.I.Paused) return;

            // 视角
            yaw += Keys.Look.x;
            pitch -= Keys.Look.y;
            pitch = Mathf.Clamp(pitch, -0.9f, 0.9f);
            transform.rotation = Quaternion.Euler(0, yaw * 57.2958f, 0);
            cam.transform.localRotation = Quaternion.Euler(-pitch * 57.2958f, 0, 0);

            // 蹲
            crouchK = Mathf.MoveTowards(crouchK, Keys.CrouchHeld ? 1f : 0f, Time.deltaTime * 10f);
            cc.height = Mathf.Lerp(1.8f, 1.2f, crouchK);
            cc.center = new Vector3(0, cc.height / 2, 0);

            // 移动
            bool moving = Keys.Move.sqrMagnitude > 0.01f;
            if (moving)
            {
                Vector3 dir = Vector3.ClampMagnitude(Keys.Move, 1f);
                Vector3 fwd = transform.forward * dir.y;
                Vector3 right = transform.right * dir.x;
                float sprint = !Keys.CrouchHeld && dir.y > 0.5f ? 1.42f : 1f;
                float spd = 6f * (Keys.CrouchHeld ? 0.45f : sprint) * Time.deltaTime;
                Vector3 mv = (fwd + right) * spd;
                if (cc.isGrounded && Keys.JumpReq) mv += Vector3.up * 4.2f;
                if (cc.isGrounded) mv += Vector3.down * 8f * Time.deltaTime;
                cc.Move(mv);
                walk += Time.deltaTime * (Keys.CrouchHeld ? 6f : 9f);
            }
            Keys.JumpReq = false;

            // 开火 / 换弹 / 医疗 / 切刀（背包打开时不自动开火，但世界不冻结）
            if (!GameManager.I.BagOpen)
            {
                if (Keys.ReloadReq) { Keys.ReloadReq = false; StartReload(); }
                if (Keys.HealReq) { Keys.HealReq = false; Heal(); }
                if (Keys.BagToggleReq)
                {
                    Keys.BagToggleReq = false;
                    GameManager.I.ToggleBag();
                }
                if (fireT > 0) fireT -= Time.deltaTime;
                if (reload > 0)
                {
                    reload -= Time.deltaTime;
                    if (reload <= 0)
                    {
                        int need = W.mag - mag;
                        int take = Mathf.Min(need, reserve);
                        mag += take;
                        reserve -= take;
                        HUD.Toast("换弹完成", new Color(0.7f, 0.8f, 0.9f));
                    }
                }
                else if (Keys.FireHeld && fireT <= 0)
                {
                    if (knife) KnifeAttack();
                    else if (mag > 0) Shoot();
                    else if (reserve > 0) StartReload();
                    else { fireT = 0.3f; HUD.Toast("没子弹了", new Color(1f, 0.5f, 0.5f)); }
                }
            }
            else
                Keys.FireHeld = false;

            // 切武器
            if (Keys.SwapReq)
            {
                Keys.SwapReq = false;
                knife = !knife;
                BuildViewModel();
                HUD.Toast(knife ? "切到 匕首" : "切到 " + W.name, new Color(0.85f, 0.75f, 0.45f));
            }

            // 视角模型：摆动 + 后坐 + 刀刺
            if (stab > 0) stab = Mathf.Max(0f, stab - Time.deltaTime * 4f);
            if (kick > 0) kick = Mathf.Max(0f, kick - Time.deltaTime * 5f);
            float stabPush = Mathf.Sin(stab * Mathf.PI) * 0.18f;
            vmRoot.transform.localPosition = new Vector3(
                0.3f,
                -0.28f + Mathf.Sin(walk) * 0.015f - kick * 0.01f,
                -0.55f + Mathf.Cos(walk) * 0.01f - stabPush + kick * 0.03f);
        }

        void StartReload()
        {
            if (knife) return;
            if (mag >= W.mag || reserve <= 0) return;
            reload = 1.5f;
            HUD.Toast("换弹中…", new Color(0.7f, 0.8f, 0.9f));
        }

        void Shoot()
        {
            mag--;
            fireT = W.ivl;
            kick = 1f;
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.3f;
            Quaternion rot = cam.transform.rotation;
            Vector3 dir = rot * (Vector3.forward + Random.insideUnitSphere * W.spread);
            if (Physics.Raycast(origin, dir, out RaycastHit hit, 70f))
            {
                Vector3 muzzle = cam.transform.position + cam.transform.right * 0.25f + cam.transform.up * -0.2f + cam.transform.forward * 0.4f;
                Fx.Tracer(muzzle, hit.point);
                var e = hit.collider.GetComponentInParent<Enemy>();
                if (e != null)
                {
                    e.Damage(W.dmg * Mathf.Lerp(0.92f, 1.08f, Random.value));
                    Fx.Spark(hit.point, new Color(1f, 0.42f, 0.35f));
                    HUD.HitMark = 0.18f;
                }
                else
                    Fx.Spark(hit.point, new Color(0.8f, 0.8f, 0.8f), 3);
            }
            else
            {
                Vector3 end = origin + dir * 70f;
                Vector3 muzzle = cam.transform.position + cam.transform.right * 0.25f + cam.transform.up * -0.2f + cam.transform.forward * 0.4f;
                Fx.Tracer(muzzle, end);
            }
            if (mag == 0 && reserve > 0) StartReload();
        }

        void KnifeAttack()
        {
            stab = 1f;
            fireT = 0.35f;
            Vector3 origin = cam.transform.position + cam.transform.forward * 0.3f;
            Quaternion rot = cam.transform.rotation;
            if (Physics.Raycast(origin, rot * Vector3.forward, out RaycastHit hit, 2.4f))
            {
                var e = hit.collider.GetComponentInParent<Enemy>();
                if (e != null)
                {
                    e.Damage(30f);
                    Fx.Spark(hit.point, new Color(1f, 0.42f, 0.35f));
                    HUD.HitMark = 0.24f;
                }
            }
        }

        public void Damage(float dmg, Vector3 from)
        {
            if (GameManager.I == null || !GameManager.I.RaidActive || GameManager.I.Paused) return;
            float d = dmg;
            int def = GameData.ArmOf(SaveSystem.Armor).def;
            if (def > 0)
            {
                armor = Mathf.Max(0f, armor - d * def * 0.01f);
                d *= 1f - def * 0.01f;
            }
            hp -= d;
            HUD.DamageFlash = 0.5f;
            if (hp <= 0)
            {
                hp = 0;
                GameManager.I.Lost();
            }
        }

        public void Heal()
        {
            if (hp >= maxhp) { HUD.Toast("血量已满", new Color(0.6f, 0.65f, 0.7f)); return; }
            if (meds <= 0) { HUD.Toast("没有药品了", new Color(1f, 0.6f, 0.6f)); return; }
            meds--;
            hp = Mathf.Min(maxhp, hp + 40f);
            HUD.Toast("使用药品 +40", new Color(0.62f, 0.9f, 0.63f));
        }

        public void ResetAmmo()
        {
            mag = W.mag;
            reserve = W.mag * 8;
        }
    }
}
