using System;
using UnityEngine;

namespace LightEscape.Core
{
    // 기존 에셋의 직렬화 순서를 유지하기 위해 새 종류는 끝에 추가한다.
    public enum VisualId
    {
        Player, Guard, Dog, Handler, Police, Citizen, PoliceCar, Crate, Woodpile,
        Wall, Fence, Tree, Rock, SnowDrift, Twig, Boat, PatrolBoat, Lighthouse,
        IceFloe, Building, Car, Dumpster, Lamp, SnowFloor, Backdrop, FrozenPuddle, MetalCan, Meat,
        LaundryCart, MirrorStand, Marker, Culvert, Watchtower, CellBlock, PrisonSkyline, Hillside,
        CuttableFence, BoltCutters, ForestBackdrop, HuntingCabin, Coast,
        SeaBackdrop, Pier, Quay, SeaSurface,
        BusStop, CityBackdrop, ClearedPath, Doorway, CityGround, CargoCrate, PhoneCitizen,
        Bench, Laundry, Helicopter, FireLadder, Rope, Stairway, Rooftop, ResidentWindow,
        Kiosk, Planter, Mailbox, Snowman, BikeRack,
        FactoryBackdrop
    }

    public sealed class VisualCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public VisualId id;
            public GameObject visualPrefab;
            public Vector3 offset;
            public Vector3 scale = Vector3.one;
            public Vector3 rotation;
        }

        [SerializeField] Entry[] entries = Array.Empty<Entry>();

        public Entry Find(VisualId id) => Array.Find(entries, entry => entry.id == id);
    }
}
