using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Detection
{
    [RequireComponent(typeof(Light))]
    public sealed class SearchLight : MonoBehaviour, IDetector
    {
        [SerializeField] bool sweep = true;
        [SerializeField, Range(0, 45)] float halfSweepAngle = 10;
        [SerializeField, Min(0)] float travelX = 7;
        [SerializeField, Min(.1f)] float period = 10;
        [SerializeField, Min(0)] float endPause = 1.9f;
        [SerializeField, Min(0)] float glowDiameter = 13;
        // 빛줄기 메시가 끝나는 바닥 높이 (바다에서는 수면).
        [SerializeField] float floorHeight;
        public void SetFloor(float height) => floorHeight = height;
        [SerializeField] LineRenderer incidentBeam;
        Material glowMaterial;
        MeshRenderer glow;
        Light spot;
        Quaternion rest;
        Vector3 origin;
        int occluders;
        float elapsed;
        float blindedUntil;
        public float SweepSpeed { get; set; } = 1;
        public bool Blinded => Time.time < blindedUntil;

        public void ConfigureTower(LineRenderer beam, float arc = 22.5f, float cycle = 9, float glow = 13)
        {
            incidentBeam = beam;
            glowDiameter = glow;
            travelX = 0;
            halfSweepAngle = arc;
            period = cycle;
            endPause = .6f;
        }

        public void Blind(float seconds)
        {
            blindedUntil = Time.time + seconds;
            spot.enabled = false;
        }

        public void ResetTower()
        {
            blindedUntil = 0;
            spot.enabled = true;
            SweepSpeed = 1;
            elapsed = 0;
        }

        public void ConfigureFlashlight(LineRenderer beam = null)
        {
            incidentBeam = beam;
            sweep = false;
            glowDiameter = 0;
        }

        void Awake()
        {
            spot = GetComponent<Light>();
            rest = transform.localRotation;
            origin = transform.localPosition;
            occluders = 1 << GameLayers.Occluder;
            if (glowDiameter <= 0) return;
            var shader = Resources.Load<Shader>("BacklightGlow");
            if (!shader) return;
            var halo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            halo.name = "Backlight Glow";
            var collider = halo.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            halo.transform.SetParent(transform, false);
            halo.transform.localScale = Vector3.one * glowDiameter;
            glow = halo.GetComponent<MeshRenderer>();
            glow.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glowMaterial = new Material(shader);
            glow.sharedMaterial = glowMaterial;
        }

        void LateUpdate()
        {
            if (glow) glow.enabled = spot.isActiveAndEnabled && spot.intensity > 0;
            if (!incidentBeam) return;
            incidentBeam.enabled = spot.isActiveAndEnabled;
            if (!incidentBeam.enabled) return;
            var p = transform.position;
            var direction = transform.forward;
            float distance = direction.y < 0 ? Mathf.Min(spot.range,(floorHeight-p.y)/direction.y) : spot.range;
            if (Physics.Raycast(p,direction,out var hit,distance,occluders,QueryTriggerInteraction.Ignore))
                distance = hit.distance;
            incidentBeam.SetPosition(0,p);
            incidentBeam.SetPosition(1,p+direction*distance);
        }

        void OnDestroy()
        {
            if (glowMaterial) Destroy(glowMaterial);
        }

        void OnEnable() => ExposureMeter.Register(this);
        void OnDisable()
        {
            ExposureMeter.Unregister(this);
            if (glow) glow.enabled = false;
            if (incidentBeam) incidentBeam.enabled = false;
        }

        void Update()
        {
            if (!sweep) return;
            if (Blinded) return;
            if (blindedUntil > 0)
            {
                spot.enabled = true;
                blindedUntil = 0;
            }
            elapsed = (elapsed + Time.deltaTime * SweepSpeed) % period;
            float half = period * .5f;
            float travel = Mathf.Max(.01f, half - endPause);
            float t = Mathf.Clamp01(elapsed % half / travel);
            float phase = (2 * t - 1) * (elapsed < half ? 1 : -1);
            // 광원도 이동해야 상자의 투영 그림자가 움직인다.
            transform.localPosition = PositionAt(origin, phase);
            transform.localRotation = RotationAt(rest, phase);
        }

        // 이 빛이 방금(0.25초 안) 플레이어를 비췄는지. 머리 위 느낌표 표시용(판정에는 쓰지 않는다).
        float lastSeen = -10;
        public bool SeesPlayer => Time.time - lastSeen < .25f;

        public float GetExposure(PlayerSamplePoints points)
        {
            float value = Exposure(points);
            if (value > 0) lastSeen = Time.time;
            return value;
        }

        float Exposure(PlayerSamplePoints points)
        {
            if (points.SnowProtected) return 0;
            if (!spot.isActiveAndEnabled || spot.type != LightType.Spot || spot.intensity <= 0) return 0;
            float limit = Mathf.Cos(spot.spotAngle * .5f * Mathf.Deg2Rad);
            float seen = (Visible(points.Head, limit) + Visible(points.Chest, limit) +
                    Visible(points.Feet, limit)) / 3f;
            if (!strict || seen >= 1) return seen;
            // 엄격한 빛: 몸이 그림자 밖으로 걸치면 보통보다 빨리 들킨다.
            // 머리·가슴·발 중 하나라도 보이면 2/3만큼, 몸 가장자리만 살짝 나가면 1/3만큼 노출.
            if (seen > 0) return Mathf.Max(seen, .67f);
            for (int i = 0; i < 4; i++)
                if (Visible(points.Edge(i < 2, i % 2 == 0 ? 1 : -1), limit) == 1) return 1 / 3f;
            return 0;
        }

        [SerializeField] bool strict;
        public void MakeStrict() => strict = true;

        public bool Illuminates(Vector3 point, Collider receiver)
        {
            if (!spot.isActiveAndEnabled || spot.intensity <= 0) return false;
            return Visible(point, Mathf.Cos(spot.spotAngle * .5f * Mathf.Deg2Rad), receiver) == 1;
        }

        int Visible(Vector3 point, float limit, Collider receiver = null)
        {
            var ray = point - transform.position;
            float distance = ray.magnitude;
            if (distance > spot.range || Vector3.Dot(transform.forward, ray) < distance * limit)
                return 0;
            if (!Physics.Raycast(transform.position, ray, out var hit, distance, occluders,
                QueryTriggerInteraction.Ignore)) return 1;
            return hit.collider == receiver ? 1 : 0;
        }

        Vector3 PositionAt(Vector3 center, float phase) =>
            center + Vector3.right * (travelX * phase);

        Quaternion RotationAt(Quaternion center, float phase) =>
            Quaternion.AngleAxis(-phase * halfSweepAngle, Vector3.up) * center;

        static void DrawCone(Light lamp, Vector3 position, Quaternion rotation)
        {
            float angle = lamp.spotAngle * .5f * Mathf.Deg2Rad;
            var center = position + rotation * Vector3.forward * (lamp.range * Mathf.Cos(angle));
            float radius = lamp.range * Mathf.Sin(angle);
            var previous = center + rotation * Vector3.right * radius;
            for (int i = 1; i <= 48; i++)
            {
                float a = i * Mathf.PI / 24;
                var edge = center + rotation * new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * radius;
                Gizmos.DrawLine(previous, edge);
                if (i % 12 == 0) Gizmos.DrawLine(position, edge);
                previous = edge;
            }
            var ray = rotation * Vector3.forward;
            Gizmos.DrawRay(position, ray * lamp.range);
            if (ray.y >= 0) return;
            float distance = -position.y / ray.y;
            if (distance > 0 && distance <= lamp.range)
                Gizmos.DrawWireSphere(position + ray * distance, .25f);
        }

        void OnDrawGizmosSelected()
        {
            var lamp = GetComponent<Light>();
            Gizmos.color = lamp.color;
            DrawCone(lamp, transform.position, transform.rotation);
            if (!sweep) return;
            var center = Application.isPlaying && spot ? origin : transform.localPosition;
            var axis = Application.isPlaying && spot ? rest : transform.localRotation;
            var parent = transform.parent;
            Gizmos.color = Color.cyan;
            Vector3 first = default;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var end = PositionAt(center, sign);
                var rotation = RotationAt(axis, sign);
                if (parent)
                {
                    end = parent.TransformPoint(end);
                    rotation = parent.rotation * rotation;
                }
                if (sign < 0) first = end;
                else Gizmos.DrawLine(first, end);
                DrawCone(lamp, end, rotation);
            }
        }
    }
}
