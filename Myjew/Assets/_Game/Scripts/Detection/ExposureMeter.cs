using System.Collections.Generic;
using LightEscape.Core;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Detection
{
    [RequireComponent(typeof(PlayerController), typeof(PlayerSamplePoints))]
    public sealed class ExposureMeter : MonoBehaviour
    {
        static readonly HashSet<IDetector> detectors = new();
        public static void Register(IDetector detector) => detectors.Add(detector);
        public static void Unregister(IDetector detector) => detectors.Remove(detector);

        [SerializeField, Min(.01f)] float fullExposureSeconds = .42f;
        [SerializeField, Min(0)] float decayPerSecond = .3f;
        public float Value { get; private set; }
        public bool IsExposed { get; private set; }
        PlayerController player;
        PlayerSamplePoints points;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            points = GetComponent<PlayerSamplePoints>();
        }

        public void Clear()
        {
            Value = 0;
            IsExposed = false;
        }

        // 움직이는 보트 위 체크포인트처럼 재시작 위치의 빛을 고를 수 없을 때만 쓴다.
        float graceUntil;
        public void Grace(float seconds) => graceUntil = Time.time + seconds;

        void LateUpdate()
        {
            if (player.SnowProtected)
            {
                Clear();
                return;
            }
            if (player.State == PlayerState.Dead || Value >= 1) return;
            float amount = 0;
            if (player.State != PlayerState.Underwater && Time.time >= graceUntil)
                foreach (var detector in detectors) amount += detector.GetExposure(points);

            IsExposed = amount > 0;
            float rate = IsExposed ? amount / fullExposureSeconds : -decayPerSecond;
            Value = Mathf.Clamp01(Value + rate * Time.deltaTime);
            if (Value >= 1) GameEvents.Catch(player);
        }
    }
}
