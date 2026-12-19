using LightEscape.CameraRig;
using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Gimmicks;
using LightEscape.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    // 단계 7: 도시. 항구(x 462~490) → 시민이 많은 거리(벤치) → 순찰차 옆길 → 건물 사다리(주민 창문) →
    // 옥상(헬기, 빨래) → 줄 타고 옆 건물로 → 계단을 내려가며 천천히 암전 후 처음부터.
    internal static partial class LevelBuilder
    {
        const float G = -4;                 // 도시 지면 높이 (본토 부두와 같다)
        const float OfficerDepth = 14;       // 경찰이 걸어 다니는 뒤쪽 레인(순찰차보다 뒤)
        static RailFrame Street => new(new Vector3(490,G,0),Vector3.right);

        static void BuildCity()
        {
            var ripple = MaterialFactory.Get("Ripple");
            var ground = new GameObject("City Ground");
            var floor = ground.AddComponent<BoxCollider>();
            floor.center = new Vector3(0,-.5f,0);
            floor.size = new Vector3(50,1,80);
            AttachVisual(ground,VisualId.CityGround);
            AddBus(ground.transform);
            SavePrefab(ground,new(515,G,24));
            Decoration("City Blocks",VisualId.Building,new(0,G,0));
            Decoration("Backdrop_City",VisualId.CityBackdrop,new(0,G,0));

            BuildHarborYard();
            // 버스 정류장 거리는 없앴다: 항구를 지나면 바로 순찰차 옆길.
            BuildPatrolStreet(ripple);
            BuildRooftops(ripple);

            CreateCheckpoint("City Save 466",new(466,G + .03f,0));
            CreateCheckpoint("City Save 496",new(496,G + .03f,0));


            RegisterSceneInBuild();
            ValidateCity();
        }

        // 뒤쪽 도로에 세워 둔 버스(배경). 경찰 레인(OfficerDepth)보다 뒤라 손전등을 가리지 않고, 콜라이더도 없다.
        const string BusPath = "Assets/_Game/모델/버스/버스.prefab";
        static void AddBus(Transform ground)
        {
            var bus = AssetDatabase.LoadAssetAtPath<GameObject>(BusPath);
            if (!bus) return;
            var t = ((GameObject)PrefabUtility.InstantiatePrefab(bus,ground)).transform;
            t.localPosition = new Vector3(497,G,OfficerDepth + 4.3f) - new Vector3(515,G,24);
            t.localRotation = Quaternion.Euler(0,90,0);
        }

        // ── 배치 도우미 (레일 좌표: s = 레일을 따라, 엄폐물 레인은 depth 1.2) ──
        static Quaternion Facing(RailFrame frame) => Quaternion.FromToRotation(Vector3.right,frame.rail);

        static GameObject CityCover(string name, RailFrame frame, float s, float width, float height,
            VisualId id, bool hide = true)
        {
            var root = Solid(name,new(width,height,1.66f));
            if (hide)
            {
                Zone(root,Mathf.Max(.8f,width - .4f),-1.2f);
                root.AddComponent<HideSpot>();
            }
            AttachVisual(root,id);
            root.transform.rotation = Facing(frame);
            SavePrefab(root,frame.Point(s,1.2f));
            return root;
        }

        static void Cleared(string name, RailFrame frame, float from, float to)
        {
            var root = new GameObject(name);
            var zone = root.AddComponent<BoxCollider>();
            zone.isTrigger = true;
            zone.center = new Vector3(0,.12f,0);
            zone.size = new Vector3(to - from,.24f,1.4f);
            AttachVisual(root,VisualId.ClearedPath);
            root.transform.rotation = Facing(frame);
            SavePrefab(root,frame.Point((from + to) * .5f,0));
        }

        static void Can(string name, RailFrame frame, float s)
        {
            var root = new GameObject(name);
            Zone(root,.55f);
            root.AddComponent<NoiseSurface>().Configure(SurfaceKind.MetalCan);
            AttachVisual(root,VisualId.MetalCan);
            root.transform.rotation = Facing(frame) * Quaternion.Euler(0,25,0);
            SavePrefab(root,frame.Point(s,0));
        }

        static void CityHint(string name, Vector3 position, Vector2 direction)
        {
            var root = new GameObject(name);
            var trigger = Zone(root,1.2f);
            trigger.size = new Vector3(1.2f,5,2);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            root.AddComponent<ControlHint>().Configure(direction);
            SavePrefab(root,position);
        }

        // 화면 반대편 멀리(약 27 뒤, 높이 8)에서 카메라 쪽으로 낮게(약 16~20도) 비추는 감지 등.
        static SearchLight FarLamp(string name, RailFrame frame, float s, float pitch, float angle, float arc,
            float cycle, float glow, float depth = 27, float height = 8)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.transform.rotation = Quaternion.LookRotation(-frame.Depth) * Quaternion.Euler(pitch,0,0);
            lamp.range = 60;
            lamp.spotAngle = angle;
            lamp.innerSpotAngle = angle * .85f;
            lamp.color = MaterialFactory.Tint("FFE7A6");
            lamp.intensity = 2200;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowBias = .03f;
            lamp.shadowNormalBias = .1f;
            var detector = lamp.gameObject.AddComponent<SearchLight>();
            detector.ConfigureTower(Beam(lamp,3),arc,cycle,glow);
            detector.SetFloor(G);
            SavePrefab(lamp.gameObject,frame.Point(s,depth) + Vector3.up * height);
            return detector;
        }

        // 도시 경찰도 감옥 교도관과 같은 방식: 뒤쪽에서 좌우로 왕복하며 손전등을 앞쪽으로 비춘다.
        // 판정 광원은 화면 안쪽 멀리(z 26, 높이 8)에서 낮게 들어오므로 엄폐물 앞에 숙이면 가려진다.
        static void Officer(string name, RailFrame frame, float s, float distance)
        {
            var root = new GameObject(name);
            AttachVisual(root,VisualId.Police);
            var light = new GameObject("Police Flashlight").AddComponent<Light>();
            light.transform.SetParent(root.transform,false);
            light.type = LightType.Spot;
            light.range = 40;
            light.spotAngle = 8;
            light.innerSpotAngle = 6;
            light.color = MaterialFactory.Tint("FFE7A6");
            light.intensity = 1650;
            light.shadows = LightShadows.Soft;
            light.shadowBias = .03f;
            light.shadowNormalBias = .1f;
            var detector = light.gameObject.AddComponent<SearchLight>();
            detector.ConfigureFlashlight();
            detector.SetFloor(G);
            root.AddComponent<GuardPatrol>().Configure(detector,distance,2.1f);
            root.transform.forward = Vector3.left;
            SavePrefab(root,frame.Point(s,OfficerDepth));
        }

        static void Citizen(string name, Vector3 at, Vector3 a, Vector3 b, Vector3 look, bool phone, Material ripple)
        {
            var root = new GameObject(name);
            AttachVisual(root,phone ? VisualId.PhoneCitizen : VisualId.Citizen);
            root.AddComponent<GazeCone>().Configure(phone ? 30 : 70,phone ? 3 : 6,ripple);
            root.AddComponent<CitizenWalker>().Configure(a,b,look,1.1f);
            root.transform.rotation = Quaternion.LookRotation(look);
            SavePrefab(root,at);
        }

        // ── 항구: 크레인 투광등이 좌우로 훑는다. 화물 상자 앞에서 숨는다. ──
        static void BuildHarborYard()
        {
            var s = Street;
            CityCover("Harbor Cargo A",s,-19.5f,2.4f,2.3f,VisualId.CargoCrate);
            CityCover("Harbor Cargo B",s,-11.4f,2,1,VisualId.CargoCrate);
            CityCover("Harbor Cargo C",s,-4.2f,2.6f,2.3f,VisualId.CargoCrate);
            // 항구 빛은 허공이 아니라 뒤쪽 등대 꼭대기(등불 높이 11.2)에서 나온다. 빛 폭은 좁게.
            Decoration("Harbor Lighthouse",VisualId.Lighthouse,s.Point(-7,34));
            var flood = FarLamp("Harbor Floodlight",s,-7,20,13,14,9,4,34,11.2f);
            flood.SetFloor(G);
        }

        // ── 순찰차 옆길: 헤드라이트(낮게, 카메라 쪽) + 경광등 + 순찰 경찰 1명 ──
        static void BuildPatrolStreet(Material ripple)
        {
            var s = Street;
            Cleared("Cleared Road 495",s,5,12);
            CityCover("Dumpster 505",s,14.6f,3.2f,1.3f,VisualId.Dumpster);
            // 현관(Doorway) 대신 화물 상자 더미: 옆이 트인 틈 없이 빛을 막는다.
            CityCover("Crate Stack 510",s,19.6f,2.4f,1.5f,VisualId.CargoCrate);
            Can("City Can 512",s,22.2f);
            CityCover("Parked Car 515",s,25.2f,4,1.4f,VisualId.Car);
            Cleared("Cleared Corner",s,27,29.95f);

            var car = new GameObject("Patrol Car");
            // 순찰차도 빛을 막는다: 경찰이 순찰차 뒤에 있으면 손전등이 차를 뚫지 못한다.
            var body = car.AddComponent<BoxCollider>();
            body.center = new Vector3(0,.75f,0);
            body.size = new Vector3(1.9f,1.5f,4.3f);
            AttachVisual(car,VisualId.PoliceCar);
            car.transform.rotation = Quaternion.Euler(0,180,0);
            var head = new GameObject("Patrol Car Headlights").AddComponent<Light>();
            head.transform.SetParent(car.transform,false);
            head.transform.localPosition = new Vector3(0,.8f,2.2f);
            head.transform.localRotation = Quaternion.Euler(4,0,0);
            head.type = LightType.Spot;
            head.range = 15;
            head.spotAngle = 36;
            head.innerSpotAngle = 30;
            head.color = MaterialFactory.Tint("FFE7A6");
            head.intensity = 380;
            head.shadows = LightShadows.Soft;
            head.shadowBias = .03f;
            head.shadowNormalBias = .1f;
            var headlights = head.gameObject.AddComponent<SearchLight>();
            headlights.ConfigureFlashlight(Beam(head,4.5f));
            headlights.SetFloor(G);
            var red = Beacon(car,"Siren Red",MaterialFactory.Tint("E05A50"),7);
            var blue = Beacon(car,"Siren Blue",MaterialFactory.Tint("5B7BE0"),7);
            red.enabled = blue.enabled = true;
            red.transform.localPosition = new Vector3(-.38f,1.75f,-.1f);
            blue.transform.localPosition = new Vector3(.38f,1.75f,-.1f);
            car.AddComponent<SirenLights>().Configure(red,blue,null,null);
            SavePrefab(car,new(505,G,8.6f));
            // 쓰레기통~주차된 차 사이(s 14~28)를 왕복한다.
            Officer("Street Officer",s,28,14);

            // 뒤쪽 길에 서 있거나 지나가다 멈춘 행인들: 보기만 하는 배경(시선·소리·판정 없음, 충돌체 없음).
            // 순찰차(s ≈ 14.6, 깊이 6.5~10.7)와 경찰 순찰선(깊이 14)은 피한다.
            var bystanders = new (float s, float depth, float yaw)[]
            {
                (2.6f,9,150), (3.5f,9.7f,-115), (8.4f,12,95), (11.6f,7.2f,205),
                (17.6f,10.2f,170), (18.4f,11,-35), (22.8f,11.6f,60), (26.6f,8.4f,250),
            };
            for (int i = 0; i < bystanders.Length; i++)
            {
                var (bs,depth,yaw) = bystanders[i];
                var person = new GameObject("Street Bystander " + i);
                person.layer = GameLayers.Background;
                AttachVisual(person,i % 3 == 1 ? VisualId.PhoneCitizen : VisualId.Citizen);
                person.transform.rotation = Quaternion.Euler(0,yaw,0);
                SavePrefab(person,s.Point(bs,depth));
            }
        }

        static void RegisterSceneInBuild()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(scene => scene.path == ScenePath)) return;
            scenes.Insert(0,new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        static void ValidateCity()
        {
            Physics.SyncTransforms();
            int mask = 1 << GameLayers.Occluder;
            void Shadow(Vector3 source, Vector3 lane, float height, bool expected, string label)
            {
                var point = lane + Vector3.up * height;
                if (Physics.Linecast(source,point,mask,QueryTriggerInteraction.Ignore) != expected)
                    throw new System.InvalidOperationException($"City cover check failed: {label} at {point}.");
            }
            var s = Street;
            // 헤드라이트: 쓰레기통 앞에 숙이면 가려진다.
            var head = new Vector3(505,G + .8f,6.4f);
            Shadow(head,s.Point(14.6f,.19f),.783f,true,"crouched at dumpster");
            // 경찰 손전등(교도관과 같은 판정 광원: z 26, 높이 8): 쓰레기통·상자 더미·차 앞에 숙이면 가려진다.
            foreach (float cover in new[] {14.6f,19.6f,25.2f})
                Shadow(s.Point(cover,26) + Vector3.up * 8,s.Point(cover,.19f),.783f,true,"crouched at city cover " + cover);
            // 지면
            foreach (var point in new[] {new Vector3(495,0,0),new Vector3(508,0,0),new Vector3(522,0,0)})
                if (!Physics.Raycast(new Vector3(point.x,G + 3,point.z),Vector3.down,out var hit,9,~mask,
                        QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - G) > .03f)
                    throw new System.InvalidOperationException($"City ground check failed at {point}");
            ValidateRooftops(Shadow);
            Debug.Log("[Light Escape] City cover and ground checks passed.");
        }
    }
}
