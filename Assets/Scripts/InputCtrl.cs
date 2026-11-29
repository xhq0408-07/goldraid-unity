using UnityEngine;
using UnityEngine.UI;

namespace GoldRaid
{
    // 输入汇聚：键盘/鼠标 + 触屏摇杆/按钮
    public static class Keys
    {
        public static Vector2 Move;
        public static Vector2 Look;
        public static bool FireHeld, JumpReq, CrouchHeld, ReloadReq, HealReq, SwapReq, BagToggleReq;
    }

    public class InputCtrl : MonoBehaviour
    {
        public static InputCtrl I;

        // 摇杆状态
        int stickId = -1, lookId = -1;
        Vector2 stickOrigin, lookLast;
        Vector2 lookBase;

        // 触屏按钮命中区（由 HUD 创建并写入 HUD.fireRt 等静态字段）
        bool fireDown, crouchBtn;

        void Awake() { I = this; }

        void Update()
        {
            Keys.Move = Vector2.zero;
            Keys.Look = Vector2.zero;
            bool isTouch = Input.touchSupported && Input.touchCount > 0;

            if (!isTouch)
            {
                // ---- 键盘 ----
                float fwd = 0, str = 0;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) fwd += 1;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) fwd -= 1;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) str -= 1;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) str += 1;
                Keys.Move = new Vector2(str, fwd);
                Keys.CrouchHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C);
                if (Input.GetKeyDown(KeyCode.Space)) Keys.JumpReq = true;
                if (Input.GetKeyDown(KeyCode.R)) Keys.ReloadReq = true;
                if (Input.GetKeyDown(KeyCode.H)) Keys.HealReq = true;
                if (Input.GetKeyDown(KeyCode.Q)) Keys.SwapReq = true;
                if (Input.GetKeyDown(KeyCode.B)) Keys.BagToggleReq = true;
                if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) GameManager.I.TogglePause();
                // 鼠标
                if (PlayerCtrl.I != null && !GameManager.I.Paused && GameManager.I.RaidActive)
                {
                    if (Cursor.lockState != CursorLockMode.Locked)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                    Keys.Look += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 0.15f;
                    Keys.FireHeld = Input.GetMouseButton(0);
                }
                else
                    Keys.FireHeld = false;
            }
            else
            {
                // ---- 触屏 ----
                Keys.FireHeld = false;
                Keys.CrouchHeld = crouchBtn;
                for (int i = 0; i < Input.touchCount; i++)
                {
                    var t = Input.GetTouch(i);
                    Vector2 p = t.position;
                    // 按钮优先
                    if (HUD.fireRt != null && InRect(HUD.fireRt, p))
                    {
                        fireDown = true;
                        Keys.FireHeld = true;
                        continue;
                    }
                    if (t.phase == TouchPhase.Began)
                    {
                        if (HUD.reloadRt != null && InRect(HUD.reloadRt, p)) Keys.ReloadReq = true;
                        if (HUD.healRt != null && InRect(HUD.healRt, p)) Keys.HealReq = true;
                        if (HUD.jumpRt != null && InRect(HUD.jumpRt, p)) Keys.JumpReq = true;
                        if (HUD.swapRt != null && InRect(HUD.swapRt, p)) Keys.SwapReq = true;
                        if (HUD.bagRt != null && InRect(HUD.bagRt, p)) Keys.BagToggleReq = true;
                        if (HUD.crouchRt != null && InRect(HUD.crouchRt, p)) crouchBtn = !crouchBtn;
                        if (p.x < Screen.width * 0.45f && stickId < 0) { stickId = t.fingerId; stickOrigin = p; }
                        else if (p.x >= Screen.width * 0.45f && lookId < 0) { lookId = t.fingerId; lookLast = p; }
                    }
                    else if (t.fingerId == stickId)
                    {
                        Vector2 d = (p - stickOrigin) / 70f;
                        float mag = d.magnitude;
                        if (mag > 1f) d /= mag;
                        Keys.Move = new Vector2(d.x, -d.y);
                    }
                    else if (t.fingerId == lookId)
                    {
                        Keys.Look += new Vector2((p.x - lookLast.x), -(p.y - lookLast.y)) * 0.0045f;
                        lookLast = p;
                    }
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                    {
                        if (t.fingerId == stickId) stickId = -1;
                        if (t.fingerId == lookId) lookId = -1;
                    }
                }
                if (!Input.touchSupported || Input.touchCount == 0)
                {
                    stickId = -1; lookId = -1; fireDown = false;
                }
                Keys.FireHeld = fireDown;
            }
        }

        static bool InRect(RectTransform rt, Vector2 p)
        {
            var l = rt.InverseTransformPoint(p);
            return l.x > 0 && l.x < rt.rect.width && l.y > 0 && l.y < rt.rect.height;
        }
    }
}
