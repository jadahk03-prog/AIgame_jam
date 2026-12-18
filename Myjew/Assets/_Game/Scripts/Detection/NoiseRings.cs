using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Detection
{
    public sealed class NoiseRings : MonoBehaviour
    {
        [SerializeField] float lifetime = .85f;
        [SerializeField] Material ringMaterial;
        readonly LineRenderer[] rings = new LineRenderer[18];
        readonly float[] starts = new float[18], radii = new float[18];
        int next;

        public void Configure(Material material) => ringMaterial = material;

        void Awake()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                var ring = new GameObject("Ripple").AddComponent<LineRenderer>();
                rings[i] = ring;
                ring.transform.SetParent(transform, false);
                ring.sharedMaterial = ringMaterial;
                ring.useWorldSpace = false;
                ring.shadowCastingMode = ShadowCastingMode.Off;
                ring.loop = true;
                ring.positionCount = 48;
                for (int j = 0; j < 48; j++)
                {
                    float a = j * Mathf.PI / 24;
                    ring.SetPosition(j, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)));
                }
                ring.enabled = false;
            }
        }

        void OnEnable() => NoiseSystem.Heard += Show;
        void OnDisable() => NoiseSystem.Heard -= Show;

        void Show(Vector3 point, float radius)
        {
            for (int i = 0; i < 3; i++)
            {
                starts[next] = Time.time + i * .095f;
                radii[next] = radius;
                rings[next].transform.position = point + Vector3.up * .06f;
                next = (next + 1) % rings.Length;
            }
        }

        void Update()
        {
            for (int i = 0; i < rings.Length; i++)
            {
                if (radii[i] <= 0) continue;
                var ring = rings[i];
                float t = (Time.time - starts[i]) / lifetime;
                ring.enabled = t >= 0 && t < 1;
                if (t >= 1) radii[i] = 0;
                if (!ring.enabled) continue;
                ring.transform.localScale = Vector3.one * Mathf.Max(.05f, radii[i] * t);
                ring.widthMultiplier = .055f;
                ring.startColor = ring.endColor = new Color(.95f,.9f,.76f,.8f * (1-t));
            }
        }
    }
}
