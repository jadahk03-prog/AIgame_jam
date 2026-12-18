using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Gimmicks
{
    // 스포트라이트 중심이 수면에 닿는 곳에 길쭉한 빛 띠를 눕혀 그린다 (판정과 무관한 표시).
    [RequireComponent(typeof(Light))]
    public sealed class BeamFootprint : MonoBehaviour
    {
        [SerializeField] float floor;
        [SerializeField] Material material;
        [SerializeField] Color tint = new(1, .9f, .65f, .28f);
        Light spot;
        LineRenderer band;

#if UNITY_EDITOR
        public void Configure(float surface, Material mat)
        {
            floor = surface;
            material = mat;
        }
#endif

        void Awake()
        {
            spot = GetComponent<Light>();
            band = new GameObject(name + " Footprint").AddComponent<LineRenderer>();
            band.transform.rotation = Quaternion.Euler(90, 0, 0);
            band.alignment = LineAlignment.TransformZ;
            band.useWorldSpace = true;
            band.positionCount = 3;
            band.sharedMaterial = material;
            band.shadowCastingMode = ShadowCastingMode.Off;
            band.receiveShadows = false;
            band.widthCurve = new AnimationCurve(new Keyframe(0, .25f), new Keyframe(.5f, 1), new Keyframe(1, .25f));
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(tint, 0), new GradientColorKey(tint, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(tint.a, .5f), new GradientAlphaKey(0, 1) });
            band.colorGradient = gradient;
            band.enabled = false;
        }

        void LateUpdate()
        {
            var dir = transform.forward;
            var p = transform.position;
            bool on = spot.isActiveAndEnabled && spot.intensity > 0 && dir.y < -.01f;
            float t = on ? (floor + .03f - p.y) / dir.y : 0;
            band.enabled = on && t > 0 && t < spot.range;
            if (!band.enabled) return;
            var hit = p + dir * t;
            var flat = new Vector3(dir.x, 0, dir.z).normalized;
            float width = 2 * t * Mathf.Tan(spot.spotAngle * .5f * Mathf.Deg2Rad);
            float length = Mathf.Min(30, width / Mathf.Max(.2f, -dir.y));
            band.widthMultiplier = width * .8f;
            band.SetPosition(0, hit - flat * (length * .5f));
            band.SetPosition(1, hit);
            band.SetPosition(2, hit + flat * (length * .5f));
        }

        void OnDisable()
        {
            if (band) band.enabled = false;
        }

        void OnDestroy()
        {
            if (band) Destroy(band.gameObject);
        }
    }
}
