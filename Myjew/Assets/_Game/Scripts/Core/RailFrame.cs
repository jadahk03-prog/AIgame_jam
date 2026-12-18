using System;
using UnityEngine;

namespace LightEscape.Core
{
    // 한 구간의 레일 좌표: s = 레일을 따라간 거리, depth = 화면 안쪽(카메라 반대쪽)으로의 거리.
    // 기본 레일(+X)에서 depth 방향은 +Z. 모퉁이를 돌아 레일이 바뀌어도 같은 규칙을 쓴다.
    [Serializable]
    public struct RailFrame
    {
        public Vector3 origin;
        public Vector3 rail;

        public RailFrame(Vector3 origin, Vector3 rail)
        {
            this.origin = origin;
            rail.y = 0;
            this.rail = rail.sqrMagnitude > 0 ? rail.normalized : Vector3.right;
        }

        public static Vector3 DepthOf(Vector3 rail) => Quaternion.Euler(0,-90,0) * rail;
        public Vector3 Depth => DepthOf(rail);
        public float S(Vector3 point) => Vector3.Dot(point - origin, rail);
        public float D(Vector3 point) => Vector3.Dot(point - origin, Depth);
        public Vector3 Point(float s, float depth) => origin + rail * s + Depth * depth;
    }
}
