using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Detection
{
    // 사다리 옆 주민 창문. 불이 꺼져 있다가 → 희미하게 깜빡이며(곧 내다봄) → 환하게 켜지고 사람이 내다본다.
    // 켜진 동안 창문 옆의 밝은 띠(watch 영역) 안에 몸이 있으면 들킨다. 띠 아래에서 기다렸다가 꺼지면 지나간다.
    public sealed class ResidentWindow : MonoBehaviour, IDetector
    {
        [SerializeField] Vector2 watchX, watchY;      // 감시 영역(월드 x 범위, y 범위)
        [SerializeField] float dark = 3.2f, warn = .8f, lit = 2.2f, offset;
        [SerializeField] Light glow;
        [SerializeField] Renderer pane, band, face;
        [SerializeField] Color darkPane = new(.1f,.12f,.15f), litPane = new(1,.85f,.55f);
        float clock;
        Material paneMat, bandMat;

        public bool Watching { get; private set; }

        public void Configure(Vector2 xRange, Vector2 yRange, float delay, Light lamp, Renderer glass, Renderer zone, Renderer person)
        {
            watchX = xRange;
            watchY = yRange;
            offset = delay;
            glow = lamp;
            pane = glass;
            band = zone;
            face = person;
        }

        void Awake()
        {
            if (pane) paneMat = pane.material;
            if (band) bandMat = band.material;
        }

        void OnEnable()
        {
            ExposureMeter.Register(this);
            GameEvents.OnRespawn += Restart;
            clock = offset;
        }

        void OnDisable()
        {
            ExposureMeter.Unregister(this);
            GameEvents.OnRespawn -= Restart;
        }

        void OnDestroy()
        {
            if (paneMat) Destroy(paneMat);
            if (bandMat) Destroy(bandMat);
        }

        void Restart(PlayerController player) => clock = offset;

        void Update()
        {
            float cycle = dark + warn + lit;
            clock = (clock + Time.deltaTime) % cycle;
            bool warning = clock >= dark && clock < dark + warn;
            Watching = clock >= dark + warn;
            float level = Watching ? 1 : warning ? (Mathf.Repeat(clock * 6, 1) < .5f ? .35f : .1f) : 0;
            if (glow) glow.intensity = 6 * level;
            if (paneMat) paneMat.color = Color.Lerp(darkPane, litPane, level);
            if (band) band.enabled = Watching || warning;
            if (bandMat) bandMat.color = new Color(1,.85f,.5f,Watching ? .2f : .07f);
            if (face) face.enabled = Watching;
        }

        bool Inside(Vector3 p) => p.x >= watchX.x && p.x <= watchX.y && p.y >= watchY.x && p.y <= watchY.y;

        public float GetExposure(PlayerSamplePoints points)
        {
            if (!Watching || points.SnowProtected) return 0;
            int seen = (Inside(points.Head) ? 1 : 0) + (Inside(points.Chest) ? 1 : 0) + (Inside(points.Feet) ? 1 : 0);
            return seen / 3f;
        }
    }
}
