using UnityEngine;

namespace LightEscape.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerSamplePoints : MonoBehaviour
    {
        [SerializeField, Range(0, 1)] float head = .87f, chest = .44f, feet = .08f;
        [SerializeField, Range(0, .25f)] float backOffset = .19f;
        CharacterController motor;
        PlayerController player;
        public bool SnowProtected => player && player.SnowProtected;

        void Awake()
        {
            motor = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
        }

        // 좌우를 돌아봐도 빛이 닿는 등 쪽(+Z)의 표본 위치는 유지한다.
        Vector3 Point(float fraction) => transform.TransformPoint(
            motor.center + Vector3.up * ((fraction - .5f) * motor.height)) + Vector3.forward * backOffset;

        public Vector3 Head => Point(head);
        public Vector3 Chest => Point(chest);
        public Vector3 Feet => Point(feet);
    }
}
