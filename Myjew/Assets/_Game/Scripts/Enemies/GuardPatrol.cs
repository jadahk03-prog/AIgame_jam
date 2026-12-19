using LightEscape.Detection;
using UnityEngine;

namespace LightEscape.Enemies
{
    public sealed class GuardPatrol : MonoBehaviour
    {
        [SerializeField] float distance = 12, speed = 2.1f, pause = 1.5f;
        [SerializeField] float investigation = 1.3f, ahead = 4;
        [SerializeField] SearchLight flashlight;
        float start, waiting, heardUntil, heardX;
        int direction = -1;
        public bool Listening => Time.time < heardUntil;

        public void Configure(SearchLight lamp) => flashlight = lamp;
        void Awake() => start = transform.position.x - distance;
        void OnEnable() => NoiseSystem.Heard += Hear;
        void OnDisable() => NoiseSystem.Heard -= Hear;

        void Hear(Vector3 point, float radius)
        {
            if (Mathf.Abs(point.x - transform.position.x) > radius) return;
            heardX = point.x;
            heardUntil = Time.time + investigation;
        }

        void Update()
        {
            var p = transform.position;
            bool listening = Listening;
            if (!listening)
            {
                if (waiting > 0)
                {
                    waiting -= Time.deltaTime;
                    if (waiting <= 0) direction *= -1;
                }
                else
                {
                    float end = direction > 0 ? start + distance : start;
                    p.x = Mathf.MoveTowards(p.x,end,speed * Time.deltaTime);
                    if (p.x == end) waiting = pause;
                    transform.position = p;
                }
            }
            float target = listening ? heardX : p.x + direction * ahead;
            transform.forward = Vector3.right * Mathf.Sign(target-p.x);
            // 손전등의 가시 광원은 손 위치에, 조사 판정은 뒤쪽 저각 레인에 둔다.
            flashlight.transform.position = new Vector3(p.x,8,26);
            flashlight.transform.forward = new Vector3(target,.8f,0) - flashlight.transform.position;
        }
    }
}
