using System;
using LightEscape.Gimmicks;
using LightEscape.Player;
using UnityEngine;

namespace LightEscape.Enemies
{
    // 도시: 시민 신고와 "같은 곳에 연달아 숨기" 기록.
    public static class CityAlarm
    {
        public static event Action<Vector3> Reported;
        public static void Report(Vector3 point) => Reported?.Invoke(point);

        public static HideSpot LastSpot { get; private set; }
        public static int Repeats { get; private set; }
        static bool hiding;
        static int frame = -1;

        // 경찰이 매 프레임 부른다(한 프레임에 한 번만 갱신).
        public static void Track(PlayerController player)
        {
            if (frame == Time.frameCount || !player) return;
            frame = Time.frameCount;
            bool now = player.State == PlayerState.Hide;
            if (now && !hiding)
            {
                var spot = player.Zone<HideSpot>();
                if (spot && spot == LastSpot) Repeats++;
                else
                {
                    LastSpot = spot;
                    Repeats = spot ? 1 : 0;
                }
            }
            hiding = now;
        }

        public static void Clear()
        {
            LastSpot = null;
            Repeats = 0;
            hiding = false;
        }
    }
}
