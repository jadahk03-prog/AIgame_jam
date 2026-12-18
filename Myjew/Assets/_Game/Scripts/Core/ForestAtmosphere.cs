using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Core
{
    public sealed class ForestAtmosphere : MonoBehaviour
    {
        PlayerController player;
        float previous;
        Light sun;
        Quaternion initialAngle;
        [SerializeField] float seaStart = 368, seaEnd = 392, seaDensity = .026f;
        [SerializeField] float forestDensity = .045f;
        [SerializeField] float landStart = 520, landEnd = 548, landDensity = .012f;
        public void SetForestDensity(float value) => forestDensity = value;

        void OnEnable()
        {
            previous = RenderSettings.fogDensity;
            sun = RenderSettings.sun;
            if (sun) initialAngle = sun.transform.rotation;
            player = FindFirstObjectByType<PlayerController>();
        }

        void LateUpdate()
        {
            if (!player) return;
            float x = player.transform.position.x;
            float weight = Mathf.InverseLerp(166,174,x);
            float density = Mathf.SmoothStep(previous,forestDensity,weight);
            // 바다로 나가면 안개를 조금 걷어 뒤쪽 등대와 멀어지는 섬이 보이게 한다.
            float sea = Mathf.SmoothStep(0,1,Mathf.InverseLerp(seaStart,seaEnd,x));
            // 본토 부두를 지나면 새 맵의 나무와 언덕이 보이게 안개를 걷는다.
            float land = Mathf.SmoothStep(0,1,Mathf.InverseLerp(landStart,landEnd,x));
            RenderSettings.fogDensity = Mathf.Lerp(Mathf.Lerp(density,seaDensity,sea),landDensity,land);
            if (sun) sun.transform.rotation = Quaternion.Lerp(initialAngle,Quaternion.Euler(20,180,0),weight);
        }

        void OnDisable()
        {
            RenderSettings.fogDensity = previous;
            if (sun) sun.transform.rotation = initialAngle;
        }
    }
}
