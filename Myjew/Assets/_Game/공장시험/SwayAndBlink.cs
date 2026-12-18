using UnityEngine;

namespace LightEscape.Gimmicks
{
    /// <summary>매달린 전등의 흔들림과 신호등의 깜빡임.</summary>
    public sealed class SwayAndBlink : MonoBehaviour
    {
        [SerializeField] float sway = 3, swaySeconds = 4, blinkSeconds, blinkOffset;
        [SerializeField] GameObject lit;
        public void Configure(float angle, float seconds, float blink, GameObject target, float offset = 0)
        {
            sway = angle;
            swaySeconds = seconds;
            blinkSeconds = blink;
            lit = target;
            blinkOffset = offset;
        }

        void Update()
        {
            if (sway > 0) transform.localRotation = Quaternion.Euler(0,0,Mathf.Sin(Time.time * Mathf.PI * 2 / swaySeconds) * sway);
            if (blinkSeconds > 0 && lit) lit.SetActive(Mathf.Repeat(Time.time + blinkOffset,blinkSeconds) < blinkSeconds * .55f);
        }
    }
}
