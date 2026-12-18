using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 공장 옥상 뒤쪽 높은 통로에 선 배경 경찰. 평소엔 손전등을 끄고 천천히 서성이다가,
    // 아주 가끔 손전등을 켜 들어 올린 뒤(예고) 옥상 레인을 카메라 쪽으로 비추며 좌우로 훑는다.
    // 빛은 화면 안쪽에서 앞쪽으로 들어오므로 빨래 앞에 숙이면 가려진다.
    public sealed class RoofWatcher : MonoBehaviour
    {
        [SerializeField] SearchLight lamp;
        [SerializeField] float laneY = 4.8f, wander = 1.6f, walkSpeed = .6f;
        [SerializeField] float firstDelay = 8, minGap = 12, maxGap = 18;
        [SerializeField] float raiseTime = 1, sweepTime = 2.6f, sweepHalf = 5;
        Light spot;
        float homeX, timer, intensity, sweepSign = 1, walkDir = 1;
        enum Phase { Idle, Raise, Sweep }
        Phase phase;

        public void Configure(SearchLight light, float aimHeight, float delay)
        {
            lamp = light;
            laneY = aimHeight;
            firstDelay = delay;
        }

        // 머리 위 빨간 느낌표: 손전등을 들어 옥상을 비추려는 동안(예고 포함)
        public bool Suspicious => phase != Phase.Idle;

        void Awake()
        {
            homeX = transform.position.x;
            spot = lamp.GetComponent<Light>();
            intensity = spot.intensity;
            Restart(null);
        }

        void OnEnable() => GameEvents.OnRespawn += Restart;
        void OnDisable() => GameEvents.OnRespawn -= Restart;

        void Restart(PlayerController player)
        {
            phase = Phase.Idle;
            timer = firstDelay;
            spot.enabled = false;
            var p = transform.position;
            transform.position = new Vector3(homeX,p.y,p.z);
        }

        void Update()
        {
            var p = transform.position;
            timer -= Time.deltaTime;
            switch (phase)
            {
                case Phase.Idle:
                    // 통로 위를 천천히 서성인다.
                    p.x += walkDir * walkSpeed * Time.deltaTime;
                    if (Mathf.Abs(p.x - homeX) > wander) { p.x = homeX + Mathf.Sign(p.x - homeX) * wander; walkDir *= -1; }
                    transform.position = p;
                    transform.rotation = Quaternion.LookRotation(new Vector3(walkDir,0,-.6f));
                    if (timer <= 0)
                    {
                        phase = Phase.Raise;
                        timer = raiseTime;
                        sweepSign = Random.value < .5f ? 1 : -1;
                    }
                    break;
                case Phase.Raise:
                    if (timer <= 0) { phase = Phase.Sweep; timer = sweepTime; spot.enabled = true; }
                    break;
                case Phase.Sweep:
                    if (timer <= 0)
                    {
                        phase = Phase.Idle;
                        timer = Random.Range(minGap,maxGap);
                        spot.enabled = false;
                    }
                    break;
            }
            if (phase == Phase.Idle) return;
            // 카메라 쪽(옥상)을 바라본다.
            transform.rotation = Quaternion.LookRotation(Vector3.back);
            // 예고(Raise)에는 빛을 켜지 않고 돌아서서 머리 위 느낌표만 보인다(들어 올리는 빛이 플레이어를 스치지 않게).
            if (phase == Phase.Raise) return;
            Vector3 aim;
            {
                // 옥상 레인을 한쪽 끝에서 반대쪽 끝까지 훑는다.
                float t = 1 - timer / sweepTime;
                spot.intensity = intensity;
                float drop = Mathf.Clamp01(t * 4);
                aim = new Vector3(p.x + sweepSign * sweepHalf * (2 * t - 1),Mathf.Lerp(laneY + 4,laneY,drop),0);
            }
            lamp.transform.rotation = Quaternion.LookRotation(aim - lamp.transform.position);
        }
    }
}
