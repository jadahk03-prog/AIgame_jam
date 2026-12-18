using UnityEngine;

namespace LightEscape.Gimmicks
{
    // 떠다니는 얼음. 위치는 보트 운항 시간으로 정해져 체크포인트 되감기와 항상 맞는다.
    // 뒤쪽의 큰 얼음은 Occluder(빛 가림), 앞쪽의 작은 얼음은 선체를 긁으며 매달린 플레이어를 민다.
    [DefaultExecutionOrder(-15)]
    public sealed class IceFloe : MonoBehaviour
    {
        [SerializeField] MovingBoat boat;
        [SerializeField] float drift = -.3f, halfWidth = .8f;
        [SerializeField] bool scrapesHull;
        Vector3 start;

        public bool ScrapesHull => scrapesHull;
        public float HalfWidth => halfWidth;

#if UNITY_EDITOR
        public void Configure(MovingBoat owner, float driftSpeed, float half, bool scrape)
        {
            boat = owner;
            drift = driftSpeed;
            halfWidth = half;
            scrapesHull = scrape;
        }
#endif

        void Awake() => start = transform.position;

        void Update()
        {
            float t = boat ? boat.Elapsed : 0;
            transform.position = start + Vector3.right * (drift * t) +
                Vector3.up * (Mathf.Sin(Time.time * 1.3f + start.x) * .04f);
        }
    }
}
