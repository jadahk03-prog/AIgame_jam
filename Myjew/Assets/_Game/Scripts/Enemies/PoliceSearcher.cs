using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Gimmicks;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 도시 경찰. Patrol(뒤쪽 도로 레인을 오가며 손전등) → Respond(신고·소리·발자국 위치로) →
    // Search(그 주변 숨을 곳을 하나씩 비춰 봄, 약 4초) → Return.
    // 손전등은 뒤쪽 레인에서 플레이어 레인(카메라 쪽)을 향해 낮게 비춘다. 엄폐물 앞에 숙이면 가려진다.
    public sealed class PoliceSearcher : MonoBehaviour
    {
        public enum Mode { Patrol, Respond, Search, Return }
        public Mode State { get; private set; }
        public bool Alarmed => State == Mode.Respond || State == Mode.Search;
        // 머리 위 빨간 느낌표: 수색 중이거나 손전등에 플레이어가 비치는 동안
        public bool Suspicious => Alarmed || (flashlight && flashlight.SeesPlayer);

        [SerializeField] RailFrame frame = new(Vector3.zero, Vector3.right);
        [SerializeField] float laneDepth = 10;
        // 뒤쪽 도로가 트인 구간(레일 좌표). 그 밖은 집들이 있어 집 앞(nearDepth)으로만 다닌다.
        [SerializeField] float openFrom = -1000, openTo = 1000, nearDepth = 9;
        [SerializeField] float patrolWidth = 4, minS = -1000, maxS = 1000;
        [SerializeField] float walk = 1.3f, run = 3.4f, scan = 4.2f;
        [SerializeField] float searchSeconds = 4, checkSeconds = 1.15f, spotRadius = 7.5f;
        [SerializeField] float reportRange = 48, trailRadius = 5.5f;
        [SerializeField] bool answersReports = true;
        [SerializeField] SearchLight flashlight;
        [SerializeField] Material markerMaterial;

        PlayerController player;
        FootprintTrail trail;
        readonly List<(HideSpot spot, float s)> spots = new();
        readonly List<(HideSpot spot, float s)> queue = new();
        readonly Dictionary<HideSpot, float> halfWidth = new();
        Transform marker;
        Material markerInstance;
        float homeS, suspicion, timer, checkTimer, lastPrint, phase, aimS;
        int direction = 1;
        (HideSpot spot, float s)? checking;

        public void Configure(RailFrame rail, float depth, float width, float min, float max,
            bool reports, SearchLight lamp, Material ghost)
        {
            frame = rail;
            laneDepth = depth;
            patrolWidth = width;
            minS = min;
            maxS = max;
            answersReports = reports;
            flashlight = lamp;
            markerMaterial = ghost;
        }

        public void SetOpenRoad(float from, float to)
        {
            openFrom = from;
            openTo = to;
        }

        bool Open(float s) => s >= openFrom && s <= openTo;
        float Lane(float s) => Open(s) ? laneDepth : Mathf.Min(laneDepth, nearDepth);

        float S => frame.S(transform.position);

        void Awake()
        {
            homeS = S;
            phase = homeS * .37f;
            player = FindFirstObjectByType<PlayerController>();
            if (player) trail = player.GetComponent<FootprintTrail>();
            foreach (var spot in FindObjectsByType<HideSpot>(FindObjectsSortMode.None))
            {
                float s = frame.S(spot.transform.position), d = frame.D(spot.transform.position);
                if (s < minS - 1 || s > maxS + 1 || Mathf.Abs(d - 1.2f) >= 1) continue;
                spots.Add((spot, s));
                float half = 1;
                foreach (var box in spot.GetComponents<BoxCollider>())
                    if (!box.isTrigger) half = box.size.x * .5f;
                halfWidth[spot] = half;
            }
            BuildMarker();
            ResetPolice(null);
        }

        void BuildMarker()
        {
            if (!markerMaterial) return;
            var ghost = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            ghost.name = name + " Suspect Marker";
            Destroy(ghost.GetComponent<Collider>());
            ghost.layer = GameLayers.Background;
            ghost.transform.localScale = new Vector3(.7f, .9f, .7f);
            var renderer = ghost.GetComponent<MeshRenderer>();
            markerInstance = new Material(markerMaterial) { color = new Color(.9f, .93f, 1, .16f) };
            renderer.sharedMaterial = markerInstance;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker = ghost.transform;
            ghost.SetActive(false);
        }

        void OnDestroy()
        {
            if (marker) Destroy(marker.gameObject);
            if (markerInstance) Destroy(markerInstance);
        }

        void OnEnable()
        {
            NoiseSystem.Heard += Hear;
            CityAlarm.Reported += OnReport;
            GameEvents.OnRespawn += ResetPolice;
        }

        void OnDisable()
        {
            NoiseSystem.Heard -= Hear;
            CityAlarm.Reported -= OnReport;
            GameEvents.OnRespawn -= ResetPolice;
        }

        void ResetPolice(PlayerController who)
        {
            transform.position = frame.Point(homeS, laneDepth);
            State = Mode.Patrol;
            checking = null;
            queue.Clear();
            lastPrint = Time.time;
            if (marker) marker.gameObject.SetActive(false);
        }

        bool InCorridor(Vector3 point) =>
            Mathf.Abs(frame.D(point)) < 3 && frame.S(point) >= minS - 2 && frame.S(point) <= maxS + 2;

        void Suspect(float s)
        {
            suspicion = Mathf.Clamp(s, minS, maxS);
            State = Mode.Respond;
            checking = null;
            queue.Clear();
        }

        void Hear(Vector3 point, float radius)
        {
            if (!InCorridor(point)) return;
            if (Mathf.Abs(frame.S(point) - S) > radius) return;
            Suspect(frame.S(point));
        }

        void OnReport(Vector3 point)
        {
            if (!answersReports || !InCorridor(point)) return;
            if (Vector3.Distance(point, transform.position) > reportRange) return;
            Suspect(frame.S(point));
        }

        bool Move(float s, float depth, float speed)
        {
            var goal = frame.Point(s, depth);
            goal.y = transform.position.y;
            var delta = goal - transform.position;
            if (!flashlight && delta.sqrMagnitude > .0004f) transform.forward = Vector3.ProjectOnPlane(delta, Vector3.up).normalized;
            transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
            return (transform.position - goal).sqrMagnitude < .003f;
        }

        // 엄폐물을 뚫고 지나가지 않도록: 레일 방향으로 움직일 때는 엄폐물 뒤(깊이 2.6 이상)로 돌아서 간다.
        bool Route(float s, float depth, float speed)
        {
            float cs = S, cd = frame.D(transform.position);
            if (Mathf.Abs(cs - s) > .05f)
            {
                float travel = Open(cs) && Open(s) ? Mathf.Max(depth, 2.6f) : Mathf.Max(2.6f, Mathf.Min(depth, nearDepth));
                if (Mathf.Abs(cd - travel) > .05f) Move(cs, travel, speed);
                else Move(s, travel, speed);
                return false;
            }
            return Move(s, depth, speed);
        }

        void Aim(float s, float height = .6f)
        {
            if (!flashlight) return;
            var aim = frame.Point(s, 0) + Vector3.up * height;
            var hand = transform.position + Vector3.up * 1.3f;
            var facing = Vector3.ProjectOnPlane(aim - hand, Vector3.up);
            if (facing.sqrMagnitude > .001f) transform.forward = Vector3.Slerp(transform.forward, facing.normalized, Time.deltaTime * 8);
            flashlight.transform.position = hand + transform.forward * .4f;
            flashlight.transform.forward = aim - flashlight.transform.position;
        }

        void FollowTrail(float centerS, float radius)
        {
            if (!trail) return;
            var near = frame.Point(centerS, 0);
            if (!trail.Newest(near, radius, lastPrint, out var print, out float stamp)) return;
            lastPrint = stamp;
            if (InCorridor(print)) Suspect(frame.S(print));
        }

        void BuildQueue()
        {
            queue.Clear();
            foreach (var entry in spots)
                if (entry.spot && Mathf.Abs(entry.s - suspicion) <= spotRadius) queue.Add(entry);
            queue.Sort((a, b) => Mathf.Abs(a.s - suspicion).CompareTo(Mathf.Abs(b.s - suspicion)));
            // 같은 곳에 연달아 숨었다면 그곳부터 확인한다.
            if (CityAlarm.Repeats >= 2)
            {
                int index = queue.FindIndex(entry => entry.spot == CityAlarm.LastSpot);
                if (index > 0)
                {
                    var first = queue[index];
                    queue.RemoveAt(index);
                    queue.Insert(0, first);
                }
            }
            if (queue.Count > 3) queue.RemoveRange(3, queue.Count - 3);
        }

        void LateUpdate()
        {
            if (!player || player.State == PlayerState.Dead || Time.deltaTime <= 0) return;
            CityAlarm.Track(player);
            float dt = Time.deltaTime;
            float s = S;
            switch (State)
            {
                case Mode.Patrol:
                    if (Move(homeS + direction * patrolWidth, laneDepth, walk)) direction *= -1;
                    aimS = s + Mathf.Sin(Time.time * .55f + phase) * scan;
                    Aim(aimS);
                    // 순찰 중에는 손전등이 비춘 곳의 발자국만 알아챈다.
                    FollowTrail(aimS, 1.4f);
                    break;
                case Mode.Respond:
                    Aim(suspicion);
                    if (Route(suspicion, Lane(suspicion), run))
                    {
                        State = Mode.Search;
                        timer = searchSeconds;
                        BuildQueue();
                    }
                    FollowTrail(s, trailRadius);
                    break;
                case Mode.Search:
                    timer -= dt;
                    UpdateSearch(s, dt);
                    if (State == Mode.Search) FollowTrail(s, trailRadius);
                    break;
                case Mode.Return:
                    Aim(s + direction * 2.5f + Mathf.Sin(Time.time * .7f + phase) * 2);
                    if (Route(homeS, Lane(homeS), walk)) State = Mode.Patrol;
                    FollowTrail(s, trailRadius);
                    break;
            }

            if (marker)
            {
                marker.gameObject.SetActive(Alarmed);
                if (Alarmed) marker.position = frame.Point(suspicion, 0) + Vector3.up * .9f;
            }
            var offset = player.transform.position - transform.position;
            offset.y = 0;
            if (offset.sqrMagnitude < .75f * .75f) GameEvents.Catch(player);
        }

        void UpdateSearch(float s, float dt)
        {
            if (checking == null && queue.Count > 0)
            {
                checking = queue[0];
                queue.RemoveAt(0);
                checkTimer = checkSeconds;
            }
            if (checking is { } target && target.spot)
            {
                // 숨을 곳 정면 뒤쪽, 멀리(뒤쪽 도로 레인)에 서서 손전등으로 비춰 본다. 가까이 오지 않는다.
                // 가까이서 엄폐물 사이 틈으로 비스듬히 보면 엄폐물 앞의 플레이어가 옆에서 보이므로, 항상 멀리서 정면으로만 본다.
                // 판정은 손전등 빛(엄폐물 Raycast) 그대로라, 앞면에 숙여 있으면 엄폐물이 빛을 막아 준다. 서 있으면 머리가 보인다.
                if (!Route(target.s, Lane(target.s), run))
                {
                    Aim(target.s, .5f);
                    return;
                }
                Aim(target.s, .45f);
                checkTimer -= dt;
                if (checkTimer <= 0) checking = null;
                return;
            }
            checking = null;
            // 확인할 곳이 없으면 의심 위치 주변을 좌우로 비춰 본다.
            Route(suspicion, Lane(suspicion), run);
            Aim(suspicion + Mathf.Sin(Time.time * 2.2f) * 2.2f);
            if (timer <= 0) State = Mode.Return;
        }

    }
}
