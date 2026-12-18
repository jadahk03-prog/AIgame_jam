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
            RenderSettings.fogDensity = Mathf.SmoothStep(previous,.045f,weight);
            if (sun) sun.transform.rotation = Quaternion.Lerp(initialAngle,Quaternion.Euler(20,180,0),weight);
        }

        void OnDisable()
        {
            RenderSettings.fogDensity = previous;
            if (sun) sun.transform.rotation = initialAngle;
        }
    }
}
