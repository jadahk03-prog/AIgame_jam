using UnityEngine;

namespace LightEscape.Core
{
    [DisallowMultipleComponent]
    public sealed class VisualSlot : MonoBehaviour
    {
        [SerializeField] VisualId id;
        public VisualId Id => id;
        public Transform Visual => transform.Find("Visual");

        void Awake() => ApplyRootLayer();

        void ApplyRootLayer()
        {
            switch (id)
            {
                case VisualId.Player: gameObject.layer = GameLayers.Player; break;
                case VisualId.Crate:
                case VisualId.Woodpile:
                case VisualId.LaundryCart:
                case VisualId.MirrorStand:
                case VisualId.Culvert:
                case VisualId.Tree:
                case VisualId.Boat:
                case VisualId.IceFloe:
                case VisualId.Car:
                case VisualId.PoliceCar:
                case VisualId.Dumpster:
                case VisualId.Doorway:
                case VisualId.CargoCrate:
                case VisualId.Bench:
                case VisualId.Laundry:
                case VisualId.Rooftop:   // 옥상 건물: 헬기·경찰 빛이 건물 벽을 뚫지 못하게
                case VisualId.Wall: gameObject.layer = GameLayers.Occluder; break;
                case VisualId.Rock:
                case VisualId.ClearedPath:
                case VisualId.FrozenPuddle: gameObject.layer = GameLayers.NoFootprint; break;
                case VisualId.Backdrop: gameObject.layer = GameLayers.Background; break;
            }
        }

#if UNITY_EDITOR
        public void Configure(VisualId value) => id = value;

        public void Refresh(VisualCatalog catalog, System.Action<VisualSlot, Transform> fallback)
        {
            ApplyRootLayer();
            var entry = catalog.Find(id);
            var visual = Visual;
            if (!visual)
            {
                visual = new GameObject("Visual").transform;
                visual.SetParent(transform, false);
            }
            while (visual.childCount > 0)
                DestroyImmediate(visual.GetChild(0).gameObject);

            if (entry == null || !entry.visualPrefab)
                fallback(this, visual);
            else
            {
                // 원본 프리팹을 건드리지 않고 복사본의 물리와 입력을 제거한다.
                var source = entry.visualPrefab;
                if (source.TryGetComponent<VisualSlot>(out var sourceSlot) && sourceSlot.Visual)
                    source = sourceSlot.Visual.gameObject;
                var model = Instantiate(source, visual, false);
                model.name = entry.visualPrefab.name;
                model.transform.localPosition = entry.offset;
                model.transform.localRotation = Quaternion.Euler(entry.rotation);
                model.transform.localScale = Vector3.Scale(model.transform.localScale, entry.scale);
                var scripts = model.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = scripts.Length - 1; i >= 0; --i)
                    if (scripts[i]) DestroyImmediate(scripts[i]);
                foreach (var joint in model.GetComponentsInChildren<Joint>(true)) DestroyImmediate(joint);
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) DestroyImmediate(collider);
                foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(body);
                foreach (var joint in model.GetComponentsInChildren<Joint2D>(true)) DestroyImmediate(joint);
                foreach (var collider in model.GetComponentsInChildren<Collider2D>(true)) DestroyImmediate(collider);
                foreach (var body in model.GetComponentsInChildren<Rigidbody2D>(true)) DestroyImmediate(body);
                foreach (var camera in model.GetComponentsInChildren<Camera>(true)) camera.enabled = false;
                foreach (var listener in model.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
                foreach (var animator in model.GetComponentsInChildren<Animator>(true))
                    animator.applyRootMotion = false;
                model.SetActive(true);
                AttachMotion(visual);
            }
            foreach (var child in visual.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = gameObject.layer;
        }

        // 움직이는 동작이 든 적 모델은 실제 속도에 맞춰 걷고 뛰게 한다.
        void AttachMotion(Transform visual)
        {
            // 시민은 경찰 모델을 빌려 쓰지만 걷기만 한다(손전등·붙잡기 없음).
            if (id == VisualId.Citizen || id == VisualId.PhoneCitizen)
            {
                if (!GetComponent<LightEscape.Gimmicks.ModelWalk>()) gameObject.AddComponent<LightEscape.Gimmicks.ModelWalk>();
                return;
            }
            if (id != VisualId.Guard && id != VisualId.Dog && id != VisualId.Handler && id != VisualId.Police) return;
            var animator = visual.GetComponentInChildren<Animator>(true);
            if (!animator || !animator.runtimeAnimatorController) return;
            if (!GetComponent<LightEscape.Enemies.EnemyMotion>()) gameObject.AddComponent<LightEscape.Enemies.EnemyMotion>();
            if (id != VisualId.Dog) return;
            // PatrolDog가 돌리는 머리 기준점. EnemyMotion이 이 방향을 모델의 목으로 옮긴다.
            var head = new GameObject("DogHead").transform;
            head.SetParent(visual,false);
            head.localPosition = new Vector3(0,1,.58f);
        }
#endif
    }
}
