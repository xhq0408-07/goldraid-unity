using UnityEngine;
using System.Collections;

namespace GoldRaid
{
    // 简单特效：曳光线 / 火花 / 命中闪
    public static class Fx
    {
        public static GameObject Root;
        public static void Init()
        {
            if (Root != null) return;
            var go = new GameObject("FxRoot");
            go.transform.SetParent(GameManager.I.transform);
            Root = go;
        }

        // 曳光：细长的金色光条，从 a 到 b
        public static void Tracer(Vector3 a, Vector3 b)
            {
                Tracer(a, b, new Color(1f, 0.9f, 0.6f));
            }
        public static void Tracer(Vector3 a, Vector3 b, Color col)
        {
            Init();
            var dir = b - a;
            float len = dir.magnitude;
            if (len < 0.1f) return;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "tracer";
            go.transform.SetParent(Root.transform);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.position = a + dir * 0.5f;
            go.transform.rotation = Quaternion.LookRotation(dir);
            go.transform.localScale = new Vector3(0.05f, 0.05f, len);
            var m = go.GetComponent<MeshRenderer>().material;
            m.color = col;
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", col);
            var c = go.AddComponent<FadeOut>();
            c.life = 0.09f;
        }

        // 火花
        public static void Spark(Vector3 p, Color col, int n = 6)
        {
            Init();
            for (int i = 0; i < n; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.transform.SetParent(Root.transform);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.position = p;
                go.transform.localScale = Vector3.one * 0.08f;
                var m = go.GetComponent<MeshRenderer>().material;
                m.color = col;
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", col);
                var c = go.AddComponent<FadeOut>();
                c.life = Random.Range(0.2f, 0.45f);
                c.vel = Random.insideUnitSphere * Random.Range(3f, 8f);
            }
        }
    }

    // 特效消隐：可带初速度
    public class FadeOut : MonoBehaviour
    {
        public float life = 0.3f;
        public Vector3 vel;
        float t;
        void Update()
        {
            t += Time.deltaTime;
            transform.position += vel * Time.deltaTime;
            vel.y -= 6f * Time.deltaTime;
            float k = 1f - t / life;
            transform.localScale = Vector3.max(Vector3.one * 0.02f, transform.localScale * (0.8f + 0.2f * k));
            if (k <= 0) Destroy(gameObject);
        }
    }
}
