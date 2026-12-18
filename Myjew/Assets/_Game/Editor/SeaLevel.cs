using LightEscape.CameraRig;
using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Gimmicks;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace LightEscape.Editor
{
    // 단계 6: 바다. 섬 해변(x 366~380) → 부두 → 보급선 옆면 매달리기 → 본토 항구(x 511.6~).
    internal static partial class LevelBuilder
    {
        const float Water = -4.8f;          // 수면 높이
        // 모터 미니보트: 길이 6.4, 폭 2.2. 출발 시 선미가 부두 끝(388.4) 바로 옆, 도착 시 선수가 본토 부두 앞(511.5).
        const float BoatStart = 391.7f, BoatEnd = 508.3f;
        const float HullZ = 1.45f;          // 선체 앞면 z = .35 (플레이어 레인 바로 뒤)
        const float LadderX = .6f;          // 사다리 위치 (선체 중심 기준)
        const float LighthouseX = 436;
        const float QuayStart = 511.6f;

        static void BuildSea()
        {
            // 섬 쪽 나무 부두. 해변과 같은 높이로 이어지고 끝에서 물로 떨어지면 보트에 매달린다.
            var pier = new GameObject("Island Pier");
            var deck = pier.AddComponent<BoxCollider>();
            deck.center = new Vector3(0,-.2f,0);
            deck.size = new Vector3(8.4f,.4f,2.4f);
            AttachVisual(pier,VisualId.Pier);
            SavePrefab(pier,new(384.2f,-4,0));
            CreateCheckpoint("Sea Save 379",new(379,-3.97f,0));

            Decoration("Sea Surface",VisualId.SeaSurface,new(470,Water,0));
            Decoration("Backdrop_Sea",VisualId.SeaBackdrop,new(0,Water,0));
            Decoration("Lighthouse",VisualId.Lighthouse,new(LighthouseX,Water,32));

            var boat = BuildSupplyBoat();
            BuildLighthouseLamp();
            BuildIce(boat);
            BuildPatrolBoat(boat);
            BuildHarbor();

            var water = new GameObject("Cold Water");
            var volume = water.AddComponent<BoxCollider>();
            volume.isTrigger = true;
            volume.size = new Vector3(QuayStart - 380,4.2f,8);
            var body = water.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            water.AddComponent<ColdWater>();
            SavePrefab(water,new((380 + QuayStart) / 2,Water - 3.5f,0));

            var rig = Object.FindFirstObjectByType<CinemachineFollow>();
            if (rig && !rig.GetComponent<CameraDip>()) rig.gameObject.AddComponent<CameraDip>();
            ValidateSea(boat);
        }

        static MovingBoat BuildSupplyBoat()
        {
            var root = new GameObject("Supply Boat");
            void Part(Vector3 center, Vector3 size, bool trigger = false)
            {
                var box = root.AddComponent<BoxCollider>();
                box.center = center;
                box.size = size;
                box.isTrigger = trigger;
            }
            // 루트 = 수면 높이의 선체 중심. 갑판 위에는 아무것도 없다 (뱃전 수면 +.4).
            // 매달린 머리·가슴은 항상 뱃전 위로 나오므로 빛을 피하려면 사다리를 타고 잠수해야 한다.
            Part(new(0,-.1f,0),new(6.4f,1,2.2f));
            // 카메라 쪽 옆면의 매달리기 영역 (플레이어 레인 z=0). 어디에 닿아도 사다리로 붙는다.
            Part(new(0,-.45f,-HullZ),new(7,2.9f,.8f),true);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var boat = root.AddComponent<MovingBoat>();
            boat.Configure(new[] { new Vector3(BoatStart,Water,HullZ), new Vector3(BoatEnd,Water,HullZ) },
                new[] { 15f, 46f }, new Vector3(QuayStart + .9f,-3.97f,0));
            AttachVisual(root,VisualId.Boat);
            SavePrefab(root,new(BoatStart,Water,HullZ));
            return boat;
        }

        static void BuildLighthouseLamp()
        {
            // 뒤쪽 바위곶의 등대. 위에서 내리꽂지 않고 약 19도로 카메라 쪽을 향해 좌우로 왕복한다.
            var lamp = new GameObject("Lighthouse Lamp").AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.transform.rotation = Quaternion.Euler(19,180,0);
            lamp.range = 75;
            lamp.spotAngle = 24;
            lamp.innerSpotAngle = 21;
            lamp.color = MaterialFactory.Tint("FFE7A6");
            lamp.intensity = 2600;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowBias = .03f;
            lamp.shadowNormalBias = .1f;
            var detector = lamp.gameObject.AddComponent<SearchLight>();
            detector.ConfigureTower(Beam(lamp,5),30,6);
            detector.SetFloor(Water);
            lamp.gameObject.AddComponent<BeamFootprint>().Configure(Water,MaterialFactory.Get("Ripple"));
            SavePrefab(lamp.gameObject,new(LighthouseX,Water + 11,30));
        }

        static void BuildIce(MovingBoat boat)
        {
            // 앞쪽에서 보트에 걸리는 작은 얼음은 없앴다 (사용자 요청).
            // 뒤쪽 멀리 떠 있는 큰 얼음만 남겨 등대·순찰정 빛에 움직이는 그림자를 만든다.
            foreach (float x in new[] {427.7f,450.1f})
                Floe("Iceberg " + Mathf.RoundToInt(x),boat,new(x,Water,6.5f),new(3.6f,4.7f,2.6f),-.2f,false);
        }

        static void Floe(string name, MovingBoat boat, Vector3 position, Vector3 size, float drift, bool scrape)
        {
            var root = new GameObject(name);
            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * (size.y * .5f - .5f);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            root.AddComponent<IceFloe>().Configure(boat,drift,size.x * .5f,scrape);
            AttachVisual(root,VisualId.IceFloe);
            SavePrefab(root,position);
        }

        static void BuildPatrolBoat(MovingBoat boat)
        {
            var root = new GameObject("Patrol Boat");
            AttachVisual(root,VisualId.PatrolBoat);
            var lamp = new GameObject("Patrol Searchlight").AddComponent<Light>();
            lamp.transform.SetParent(root.transform,false);
            lamp.transform.localPosition = new Vector3(0,3.2f,-1.4f);
            lamp.transform.localRotation = Quaternion.Euler(8,180,0);
            lamp.type = LightType.Spot;
            lamp.range = 40;
            lamp.spotAngle = 22;
            lamp.innerSpotAngle = 19;
            lamp.color = MaterialFactory.Tint("FFE7A6");
            lamp.intensity = 900;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowBias = .03f;
            lamp.shadowNormalBias = .1f;
            var detector = lamp.gameObject.AddComponent<SearchLight>();
            detector.ConfigureTower(Beam(lamp,2.5f),35,7,4);
            detector.SetFloor(Water);
            lamp.gameObject.AddComponent<BeamFootprint>().Configure(Water,MaterialFactory.Get("Ripple"));
            lamp.gameObject.SetActive(false);
            var patrol = root.AddComponent<PatrolBoat>();
            // (보급선 x, 순찰정 x, 순찰정 z, 탐조등)
            patrol.Configure(boat,new[]
            {
                new Vector4(420,512,18,0), new Vector4(426,506,18,1), new Vector4(444,468,16,1),
                new Vector4(462,472,15,1), new Vector4(480,482,16,1), new Vector4(492,490,30,0),
                new Vector4(508,494,50,0)
            },lamp.gameObject,root.GetComponent<VisualSlot>().Visual);
            SavePrefab(root,new(512,Water,18));
        }

        static void BuildHarbor()
        {
            // 본토 부두: 윗면 -4, 보트가 선수 앞(x 511.5)에 멈추면 자동으로 올라온다.
            var quay = new GameObject("Harbor Quay");
            var stone = quay.AddComponent<BoxCollider>();
            stone.center = new Vector3(0,-1.5f,1);
            stone.size = new Vector3(29,3,6);
            AttachVisual(quay,VisualId.Quay);
            SavePrefab(quay,new(QuayStart + 14.5f,-4,0));
            var edge = new GameObject("Quay Edge");
            edge.AddComponent<BoxCollider>().size = new Vector3(.4f,4,4);
            SavePrefab(edge,new(QuayStart - .2f,-2,0));
            var end = Solid("Harbor End",new(1,8,4));
            SavePrefab(end,new(538,-4,0));
        }

        static void ValidateSea(MovingBoat boat)
        {
            Physics.SyncTransforms();
            int mask = 1 << GameLayers.Occluder;
            // 갑판이 비어 있으므로 사다리에 매달린 머리·가슴은 등대와 순찰정 높이 모두에서 보여야 한다.
            float x = BoatStart + LadderX;
            foreach (float sample in new[] {1.566f,.792f})
            {
                var point = new Vector3(x,Water - .1f + sample,.19f);
                if (Physics.Linecast(new Vector3(x,Water + 11,30),point,mask,QueryTriggerInteraction.Ignore) ||
                    Physics.Linecast(new Vector3(x,Water + 3.2f,16),point,mask,QueryTriggerInteraction.Ignore))
                    throw new System.InvalidOperationException("Sea exposure check failed: something on the boat hides the hanging player.");
            }
            if (!Physics.Raycast(new Vector3(QuayStart + 1,0,0),Vector3.down,out var hit,9,~0,QueryTriggerInteraction.Ignore) ||
                Mathf.Abs(hit.point.y + 4) > .03f)
                throw new System.InvalidOperationException("Harbor ground check failed");
            Debug.Log("[Light Escape] Sea exposure and harbor checks passed.");
        }
    }
}
