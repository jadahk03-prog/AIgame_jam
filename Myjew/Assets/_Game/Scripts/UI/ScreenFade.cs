using UnityEngine;
using UnityEngine.UI;

namespace LightEscape.UI
{
    [RequireComponent(typeof(Image))]
    public sealed class ScreenFade : MonoBehaviour
    {
        Image overlay;
        Color tint = Color.white;

        void Awake()
        {
            overlay = GetComponent<Image>();
            overlay.raycastTarget = false;
            SetOpacity(0);
        }

        // 잡힘은 하얀 번짐, 엔딩은 검은 암전.
        public void SetColor(Color color) => tint = color;

        public void SetOpacity(float alpha) =>
            overlay.color = new Color(tint.r, tint.g, tint.b, Mathf.Clamp01(alpha));
    }
}
