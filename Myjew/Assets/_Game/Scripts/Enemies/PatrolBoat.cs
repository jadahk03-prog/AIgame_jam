using LightEscape.Gimmicks;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 후반의 순찰정. 위치는 보급선의 x에 묶여 있어 체크포인트 되감기와 항상 맞는다.
    // keys: (보급선 x, 순찰정 x, 순찰정 z, 탐조등 켜짐 0/1)
    [DefaultExecutionOrder(-10)]
    public sealed class PatrolBoat : MonoBehaviour
    {
        [SerializeField] MovingBoat target;
        [SerializeField] Vector4[] keys = System.Array.Empty<Vector4>();
        [SerializeField] GameObject lamp;
        [SerializeField] Transform body;
        float water;

#if UNITY_EDITOR
        public void Configure(MovingBoat boat, Vector4[] route, GameObject light, Transform visual)
        {
            target = boat;
            keys = route;
            lamp = light;
            body = visual;
        }
#endif

        void Awake() => water = transform.position.y;

        void Update()
        {
            if (!target || keys.Length < 2) return;
            float bx = target.transform.position.x;
            bool visible = bx > keys[0].x && bx < keys[keys.Length - 1].x;
            if (body) body.gameObject.SetActive(visible);
            if (!visible)
            {
                if (lamp) lamp.SetActive(false);
                return;
            }
            int i = 1;
            while (i < keys.Length - 1 && bx > keys[i].x) i++;
            var a = keys[i - 1];
            var b = keys[i];
            float s = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a.x, b.x, bx));
            float t = Time.time;
            transform.SetPositionAndRotation(
                new Vector3(Mathf.Lerp(a.y, b.y, s), water + Mathf.Sin(t * 1.4f) * .08f, Mathf.Lerp(a.z, b.z, s)),
                Quaternion.Euler(Mathf.Sin(t * 1.1f) * 1.5f, 0, Mathf.Sin(t * .8f) * 1.2f));
            if (lamp) lamp.SetActive((s < .5f ? a.w : b.w) > .5f);
        }
    }
}
