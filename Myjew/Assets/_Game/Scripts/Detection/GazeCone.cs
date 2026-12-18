using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Detection
{
    // 시민의 시선. 빛과 같은 규칙(표본 3점 + 엄폐물 Raycast)을 쓰지만 노출 게이지가 아니라 신고 게이지를 채운다.
    // 바닥에 반투명 노란 부채꼴로 보인다.
    public sealed class GazeCone : MonoBehaviour, IDetector
    {
        [SerializeField, Range(10, 120)] float angle = 70;
        [SerializeField, Min(.5f)] float distance = 6;
        [SerializeField] float eyeHeight = 1.6f;
        [SerializeField] Material floorMaterial;
        [SerializeField] Color calm = new(.95f, .81f, .45f, .16f), alarmed = new(.88f, .48f, .37f, .34f);
        int occluders;
        Mesh mesh;
        Color[] colors;
        float shown = -1;

        public float Angle => angle;
        public float Distance => distance;

        public void Configure(float viewAngle, float viewDistance, Material material)
        {
            angle = viewAngle;
            distance = viewDistance;
            floorMaterial = material;
        }

        void Awake()
        {
            occluders = 1 << GameLayers.Occluder;
            BuildFloor();
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }

        void BuildFloor()
        {
            if (!floorMaterial) return;
            var floor = new GameObject("Gaze Floor");
            floor.layer = GameLayers.Background;
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = Vector3.up * .04f;
            const int segments = 14;
            var points = new Vector3[segments + 2];
            var triangles = new int[segments * 3];
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-angle, angle, i / (float)segments) * .5f * Mathf.Deg2Rad;
                points[i + 1] = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * distance;
                if (i == segments) break;
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            mesh = new Mesh { name = "Gaze" };
            mesh.vertices = points;
            mesh.triangles = triangles;
            colors = new Color[points.Length];
            floor.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = floor.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = floorMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            SetAlarm(0);
        }

        // 신고 게이지가 찰수록 부채꼴이 붉어진다. 시선 끝으로 갈수록 흐려진다.
        public void SetAlarm(float level)
        {
            if (!mesh || Mathf.Abs(level - shown) < .02f) return;
            shown = level;
            var tint = Color.Lerp(calm, alarmed, level);
            colors[0] = tint;
            var edge = tint;
            edge.a *= .25f;
            for (int i = 1; i < colors.Length; i++) colors[i] = edge;
            mesh.colors = colors;
        }

        public float GetExposure(PlayerSamplePoints points)
        {
            if (points.SnowProtected) return 0;
            var eye = transform.position + Vector3.up * eyeHeight;
            var forward = transform.forward;
            forward.y = 0;
            return (Sees(eye, forward, points.Head) + Sees(eye, forward, points.Chest) +
                    Sees(eye, forward, points.Feet)) / 3f;
        }

        int Sees(Vector3 eye, Vector3 forward, Vector3 point)
        {
            var flat = point - eye;
            flat.y = 0;
            if (flat.magnitude > distance) return 0;
            if (flat.sqrMagnitude > .0001f && Vector3.Angle(forward, flat) > angle * .5f) return 0;
            return Physics.Linecast(eye, point, occluders, QueryTriggerInteraction.Ignore) ? 0 : 1;
        }
    }
}
