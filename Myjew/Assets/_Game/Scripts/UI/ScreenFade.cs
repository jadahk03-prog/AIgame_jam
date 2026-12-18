using UnityEngine;
using UnityEngine.UI;

namespace LightEscape.UI
{
    [RequireComponent(typeof(Image))]
    public sealed class ScreenFade : MonoBehaviour
    {
        Image overlay;

        void Awake()
        {
            overlay = GetComponent<Image>();
            overlay.raycastTarget = false;
            SetOpacity(0);
        }

        public void SetOpacity(float alpha) =>
            overlay.color = new Color(1, 1, 1, Mathf.Clamp01(alpha));
    }
}
