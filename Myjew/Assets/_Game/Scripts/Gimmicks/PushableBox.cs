using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class PushableBox : MonoBehaviour
    {
        [SerializeField, Min(.01f)] float speed = 1.8f;
        [SerializeField, Min(.1f)] float travel = 4;
        MirrorStand mirror;
        float left, right, contact;
        public bool Docked => transform.position.x >= right - .001f;
        public bool Moving { get; private set; }

        public void Configure(float distance) => travel = distance;

        void Awake()
        {
            mirror = GetComponent<MirrorStand>();
            left = transform.position.x;
            right = left + travel;
            contact = GetComponent<BoxCollider>().size.x * .5f + .28f;
        }

        void OnEnable() => GameEvents.OnPlayerCaught += Restore;
        void OnDisable() => GameEvents.OnPlayerCaught -= Restore;
        void LateUpdate() => Moving = false;

        void Restore(PlayerController player)
        {
            transform.position = new Vector3(left,transform.position.y,transform.position.z);
            Moving = false;
        }

        // 측면 손잡이만 플레이어 레인과 겹치고 본체는 엄폐물 레인에 남는다.
        public float Resolve(float x, float step, bool canPush)
        {
            if (step == 0 || (mirror ? mirror.Released : Docked)) return step;
            float direction = Mathf.Sign(step);
            float gap = (transform.position.x - x) * direction - contact;
            if (gap < -contact || gap >= Mathf.Abs(step)) return step;
            float approach = Mathf.Max(0,gap);
            if (!canPush || (mirror && Docked)) return approach * direction;
            float distance = Mathf.Min(speed * Time.deltaTime, Mathf.Abs(step)-approach);
            var p = transform.position;
            float next = Mathf.Clamp(p.x + direction * distance,left,right);
            Moving = !Mathf.Approximately(next,p.x);
            transform.position = new Vector3(next,p.y,p.z);
            return approach * direction + next - p.x;
        }
    }
}
