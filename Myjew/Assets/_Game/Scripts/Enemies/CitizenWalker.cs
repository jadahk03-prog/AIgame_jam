using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Gimmicks;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 걷거나 서 있는 시민. 시선 안에 오래 있으면 신고 게이지(머리 위 원형)가 차고, 가득 차면 경찰을 부른다.
    // 즉시 실패는 아니다.
    public sealed class CitizenWalker : MonoBehaviour
    {
        [SerializeField] Vector3 pointA, pointB;
        [SerializeField] Vector3 look = Vector3.back;
        [SerializeField] float speed = 1.1f, pause = 2.6f;
        [SerializeField] float noticeSeconds = 1.3f, decayPerSecond = .45f, cooldown = 7;
        public float Notice { get; private set; }
        public bool Reporting => Time.time < reportUntil;
        GazeCone gaze;
        PlayerController player;
        PlayerSamplePoints points;
        Vector3 home;
        int leg;
        float wait, reportUntil, quietUntil;

        public void Configure(Vector3 a, Vector3 b, Vector3 lookDirection, float walkSpeed)
        {
            pointA = a;
            pointB = b;
            look = lookDirection;
            speed = walkSpeed;
        }

        void Awake()
        {
            home = transform.position;
            gaze = GetComponentInChildren<GazeCone>();
            player = FindFirstObjectByType<PlayerController>();
            if (player) points = player.GetComponent<PlayerSamplePoints>();
            if ((pointA - pointB).sqrMagnitude < .01f) pointA = pointB = home;
            Face(look, 1);
        }

        void OnEnable() => GameEvents.OnRespawn += ResetCitizen;
        void OnDisable() => GameEvents.OnRespawn -= ResetCitizen;

        void ResetCitizen(PlayerController who)
        {
            transform.position = home;
            leg = 0;
            wait = 0;
            Notice = 0;
            reportUntil = quietUntil = 0;
            Face(look, 1);
            if (gaze) gaze.SetAlarm(0);
        }

        void Face(Vector3 direction, float blend)
        {
            direction.y = 0;
            if (direction.sqrMagnitude < .0001f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), blend);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Walk(dt);
            if (!player || !points || !gaze) return;
            if (player.State == PlayerState.Dead)
            {
                Notice = 0;
                gaze.SetAlarm(0);
                return;
            }
            if (Reporting)
            {
                // 전화하는 동안 플레이어 쪽을 본다.
                Face(player.transform.position - transform.position, dt * 6);
                gaze.SetAlarm(1);
                return;
            }
            if (Notice >= 1) Notice = 0;
            float seen = Time.time < quietUntil ? 0 : gaze.GetExposure(points) * CrowdGroup.GazeScale(player);
            Notice = seen > 0
                ? Mathf.Min(1, Notice + seen / noticeSeconds * dt)
                : Mathf.Max(0, Notice - decayPerSecond * dt);
            if (Notice >= 1)
            {
                CityAlarm.Report(player.transform.position);
                reportUntil = Time.time + 1.6f;
                quietUntil = Time.time + cooldown;
            }
            gaze.SetAlarm(Notice);
        }

        void Walk(float dt)
        {
            if (Reporting) return;
            if ((pointA - pointB).sqrMagnitude < .01f)
            {
                Face(look, dt * 4);
                return;
            }
            if (wait > 0)
            {
                wait -= dt;
                Face(look, dt * 4);
                return;
            }
            var goal = leg == 0 ? pointB : pointA;
            var p = Vector3.MoveTowards(transform.position, goal, speed * dt);
            Face(goal - transform.position, dt * 8);
            transform.position = p;
            if ((p - goal).sqrMagnitude < .0004f)
            {
                leg = 1 - leg;
                wait = pause;
            }
        }
    }
}
