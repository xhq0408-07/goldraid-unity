using UnityEngine;

namespace GoldRaid
{
    // 敌人：巡逻 → 警觉 → 侧翼包抄/压上，射击带散布
    public class Enemy : MonoBehaviour
    {
        public int tier;
        public float maxhp = 100f, hp = 100f, dmg = 12f;
        public Vector3 spawn;

        CharacterController cc;
        float shootT, losT, strafeSign = 1f, strafeT;
        Vector3 patrolPoint;
        bool alerted, dead;
        public bool IsDead => dead;
        float sink;

        void Start()
        {
            var erb2 = GetComponent<Rigidbody>();
            if (erb2 != null) Destroy(erb2);
            var cap = GetComponent<CapsuleCollider>();
            if (cap != null) Destroy(cap); // CC 自带碰撞，防止双碰撞体冲突
            cc = GetComponent<CharacterController>();
            if (cc == null) cc = gameObject.AddComponent<CharacterController>();
            cc.center = Vector3.zero;
            cc.height = 1.8f;
            cc.radius = 0.45f;
            patrolPoint = transform.position;
        }

        public void Damage(float d)
        {
            if (dead) return;
            hp -= d;
            alerted = true;
            if (hp <= 0)
            {
                dead = true;
                sink = 0f;
                if (GameManager.I != null) GameManager.I.OnEnemyKilled(this);
            }
        }

        void Update()
        {
            var P = PlayerCtrl.I;
            if (dead)
            {
                sink += Time.deltaTime;
                transform.Rotate(0, 0, 90f * Time.deltaTime * 4f);
                transform.position += Vector3.down * Time.deltaTime * 2f;
                if (sink > 1.6f) Destroy(gameObject);
                return;
            }
            if (GameManager.I == null || !GameManager.I.RaidActive || GameManager.I.Paused || P == null) return;

            Vector3 pp = P.transform.position;
            float dist = Vector3.Distance(transform.position, pp);
            losT -= Time.deltaTime;
            bool los = false;
            if (losT <= 0)
            {
                losT = 0.25f;
                Vector3 from = transform.position + Vector3.up * 1.4f;
                Vector3 to = pp + Vector3.up * 1.4f;
                if (Physics.Linecast(from, to, out RaycastHit hit))
                    los = hit.collider.GetComponentInParent<Enemy>() == null
                        && hit.collider.GetComponentInParent<PlayerCtrl>() == null;
                else
                    los = true;
            }

            if (!alerted && los && dist < 30f) alerted = true;

            float speed = alerted ? 3.2f : 1.3f;
            Vector3 move = Vector3.zero;

            if (alerted)
            {
                Vector3 toPlayer = pp - transform.position;
                toPlayer.y = 0;
                strafeT -= Time.deltaTime;
                if (strafeT <= 0) { strafeT = Random.Range(2f, 5f); strafeSign *= -1f; }
                Vector3 strafe = Vector3.Cross(Vector3.up, toPlayer) * strafeSign;
                if (dist > 18f) move = toPlayer.normalized * 0.7f + strafe * 0.7f;
                else move = strafe * 1.2f;
                Quaternion target = Quaternion.LookRotation(new Vector3(toPlayer.x, 0, toPlayer.z));
                transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 8f);

                shootT -= Time.deltaTime;
                if (shootT <= 0 && los && dist < 32f)
                {
                    shootT = Random.Range(0.8f, 1.6f);
                    Vector3 muzzle = transform.position + Vector3.up * 1.4f + transform.forward * 0.6f;
                    Vector3 aim = pp + Vector3.up * 1.3f;
                    float hitChance = Mathf.Clamp01(1.4f - dist / 28f);
                    if (Random.value < hitChance)
                    {
                        Fx.Tracer(muzzle, aim, new Color(1f, 0.5f, 0.3f));
                        P.Damage(dmg, transform.position);
                    }
                    else
                    {
                        Vector3 miss = aim + Random.insideUnitSphere * 2.5f;
                        Fx.Tracer(muzzle, miss, new Color(1f, 0.5f, 0.3f));
                    }
                }
            }
            else
            {
                if ((patrolPoint - transform.position).sqrMagnitude < 2f)
                    patrolPoint = spawn + GameData.RandVec(20f);
                Vector3 toP = patrolPoint - transform.position;
                toP.y = 0;
                if (toP.sqrMagnitude > 1f)
                {
                    move = toP.normalized * speed;
                    Quaternion target = Quaternion.LookRotation(toP);
                    transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * 3f);
                }
            }

            if (move.sqrMagnitude > 0.01f)
            {
                Vector3 mv = Vector3.ClampMagnitude(move, 1f) * speed * Time.deltaTime;
                if (cc.isGrounded) mv += Vector3.down * 8f * Time.deltaTime;
                cc.Move(mv);
            }
        }
    }
}
