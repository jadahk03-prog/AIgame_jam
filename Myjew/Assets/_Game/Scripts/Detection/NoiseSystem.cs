using System;
using UnityEngine;

namespace LightEscape.Detection
{
    public static class NoiseSystem
    {
        public static event Action<Vector3,float> Heard;
        public static float WindScale { get; internal set; } = 1;

        public static void Emit(Vector3 point, float radius)
        {
            Heard?.Invoke(point, radius * WindScale);
        }
    }
}
