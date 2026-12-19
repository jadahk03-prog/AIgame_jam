using System.Collections;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 엔딩 컷신(입력 없음): 트리거에 닿으면 주인공이 서 있는 버스 뒤로 걸어가 뒤쪽 사다리에 매달리고,
    // 버스가 눈 내리는 길을 따라 떠나는 동안 천천히 암전된 뒤 처음부터 다시 시작한다.
    [DefaultExecutionOrder(200)]
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BusRide : MonoBehaviour
    {
        [SerializeField] Transform bus, grip;
        [SerializeField] float walkSpeed = 1.8f, idle = 1, topSpeed = 9, accelerate = 3.5f, rideBeforeFade = 2.5f;
        [SerializeField] float fadeSeconds = 3.2f, holdSeconds = 1;
        bool playing;
        Animator body;

        public void Configure(Transform vehicle, Transform hold)
        {
            bus = vehicle;
            grip = hold;
        }

        void OnTriggerEnter(Collider other)
        {
            if (playing || !other.TryGetComponent<PlayerController>(out var player)) return;
            if (player.State == PlayerState.Dead) return;
            playing = true;
            StartCoroutine(Play(player));
        }

        IEnumerator Play(PlayerController player)
        {
            // 조작을 멈춘다(사다리·배관과 같은 방식: 컨트롤러를 잠시 끔).
            var motor = player.GetComponent<CharacterController>();
            player.enabled = false;
            motor.enabled = false;
            foreach (var candidate in player.GetComponentsInChildren<Animator>())
                if (candidate.runtimeAnimatorController) body = candidate;
            var t = player.transform;
            t.rotation = Quaternion.LookRotation(Vector3.right);

            // 1) 버스 뒤까지 걸어간다.
            var stand = new Vector3(grip.position.x - .35f,t.position.y,t.position.z);
            while ((t.position - stand).sqrMagnitude > .0004f)
            {
                t.position = Vector3.MoveTowards(t.position,stand,walkSpeed * Time.deltaTime);
                if (body) body.SetFloat("Speed",walkSpeed);
                yield return null;
            }
            if (body) body.SetFloat("Speed",0);

            // 2) 뒤쪽 사다리를 잡고 올라 매달린다.
            var from = t.position;
            for (float k = 0; k < 1; k += Time.deltaTime / .6f)
            {
                t.position = Vector3.Lerp(from,grip.position,Mathf.SmoothStep(0,1,k));
                yield return null;
            }
            t.position = grip.position;
            t.SetParent(grip,true);
            hanging = true;

            // 3) 잠깐 시동(차체가 떨림) 후 출발, 점점 빨라진다. 달리는 중에 암전.
            LightEscape.Audio.GameAudio.Play(LightEscape.Audio.Cue.Bus,bus.position);
            var rest = bus.position;
            for (float k = 0; k < idle; k += Time.deltaTime)
            {
                bus.position = rest + Vector3.up * (Mathf.Sin(Time.time * 60) * .015f);
                yield return null;
            }
            bus.position = rest;
            float speed = 0, moving = 0;
            bool fading = false;
            while (true)
            {
                speed = Mathf.MoveTowards(speed,topSpeed,topSpeed / accelerate * Time.deltaTime);
                bus.position += Vector3.right * (speed * Time.deltaTime);
                moving += Time.deltaTime;
                if (!fading && moving >= rideBeforeFade)
                {
                    fading = true;
                    StartCoroutine(CityExit.FadeAndRestart(fadeSeconds,holdSeconds));
                }
                yield return null;
            }
        }

        bool hanging;

        // PlayerVisual이 매 프레임 끄므로 그 뒤에 매달린 자세를 켠다.
        void LateUpdate()
        {
            if (hanging && body) body.SetBool("IsHanging",true);
        }
    }
}
