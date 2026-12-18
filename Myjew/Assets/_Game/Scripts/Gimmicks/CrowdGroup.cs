using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 버스 정류장 사람들. 플레이어가 무리 사이에서 같은 속도로 걸으면(또는 같이 서 있으면) 시민 시선이 크게 줄어든다.
    // 무리는 플레이어 레인 바로 뒤(z +.8)를 천천히 걷는다.
    public sealed class CrowdGroup : MonoBehaviour
    {
        [SerializeField] float startX, travel = 16, speed = 2.4f;
        [SerializeField] float halfWidth = 2.1f, tolerance = 1.4f;
        [SerializeField, Range(0, 1)] float gazeScale = .2f;
        static readonly List<CrowdGroup> groups = new();
        PlayerController player;
        Transform[] members = System.Array.Empty<Transform>();
        Vector3 home, lastPlayer;
        float moved, playerSpeed;
        bool walking;

        public float Velocity => walking ? speed : 0;
        public void Configure(float trigger, float distance, float walkSpeed)
        {
            startX = trigger;
            travel = distance;
            speed = walkSpeed;
        }

        // 시민 시선 배율: 무리에 섞여 있으면 gazeScale, 아니면 1.
        public static float GazeScale(PlayerController target)
        {
            foreach (var group in groups)
                if (group.Shields(target)) return group.gazeScale;
            return 1;
        }

        void Awake()
        {
            home = transform.position;
            player = FindFirstObjectByType<PlayerController>();
            var list = new List<Transform>();
            foreach (Transform child in transform)
                if (child.name.StartsWith("Member")) list.Add(child);
            members = list.ToArray();
            if (player) lastPlayer = player.transform.position;
        }

        void OnEnable()
        {
            groups.Add(this);
            GameEvents.OnRespawn += ResetGroup;
        }

        void OnDisable()
        {
            groups.Remove(this);
            GameEvents.OnRespawn -= ResetGroup;
        }

        void ResetGroup(PlayerController who)
        {
            transform.position = home;
            moved = 0;
            walking = false;
            if (player) lastPlayer = player.transform.position;
        }

        bool Shields(PlayerController target)
        {
            if (!target || target != player || !isActiveAndEnabled) return false;
            if (target.State != PlayerState.Normal && target.State != PlayerState.Crouch) return false;
            var p = target.transform.position;
            if (Mathf.Abs(p.x - transform.position.x) > halfWidth || Mathf.Abs(p.z) > .7f) return false;
            return Mathf.Abs(playerSpeed - Velocity) <= tolerance;
        }

        void Update()
        {
            if (!player || Time.deltaTime <= 0) return;
            var p = player.transform.position;
            float sample = (p.x - lastPlayer.x) / Time.deltaTime;
            lastPlayer = p;
            playerSpeed = Mathf.Lerp(playerSpeed, sample, 1 - Mathf.Exp(-Time.deltaTime * 10));
            if (!walking && moved < travel && p.x >= startX && player.State != PlayerState.Dead) walking = true;
            if (walking)
            {
                float step = Mathf.Min(speed * Time.deltaTime, travel - moved);
                moved += step;
                transform.position += Vector3.right * step;
                if (moved >= travel) walking = false;
            }
            for (int i = 0; i < members.Length; i++)
            {
                // 걷는 동안만 살짝 들썩인다.
                var local = members[i].localPosition;
                local.y = walking ? Mathf.Abs(Mathf.Sin(Time.time * 7 + i * 1.7f)) * .05f : 0;
                members[i].localPosition = local;
            }
        }
    }
}
