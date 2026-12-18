using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Detection
{
    [RequireComponent(typeof(PlayerController))]
    public sealed class FootprintTrail : MonoBehaviour
    {
        [SerializeField] float lifetime = 20, spacing = .55f;
        [SerializeField] Material material;
        struct Print
        {
            public Transform mark;
            public float expires;
            public int run, index;
        }

        readonly List<Print> prints = new();
        readonly Stack<Transform> pool = new();
        CharacterController motor;
        PlayerController player;
        Transform container;
        int run, index;
        bool gap;
        Vector3 last;

        public void Configure(Material value) => material = value;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            motor = GetComponent<CharacterController>();
            last = transform.position;
            container = new GameObject("Footprints").transform;
        }

        void OnDestroy()
        {
            if (container) Destroy(container.gameObject);
        }

        void Recycle()
        {
            var mark = prints[0].mark;
            prints.RemoveAt(0);
            mark.gameObject.SetActive(false);
            pool.Push(mark);
        }

        void LateUpdate()
        {
            var p = transform.position;
            bool dead = player.State == PlayerState.Dead;
            while (prints.Count > 0 && (dead || prints[0].expires <= Time.time)) Recycle();
            if (dead || player.Boat || !motor.isGrounded || player.State == PlayerState.Buried ||
                player.State == PlayerState.Climb || player.State == PlayerState.Rope ||
                Physics.CheckSphere(p + Vector3.up * .06f,.1f,1 << GameLayers.NoFootprint,
                    QueryTriggerInteraction.Collide))
            {
                gap = true;
                last = p;
                return;
            }
            if (Flat(p - last) < spacing) return;
            if (gap) run++;
            gap = false;
            last = p;
            if (pool.Count == 0)
            {
                var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                var collider = dot.GetComponent<Collider>();
                collider.enabled = false;
                Destroy(collider);
                dot.transform.SetParent(container,false);
                dot.transform.localScale = new Vector3(.22f,.018f,.19f);
                var renderer = dot.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                pool.Push(dot.transform);
            }
            var mark = pool.Pop();
            var ground = p + RailFrame.DepthOf(player.RailDirection) * (index % 2 == 0 ? .09f : -.09f);
            mark.rotation = Quaternion.identity;
            if (Physics.Raycast(ground + Vector3.up*.25f, Vector3.down, out var hit,.6f,
                    Physics.DefaultRaycastLayers & ~(1 << GameLayers.Player),QueryTriggerInteraction.Ignore))
            {
                ground = hit.point;
                mark.rotation = Quaternion.FromToRotation(Vector3.up,hit.normal);
            }
            mark.position = ground + mark.up * .018f;
            mark.gameObject.SetActive(true);
            prints.Add(new Print { mark = mark, expires = Time.time + lifetime, run = run, index = ++index });
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        // 경찰용: near 주변(radius)에서 after 이후에 찍힌 가장 새 발자국.
        public bool Newest(Vector3 near, float radius, float after, out Vector3 point, out float stamp)
        {
            for (int i = prints.Count - 1; i >= 0; i--)
            {
                var print = prints[i];
                float made = print.expires - lifetime;
                if (made <= after) break;
                if (Flat(print.mark.position - near) > radius) continue;
                point = print.mark.position;
                stamp = made;
                return true;
            }
            point = default;
            stamp = after;
            return false;
        }

        public bool Next(float x, ref int segment, ref int cursor, out Vector3 target)
        {
            target = default;
            foreach (var print in prints)
            {
                if (print.index <= cursor || print.expires <= Time.time) continue;
                if (segment >= 0 && print.run != segment) continue;
                if (Mathf.Abs(print.mark.position.x - x) > (segment < 0 ? 1.4f : spacing * 1.6f)) continue;
                segment = print.run;
                cursor = print.index;
                target = new Vector3(print.mark.position.x,0,0);
                return true;
            }
            return false;
        }
    }
}
