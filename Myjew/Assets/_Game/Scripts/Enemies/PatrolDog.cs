using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Gimmicks;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    public sealed class PatrolDog : MonoBehaviour
    {
        public enum Mode { Idle, Alert, Investigate, Search, Return, Lured, Eating }
        public Mode State { get; private set; }
        public float Suspicion { get; private set; }
        public Vector3 Target => target;
        [SerializeField] float patrolWidth = 1.1f, patrolSpeed = 1, runSpeed = 4.2f;
        [SerializeField] float alertTime = 1.5f, loud = 10, searchTime = 6;
        [SerializeField] float graceTime;
        [SerializeField] float approachDelay;
        [SerializeField] float smell = 1.2f, lureRadius = 8, eatTime = 5;
        [SerializeField] float loseTrailSeconds = 2;
        Vector3 home, target;
        int direction = 1, segment, cursor;
        float timer, lastHeard = -10;
        PlayerController player;
        FootprintTrail trail;
        PickupItem meat;
        Transform head;
        Quaternion neutral;

        public void Configure(float width, float alertSeconds, float grace, float delay)
        {
            patrolWidth = width;
            alertTime = alertSeconds;
            graceTime = grace;
            approachDelay = delay;
        }

        void Awake()
        {
            home = transform.position;
            player = FindFirstObjectByType<PlayerController>();
            trail = player.GetComponent<FootprintTrail>();
            meat = FindFirstObjectByType<PickupItem>();
            head = GetComponent<VisualSlot>().Visual.Find("DogHead");
            if (head) neutral = head.localRotation;
        }

        void OnEnable()
        {
            NoiseSystem.Heard += Hear;
            GameEvents.OnPlayerCaught += ResetDog;
        }

        void OnDisable()
        {
            NoiseSystem.Heard -= Hear;
            GameEvents.OnPlayerCaught -= ResetDog;
        }

        void ResetDog(PlayerController caught)
        {
            transform.position = home;
            direction = 1;
            transform.forward = Vector3.right;
            State = Mode.Idle;
            Suspicion = 0;
            lastHeard = -10;
            if (head) head.localRotation = neutral;
        }

        Vector3 GroundTarget(float x)
        {
            var goal = new Vector3(x,0,0);
            var height = Vector3.up * .4f;
            // Stop at the rock face even if the sound came from the top.
            if (Physics.Linecast(transform.position + height,goal + height,out var hit,
                    1 << GameLayers.NoFootprint,QueryTriggerInteraction.Ignore))
                return hit.point - height + hit.normal * .42f;
            return goal;
        }

        void Hear(Vector3 point, float radius)
        {
            // 체감 거리 기준은 횡스크롤 레일. 배경 레인의 연출용 깊이는 제외한다.
            if (State == Mode.Lured || State == Mode.Eating || State == Mode.Return ||
                Mathf.Abs(point.x - transform.position.x) > radius ||
                Time.time - lastHeard < .12f) return;
            if (State == Mode.Alert && (Suspicion >= 1 || (alertTime - timer < graceTime && radius < loud))) return;
            lastHeard = Time.time;
            target = GroundTarget(point.x);
            if (State == Mode.Search || State == Mode.Investigate)
            {
                State = Mode.Investigate;
                return;
            }
            if (State == Mode.Alert || radius >= loud)
            {
                State = approachDelay > 0 ? Mode.Alert : Mode.Investigate;
                timer = approachDelay;
                Suspicion = 1;
                return;
            }
            State = Mode.Alert;
            timer = alertTime;
            Suspicion = .55f;
        }

        bool Move(Vector3 goal, float speed)
        {
            var delta = goal - transform.position;
            if (delta.sqrMagnitude > .0001f) transform.forward = delta.normalized;
            transform.position = Vector3.MoveTowards(transform.position,goal,speed * Time.deltaTime);
            return (transform.position - goal).sqrMagnitude < .0025f;
        }

        void LateUpdate()
        {
            if (!player || player.State == PlayerState.Dead) return;
            bool buried = player.SnowProtected;
            if (buried && (State == Mode.Alert || State == Mode.Investigate || State == Mode.Search))
            {
                if (player.BuriedSeconds < loseTrailSeconds) return;
                State = Mode.Return;
                Suspicion = 0;
                target = home;
            }
            timer -= Time.deltaTime;
            if (State != Mode.Eating && State != Mode.Lured && meat &&
                meat.State == PickupItem.Status.Dropped &&
                Mathf.Abs(meat.transform.position.x - transform.position.x) <= lureRadius)
            {
                State = Mode.Lured;
                target = GroundTarget(meat.transform.position.x);
            }

            if (head) head.localRotation = neutral;
            switch (State)
            {
                case Mode.Idle:
                    if (Move(home + Vector3.right * (direction * patrolWidth),patrolSpeed)) direction *= -1;
                    break;
                case Mode.Alert:
                    if (head)
                    {
                        var look = Quaternion.LookRotation(target - transform.position);
                        head.rotation = look;
                    }
                    else transform.forward = target - transform.position;
                    if (timer <= 0) State = Suspicion >= 1 ? Mode.Investigate : Mode.Idle;
                    break;
                case Mode.Investigate:
                    if (Move(target,runSpeed))
                    {
                        State = Mode.Search;
                        segment = -1;
                        cursor = 0;
                        timer = searchTime;
                    }
                    break;
                case Mode.Search:
                    if (Move(target,runSpeed * .75f) && trail &&
                        trail.Next(transform.position.x, ref segment, ref cursor, out var next))
                        target = GroundTarget(next.x);
                    if (timer <= 0) State = Mode.Return;
                    break;
                case Mode.Lured:
                    if (Move(target,runSpeed))
                    {
                        State = Mode.Eating;
                        timer = eatTime;
                    }
                    break;
                case Mode.Eating:
                    if (head) head.localRotation = Quaternion.Euler(32,0,0);
                    if (timer <= 0)
                    {
                        meat.Consume();
                        State = Mode.Return;
                    }
                    break;
                case Mode.Return:
                    if (Move(home,runSpeed)) State = Mode.Idle;
                    break;
            }

            if (State != Mode.Alert && State != Mode.Investigate && State != Mode.Search) Suspicion = 0;
            if (buried || State == Mode.Return || State == Mode.Lured || State == Mode.Eating) return;
            var offset = player.transform.position - transform.position;
            float radius = player.State == PlayerState.Hide ? smell : .62f;
            if (offset.sqrMagnitude <= radius * radius) GameEvents.Catch(player);
        }
    }
}
