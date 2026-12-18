using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LightEscape.Gimmicks
{
    /// <summary>
    /// 옥상 길에서 낮은 턱(무릎~가슴 높이)에 걸어가 부딪히면 저절로 뛰어오른다. 게임에 점프가 없어서 필요하다.
    /// RooftopZone이 시작할 때 붙이고, 골목·옥상 안에서만 움직인다.
    /// </summary>
    public sealed class AutoHop : MonoBehaviour
    {
        const float MaxHeight = 1.1f, Seconds = .38f;
        RooftopZone zone;
        PlayerController player;
        CharacterController motor;
        InputAction move;
        Vector3 from, to;
        float blend = 1;

        void Start()
        {
            zone = GetComponent<RooftopZone>();
            player = FindFirstObjectByType<PlayerController>();
            if (!zone || !player) { enabled = false; return; }
            motor = player.GetComponent<CharacterController>();
            move = player.GetComponent<PlayerInput>().actions.FindActionMap("Player",true).FindAction("Move",true);
        }

        void Update()
        {
            if (blend < 1) { Fly(); return; }
            if (!zone.Inside || !player.enabled || !motor.enabled || !motor.isGrounded || player.State != PlayerState.Normal) return;
            float x = move.ReadValue<Vector2>().x;
            if (Mathf.Abs(x) < .3f) return;
            var side = Vector3.right * Mathf.Sign(x);
            var feet = player.transform.position;
            // 바로 앞 위에서 내려다본 바닥이 발보다 높고, 그 위에 설 자리가 있어야 한다.
            if (!Physics.Raycast(feet + side * .62f + Vector3.up * (MaxHeight + .4f),Vector3.down,out var top,MaxHeight + .2f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) return;
            float rise = top.point.y - feet.y;
            // 걸어 올라갈 수 있는 비탈은 그냥 걷는다.
            if (rise < .42f || rise > MaxHeight || top.normal.y < .7f) return;
            var stand = top.point + Vector3.up * .04f;
            if (Physics.CheckCapsule(stand + Vector3.up * .36f,stand + Vector3.up * 1.4f,.28f,
                    ~(1 << GameLayers.Player),QueryTriggerInteraction.Ignore)) return;
            from = feet;
            to = new Vector3(stand.x,stand.y,feet.z);
            blend = 0;
            player.enabled = false;
            motor.enabled = false;
        }

        void Fly()
        {
            blend = player.State == PlayerState.Dead ? 1 : Mathf.MoveTowards(blend,1,Time.deltaTime / Seconds);
            if (player.State != PlayerState.Dead)
                player.transform.position = new Vector3(Mathf.Lerp(from.x,to.x,blend * blend),
                    Mathf.Lerp(from.y,to.y,Mathf.SmoothStep(0,1,blend * 1.35f)) + Mathf.Sin(blend * Mathf.PI) * .22f,from.z);
            if (blend < 1) return;
            motor.enabled = true;
            player.enabled = true;
        }

        void OnDisable()
        {
            if (blend >= 1 || !player) return;
            blend = 1;
            motor.enabled = true;
            player.enabled = true;
        }
    }
}
