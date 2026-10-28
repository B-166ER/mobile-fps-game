using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Thorba
{
    /// <summary>
    /// Walk-test controller for checking scale and route timings in Unity (not the game's controller).
    /// WASD move, mouse look, Space jump, 2 = toggle knife/rifle speed, R = next spawn (resets timer),
    /// click = lock mouse, Esc = unlock. HUD shows the callout under you and seconds since you left spawn.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class ThorbaWalker : MonoBehaviour
    {
        public Transform cam;
        public float knifeSpeed = 6.35f, rifleSpeed = 5.72f, gravity = 20.32f, jumpSpeed = 7.67f;
        public float mouseSensitivity = 0.12f;

        CharacterController cc;
        ThorbaCallouts callouts;
        ThorbaSpawnPoint[] spawns;
        float yaw, pitch, vy, timer;
        bool rifle, timing;
        int spawnIndex;
        Vector3 startPos;

        void Start()
        {
            cc = GetComponent<CharacterController>();
#if UNITY_2022_2_OR_NEWER
            callouts = FindFirstObjectByType<ThorbaCallouts>();
            spawns = FindObjectsByType<ThorbaSpawnPoint>(FindObjectsSortMode.InstanceID);
#else
            callouts = FindObjectOfType<ThorbaCallouts>();
            spawns = FindObjectsOfType<ThorbaSpawnPoint>();
#endif
            yaw = transform.eulerAngles.y;
            startPos = transform.position;
        }

        void Update()
        {
            Vector2 move = Vector2.zero, look = Vector2.zero;
            bool jump = false, toggle = false, respawn = false, click = false, unlock = false;
#if ENABLE_INPUT_SYSTEM
            var k = Keyboard.current;
            var m = Mouse.current;
            if (k != null)
            {
                move = new Vector2((k.dKey.isPressed ? 1 : 0) - (k.aKey.isPressed ? 1 : 0), (k.wKey.isPressed ? 1 : 0) - (k.sKey.isPressed ? 1 : 0));
                jump = k.spaceKey.wasPressedThisFrame;
                toggle = k.digit2Key.wasPressedThisFrame;
                respawn = k.rKey.wasPressedThisFrame;
                unlock = k.escapeKey.wasPressedThisFrame;
            }
            if (m != null)
            {
                look = m.delta.ReadValue() * mouseSensitivity;
                click = m.leftButton.wasPressedThisFrame;
            }
#else
            move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
            look = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * 2f;
            jump = Input.GetKeyDown(KeyCode.Space);
            toggle = Input.GetKeyDown(KeyCode.Alpha2);
            respawn = Input.GetKeyDown(KeyCode.R);
            click = Input.GetMouseButtonDown(0);
            unlock = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (click) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (unlock) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (toggle) rifle = !rifle;
            if (respawn) NextSpawn();

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += look.x;
                pitch = Mathf.Clamp(pitch - look.y, -85f, 85f);
            }
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cam) cam.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            Vector3 wish = transform.right * move.x + transform.forward * move.y;
            if (wish.sqrMagnitude > 1f) wish.Normalize();
            float speed = rifle ? rifleSpeed : knifeSpeed;

            if (cc.isGrounded && vy < 0f) vy = -2f;
            if (jump && cc.isGrounded) vy = jumpSpeed;
            vy -= gravity * Time.deltaTime;
            cc.Move((wish * speed + Vector3.up * vy) * Time.deltaTime);

            if (!timing && (transform.position - startPos).sqrMagnitude > 0.25f) timing = true;
            if (timing) timer += Time.deltaTime;
        }

        void NextSpawn()
        {
            if (spawns == null || spawns.Length == 0) return;
            spawnIndex = (spawnIndex + 1) % spawns.Length;
            var s = spawns[spawnIndex].transform;
            cc.enabled = false;
            transform.position = s.position;
            cc.enabled = true;
            yaw = s.eulerAngles.y;
            pitch = 0f;
            vy = 0f;
            startPos = transform.position;
            timer = 0f;
            timing = false;
        }

        void OnGUI()
        {
            var big = new GUIStyle(GUI.skin.label) { fontSize = 26, fontStyle = FontStyle.Bold };
            var small = new GUIStyle(GUI.skin.label) { fontSize = 15 };
            string where = callouts ? callouts.GetCallout(transform.position) : "";
            GUI.Label(new Rect(20, 16, 600, 40), where, big);
            GUI.Label(new Rect(20, 56, 600, 24), $"{timer:0.0} s since leaving spawn   ·   {(rifle ? "rifle" : "knife")} {(rifle ? rifleSpeed : knifeSpeed):0.00} m/s", small);
            GUI.Label(new Rect(20, 78, 900, 24), "Click: lock mouse · WASD · Space jump · 2 knife/rifle · R next spawn (resets timer) · Esc unlock", small);
        }
    }
}
