using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 옥상 감시 헬기. 화면 안쪽 멀리 높은 곳에서 좌우로 오가며, 탐조등을 카메라 쪽 옥상 레인으로 낮게 비춘다(역광 규칙).
    // 끝에서 잠깐 멈춘다. 빨래 앞에 숙이면 가려지고, 줄에 매달린 동안에는 숨을 곳이 없다.
    public sealed class Helicopter : MonoBehaviour
    {
        [SerializeField] float minX = 526, maxX = 577, speed = 4.2f, pause = 1.3f;
        [SerializeField] float laneY = 4.8f, lead = 0;
        [SerializeField] SearchLight lamp;
        float x, wait, home, baseY;
        int direction = -1;

        public void Configure(float from, float to, float aimHeight, SearchLight light)
        {
            minX = from;
            maxX = to;
            laneY = aimHeight;
            lamp = light;
        }

        void Awake()
        {
            home = x = transform.position.x;
            baseY = transform.position.y;
        }

        void OnEnable() => GameEvents.OnRespawn += Restart;
        void OnDisable() => GameEvents.OnRespawn -= Restart;

        void Restart(PlayerController player)
        {
            x = home;
            direction = -1;
            wait = 0;
        }

        void Update()
        {
            if (wait > 0) wait -= Time.deltaTime;
            else
            {
                x += direction * speed * Time.deltaTime;
                if (x >= maxX || x <= minX)
                {
                    x = Mathf.Clamp(x, minX, maxX);
                    direction *= -1;
                    wait = pause;
                }
            }
            transform.position = new Vector3(x, baseY + Mathf.Sin(Time.time * 1.7f) * .25f, transform.position.z);
            // 진행 방향으로 살짝 기운다.
            transform.rotation = Quaternion.Euler(0, 180, (wait > 0 ? 0 : -direction) * 6);
            if (!lamp) return;
            var aim = new Vector3(x + direction * lead, laneY, 0);
            lamp.transform.forward = aim - lamp.transform.position;
        }
    }
}
