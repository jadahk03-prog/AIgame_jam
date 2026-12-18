using LightEscape.Core;
using LightEscape.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace LightEscape.CameraRig
{
    // 골목 모퉁이: 플레이어가 모퉁이 지점을 넘으면 레일 방향을 바꾸고 카메라를 1초 동안 90도 돌린다.
    // 뒤로 돌아가면 원래대로. 재시작 위치가 모퉁이 너머면 바로 돌린 상태로 시작한다.
    [DefaultExecutionOrder(50)]
    public sealed class CameraZone : MonoBehaviour
    {
        // 화면 전체(카메라·달빛 역광)의 현재 회전. 다른 연출이 같은 기준을 쓰도록 공유한다.
        public static float CurrentYaw { get; private set; }

        [SerializeField] Vector3 corner;
        [SerializeField] Vector3 railBefore = Vector3.right, railAfter = Vector3.forward;
        [SerializeField] float yawAfter = -90, blendSeconds = 1;
        [SerializeField] CinemachineFollow follow;
        PlayerController player;
        CharacterController motor;
        Vector3 baseOffset;
        float pitch, blend, lastBefore, lastAfter;
        bool after;

        public void Configure(Vector3 point, Vector3 before, Vector3 turned, float yaw, CinemachineFollow rig)
        {
            corner = point;
            railBefore = before;
            railAfter = turned;
            yawAfter = yaw;
            follow = rig;
        }

        void Awake()
        {
            CurrentYaw = 0;
            player = FindFirstObjectByType<PlayerController>();
            if (player) motor = player.GetComponent<CharacterController>();
            if (!follow) follow = FindFirstObjectByType<CinemachineFollow>();
            if (follow)
            {
                baseOffset = follow.FollowOffset;
                pitch = follow.transform.eulerAngles.x;
            }
        }

        void OnEnable() => GameEvents.OnRespawn += Respawned;
        void OnDisable() => GameEvents.OnRespawn -= Respawned;

        float Along(Vector3 rail) => Vector3.Dot(player.transform.position - corner, rail);

        void Update()
        {
            if (!player || !follow || player.State == PlayerState.Dead) return;
            float before = Along(railBefore), turned = Along(railAfter);
            if (!after && lastBefore < 0 && before >= 0 && Vector3.Angle(player.RailDirection, railBefore) < 1)
                Turn(true);
            else if (after && lastAfter > 0 && turned <= 0 && Vector3.Angle(player.RailDirection, railAfter) < 1)
                Turn(false);
            lastBefore = Along(railBefore);
            lastAfter = Along(railAfter);
            float target = after ? 1 : 0;
            if (!Mathf.Approximately(blend, target))
            {
                blend = Mathf.MoveTowards(blend, target, Time.deltaTime / Mathf.Max(.01f, blendSeconds));
                Apply();
            }
        }

        // 모퉁이 지점에 정확히 세운 뒤 새 레일로 바꾼다(조금 안쪽에 두어 바로 되돌아가지 않게 한다).
        void Turn(bool toAlley)
        {
            after = toAlley;
            var p = player.transform.position;
            var snap = new Vector3(corner.x, p.y, corner.z) + (toAlley ? railAfter : -railBefore) * .05f;
            Teleport(snap);
            player.SetRailDirection(toAlley ? railAfter : railBefore);
        }

        void Teleport(Vector3 point)
        {
            if (motor) motor.enabled = false;
            player.transform.position = point;
            if (motor) motor.enabled = true;
        }

        void Apply()
        {
            float yaw = Mathf.Lerp(0, yawAfter, Mathf.SmoothStep(0, 1, blend));
            CurrentYaw = yaw;
            var turn = Quaternion.Euler(0, yaw, 0);
            follow.FollowOffset = turn * baseOffset + Vector3.down * CameraDip.Dip;
            follow.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
        }

        void Respawned(PlayerController who)
        {
            if (who != player || !follow) return;
            var p = player.transform.position;
            after = Vector3.Dot(p - corner, railAfter) > .01f && Mathf.Abs(Vector3.Dot(p - corner, railBefore)) < .5f;
            player.SetRailDirection(after ? railAfter : railBefore);
            player.transform.rotation = Quaternion.LookRotation(after ? railAfter : railBefore);
            blend = after ? 1 : 0;
            Apply();
            lastBefore = Along(railBefore);
            lastAfter = Along(railAfter);
        }
    }
}
