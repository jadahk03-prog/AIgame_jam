using LightEscape.Player;
using Unity.Cinemachine;
using UnityEngine;

namespace LightEscape.CameraRig
{
    // 잠수하면 카메라를 조금 더 내려 수면이 화면 가운데쯤 오게 한다.
    [RequireComponent(typeof(CinemachineFollow))]
    public sealed class CameraDip : MonoBehaviour
    {
        [SerializeField] float extra = 1.2f, blendSeconds = .5f;
        CinemachineFollow follow;
        PlayerController player;
        Vector3 baseOffset;
        float amount;

        void Awake()
        {
            follow = GetComponent<CinemachineFollow>();
            baseOffset = follow.FollowOffset;
            player = FindFirstObjectByType<PlayerController>();
        }

        void Update()
        {
            float target = player && player.State == PlayerState.Underwater ? 1 : 0;
            amount = Mathf.MoveTowards(amount, target, Time.deltaTime / Mathf.Max(.01f, blendSeconds));
            follow.FollowOffset = baseOffset + Vector3.down * (extra * Mathf.SmoothStep(0, 1, amount));
        }

        void OnDisable()
        {
            if (follow) follow.FollowOffset = baseOffset;
        }
    }
}
