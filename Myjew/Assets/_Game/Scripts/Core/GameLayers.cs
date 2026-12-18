using UnityEngine;

namespace LightEscape.Core
{
    public static class GameLayers
    {
        // TagManager 변경 직후 에디터가 이름을 아직 읽지 못하는 경우에만 지정 슬롯 사용.
        public static int Player => Resolve("Player", 8);
        public static int Occluder => Resolve("Occluder", 9);
        public static int Background => Resolve("Background", 10);
        public static int NoFootprint => Resolve("NoFootprint", 11);

        static int Resolve(string name, int slot)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer >= 0) return layer;
            if (string.IsNullOrEmpty(LayerMask.LayerToName(slot))) return slot;
            throw new System.InvalidOperationException($"Missing layer {name}, slot {slot} is occupied.");
        }
    }
}
