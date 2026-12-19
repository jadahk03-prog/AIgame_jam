using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 시민·군중이 경찰 모델을 겉모습으로 쓸 때: 실제로 움직인 속도만 Animator "Speed"로 넘겨 걷게 한다.
    // 경찰 기능(손전등, 붙잡기, 수색 동작)은 없다.
    public sealed class ModelWalk : MonoBehaviour
    {
        static readonly int Speed = Animator.StringToHash("Speed");
        Animator animator;
        Vector3 last;
        float smooth;
        bool hasSpeed;

        void Start()
        {
            animator = GetComponentInChildren<Animator>(true);
            if (!animator) { enabled = false; return; }
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (var p in animator.parameters)
                if (p.nameHash == Speed && p.type == AnimatorControllerParameterType.Float) hasSpeed = true;
            if (!hasSpeed) { enabled = false; return; }
            last = transform.position;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            var p = transform.position;
            float moved = new Vector2(p.x - last.x, p.z - last.z).magnitude;
            last = p;
            // 군중이 화면 끝에서 반대편으로 옮겨지는 순간은 걸음으로 치지 않는다.
            float speed = moved / dt > 15 ? 0 : moved / dt;
            smooth = Mathf.Lerp(smooth, speed, 1 - Mathf.Exp(-dt * 8));
            animator.SetFloat(Speed, smooth);
        }
    }
}
