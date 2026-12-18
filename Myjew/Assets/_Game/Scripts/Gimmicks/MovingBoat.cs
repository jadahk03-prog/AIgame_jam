using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 경로점을 따라 움직이는 모터 미니보트. 루트 = 수면 높이의 선체 중심.
    // 플레이어는 카메라 쪽 옆면(z=0)의 사다리에 매달리고, 진행 거리 기준으로 체크포인트를 저장한다.
    [DefaultExecutionOrder(-20)]
    public sealed class MovingBoat : MonoBehaviour
    {
        [SerializeField] Vector3[] path = { Vector3.zero, Vector3.right * 10 };
        [SerializeField] float speed = 5.5f, rampSeconds = 2.5f, brakeDistance = 6;
        // 사다리 위치(선체 중심 기준 x)와 사다리를 따라 좌우로 움직일 수 있는 폭(0 = 고정)
        [SerializeField] float ladderX = .6f, ladderSlide;
        // 매달렸을 때 루트(발) 높이: 머리·가슴 표본점이 뱃전(+.4) 위로 나온다. 잠수하면 사다리를 타고 머리까지 잠긴다.
        [SerializeField] float hangHeight = -.1f, diveDrop = 1.8f;
        [SerializeField] float bob = .06f, roll = 1.2f, pitch = .6f;
        [SerializeField] float[] saveDistances = { 16, 46 };
        // 바다 체크포인트 재시작 직후 빛 판정을 잠깐 쉬어 대응할 시간을 준다.
        [SerializeField] float respawnGrace = 1.2f;
        [SerializeField] Vector3 landing;

        PlayerController player;
        CheckpointManager manager;
        IceFloe[] floes = System.Array.Empty<IceFloe>();
        float elapsed, total;
        bool departed, hasSave;
        int nextSave;
        float savedElapsed, savedHang;
        int savedIndex;
        Vector3 savedSpawn;

        public float Elapsed => elapsed;
        public float Distance { get; private set; }
        public bool Departed => departed;
        public bool Arrived => departed && total - Distance < .02f;
        public bool CanBoard => true;
        public float HangMax => ladderSlide;
        public Vector3 Landing => landing;

#if UNITY_EDITOR
        public void Configure(Vector3[] waypoints, float[] saves, Vector3 landingPoint)
        {
            path = waypoints;
            saveDistances = saves;
            landing = landingPoint;
        }
#endif

        void Awake()
        {
            total = 0;
            for (int i = 1; i < path.Length; i++) total += Vector3.Distance(path[i - 1], path[i]);
            player = FindFirstObjectByType<PlayerController>();
            if (player) manager = player.GetComponent<CheckpointManager>();
            var all = FindObjectsByType<IceFloe>(FindObjectsSortMode.None);
            floes = System.Array.FindAll(all, floe => floe.ScrapesHull);
            Place();
        }

        void OnEnable() => GameEvents.OnRespawn += Respawn;
        void OnDisable() => GameEvents.OnRespawn -= Respawn;

        public float ClampHang(float x) => Mathf.Clamp(x, -HangMax, HangMax);

        public Vector3 HangPoint(float localX, float depth)
        {
            var p = transform.position;
            return new Vector3(p.x + ladderX + localX, p.y + hangHeight - depth * diveDrop, 0);
        }

        public void Boarded(PlayerController who)
        {
            if (departed) return;
            departed = true;
            elapsed = 0;
            nextSave = 0;
            GameEvents.Hint(Vector2.down);
        }

        // 앞쪽 레인의 얼음 조각이 선체를 긁고 지나가며 수면의 플레이어를 밀어낸다.
        public float Shove(float localX)
        {
            foreach (var floe in floes)
            {
                if (!floe || !floe.isActiveAndEnabled) continue;
                float f = floe.transform.position.x - (transform.position.x + ladderX);
                float reach = floe.HalfWidth + .3f;
                if (Mathf.Abs(localX - f) >= reach) continue;
                localX = ClampHang(localX < f ? f - reach : f + reach);
            }
            return localX;
        }

        float DistanceAt(float t)
        {
            float ramp = Mathf.Max(.01f, rampSeconds);
            float raw = t < ramp ? speed * t * t / (2 * ramp) : speed * (t - ramp * .5f);
            // 도착 직전에는 같은 속도에서 0까지 부드럽게 감속한다.
            float b = Mathf.Max(.01f, brakeDistance);
            float start = total - b;
            if (raw <= start) return raw;
            float u = Mathf.Min(raw - start, 2 * b);
            return start + u - u * u / (4 * b);
        }

        Vector3 Sample(float d)
        {
            for (int i = 1; i < path.Length; i++)
            {
                float length = Vector3.Distance(path[i - 1], path[i]);
                if (d <= length || i == path.Length - 1)
                    return Vector3.Lerp(path[i - 1], path[i], length > 0 ? Mathf.Clamp01(d / length) : 1);
                d -= length;
            }
            return path.Length > 0 ? path[0] : transform.position;
        }

        void Place()
        {
            float t = Time.time;
            transform.SetPositionAndRotation(Sample(Distance) + Vector3.up * (Mathf.Sin(t * 1.1f) * bob),
                Quaternion.Euler(Mathf.Sin(t * .9f) * roll, 0, Mathf.Sin(t * .7f + 1) * pitch));
        }

        void Update()
        {
            // 재시작 연출 중에는 멈춰 있다가 Respawn에서 되감는다.
            if (player && player.State == PlayerState.Dead) return;
            if (departed && !Arrived) elapsed += Time.deltaTime;
            Distance = DistanceAt(elapsed);
            Place();
            if (departed && player && player.Boat == this && nextSave < saveDistances.Length &&
                Distance >= saveDistances[nextSave])
                Save(nextSave++);
        }

        void Save(int index)
        {
            if (!manager) return;
            savedElapsed = elapsed;
            savedHang = ClampHang(0);
            savedIndex = index;
            savedSpawn = HangPoint(savedHang, 0);
            manager.Activate(savedSpawn);
            hasSave = true;
        }

        void Respawn(PlayerController who)
        {
            if (who != player) return;
            if (hasSave && manager && (manager.Spawn - savedSpawn).sqrMagnitude < .01f)
            {
                departed = true;
                elapsed = savedElapsed;
                nextSave = savedIndex + 1;
                Distance = DistanceAt(elapsed);
                Place();
                who.Hang(this, savedHang, false);
                if (who.TryGetComponent<LightEscape.Detection.ExposureMeter>(out var meter)) meter.Grace(respawnGrace);
                return;
            }
            departed = false;
            elapsed = 0;
            nextSave = 0;
            Distance = 0;
            Place();
        }

        void OnDrawGizmosSelected()
        {
            if (path == null) return;
            Gizmos.color = Color.cyan;
            for (int i = 1; i < path.Length; i++) Gizmos.DrawLine(path[i - 1], path[i]);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(landing, .3f);
        }
    }
}
