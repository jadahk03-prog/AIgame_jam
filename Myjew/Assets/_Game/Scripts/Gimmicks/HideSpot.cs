using UnityEngine;
using LightEscape.Core;
using LightEscape.Detection;

namespace LightEscape.Gimmicks
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class HideSpot : MonoBehaviour
    {
        Transform visual;
        [SerializeField] float sway = 3;

        void Awake()
        {
            var slot = GetComponent<VisualSlot>();
            visual = slot.Visual;
            enabled = slot.Id == VisualId.Tree;
        }

        void Update()
        {
            float angle = NoiseSystem.WindScale < 1 ? sway * (1 + .25f*Mathf.Sin(Time.time*6)) : 0;
            visual.localRotation = Quaternion.Slerp(visual.localRotation,
                Quaternion.Euler(0,0,angle),Time.deltaTime*5);
        }
    }
}
