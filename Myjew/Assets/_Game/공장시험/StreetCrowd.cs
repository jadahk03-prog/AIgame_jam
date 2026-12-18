using UnityEngine;

namespace LightEscape.Gimmicks
{
    /// <summary>옥상 아래 길을 오가는 사람들. 보이기만 하고 캐릭터를 잡지는 않는다. 자식 하나가 한 사람이다.</summary>
    public sealed class StreetCrowd : MonoBehaviour
    {
        [System.Serializable]
        public struct Walker
        {
            public Transform body, left, right;
            public float speed, phase;
        }
        [SerializeField] Walker[] people = {};
        [SerializeField] float minX = -25, maxX = 145;
        public void Configure(Walker[] all, float from, float to)
        {
            people = all;
            minX = from;
            maxX = to;
        }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time, span = maxX - minX;
            foreach (var p in people)
            {
                if (p.speed == 0)
                {
                    // 서 있는 사람은 천천히 둘러본다.
                    p.body.localRotation = Quaternion.Euler(0,180 + Mathf.Sin(now * .5f + p.phase) * 70,0);
                    continue;
                }
                var at = p.body.localPosition;
                at.x += p.speed * dt;
                if (at.x > maxX) at.x -= span;
                else if (at.x < minX) at.x += span;
                at.y = Mathf.Abs(Mathf.Sin(now * Mathf.Abs(p.speed) * 3.2f + p.phase)) * .04f;
                p.body.localPosition = at;
                float swing = Mathf.Sin(now * Mathf.Abs(p.speed) * 3.2f + p.phase) * 28;
                p.left.localRotation = Quaternion.Euler(swing,0,0);
                p.right.localRotation = Quaternion.Euler(-swing,0,0);
            }
        }
    }
}
