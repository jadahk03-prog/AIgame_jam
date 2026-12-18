using LightEscape.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace LightEscape.CameraRig
{
    // 잠수하면 카메라를 조금 더 내려 수면이 화면 가운데쯤 오게 한다.
    // 다른 연출(모퉁이 회전)과 겹치도록 현재 오프셋에 내린 만큼만 더하고 뺀다.
    [RequireComponent(typeof(CinemachineFollow))]
    public sealed class CameraDip : MonoBehaviour
    {
        public static float Dip { get; private set; }
        [SerializeField] float extra = 1.2f, blendSeconds = .5f;
        CinemachineFollow follow;
        PlayerController player;
        float amount;

        void Awake()
        {
            follow = GetComponent<CinemachineFollow>();
            player = FindFirstObjectByType<PlayerController>();
            Dip = 0;
        }

        void Update()
        {
            float target = player && player.State == PlayerState.Underwater ? 1 : 0;
            amount = Mathf.MoveTowards(amount, target, Time.deltaTime / Mathf.Max(.01f, blendSeconds));
            float dip = extra * Mathf.SmoothStep(0, 1, amount);
            follow.FollowOffset += Vector3.down * (dip - Dip);
            Dip = dip;
        }

        void OnDisable()
        {
            if (follow) follow.FollowOffset += Vector3.up * Dip;
            Dip = 0;
        }
    }
}
