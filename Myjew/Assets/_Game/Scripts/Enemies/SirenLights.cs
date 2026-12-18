using UnityEngine;

namespace LightEscape.Enemies
{
    // 순찰차 경광등: 빨강/파랑 Point Light가 번갈아 켜진다(장식, 감지 없음).
    public sealed class SirenLights : MonoBehaviour
    {
        [SerializeField] Light red, blue;
        [SerializeField] Renderer redLens, blueLens;
        [SerializeField] float interval = .32f, brightness = 9;

        public void Configure(Light redLight, Light blueLight, Renderer redGlass, Renderer blueGlass)
        {
            red = redLight;
            blue = blueLight;
            redLens = redGlass;
            blueLens = blueGlass;
        }

        void Update()
        {
            bool first = Mathf.Repeat(Time.time, interval * 2) < interval;
            if (red) red.intensity = first ? brightness : 0;
            if (blue) blue.intensity = first ? 0 : brightness;
            if (redLens) redLens.enabled = first;
            if (blueLens) blueLens.enabled = !first;
        }
    }
}
