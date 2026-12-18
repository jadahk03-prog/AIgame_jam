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
        [SerializeField] float seaStart = 318, seaEnd = 342, seaDensity = .026f;
        [SerializeField] float forestDensity = .045f;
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
            RenderSettings.fogDensity = Mathf.Lerp(density,seaDensity,sea);
            // 모퉁이를 돌면 역광 달빛도 같이 돌아 그림자가 계속 카메라 쪽으로 뻗는다.
            if (sun) sun.transform.rotation = Quaternion.Euler(0,LightEscape.CameraRig.CameraZone.CurrentYaw,0) *
                Quaternion.Lerp(initialAngle,Quaternion.Euler(20,180,0),weight);
        }

        void OnDisable()
        {
            RenderSettings.fogDensity = previous;
            if (sun) sun.transform.rotation = initialAngle;
        }
    }
}
