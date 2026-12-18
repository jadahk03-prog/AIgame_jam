using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Gimmicks;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    // 도시 후반: 순찰차 옆길 끝의 건물 → 벽 사다리(주민 창문 시선 피하기) → 옥상 A(헬기 탐조등, 빨래 뒤 숨기)
    // → 줄에 매달려 옆 건물로 → 옥상 B → 바깥 계단을 내려가며 천천히 암전.
    internal static partial class LevelBuilder
    {
        const float RoofTop = G + 8;                         // 옥상 바닥 높이
        const float RoofAStart = 524, RoofAEnd = 550;        // 건물 A (사다리는 왼쪽 벽)
        const float RoofBStart = 559, RoofBEnd = 578;        // 건물 B (오른쪽 끝에서 계단)
        const float FireLadderX = 523.35f;
        const float StairEndX = 594, CityExitX = 596;
        static readonly float[] LaundryA = { 529.5f, 536, 542.5f, 548 };
        static readonly float[] LaundryB = { 563.5f, 570, 575.4f };
        // 건물 사이(줄 뒤) 빨래: (가운데 x, 폭). 사이사이 빈틈에서는 빛에 보인다.
        static readonly (float x, float width)[] RopeLaundry = { (RoofAEnd + 2.1f,2.4f), (RoofAEnd + 6.6f,2.2f) };

        static void BuildRooftops(Material ripple)
        {
            // 건물 아래·사이·계단 아래의 거리 바닥
            var ground = new GameObject("City Back Ground");
            var floor = ground.AddComponent<BoxCollider>();
            floor.center = new Vector3(0,-.5f,0);
            floor.size = new Vector3(62,1,80);
            AttachVisual(ground,VisualId.CityGround);
            SavePrefab(ground,new(571,G,24));

            RoofBuilding("Roof Building A",RoofAStart,RoofAEnd);
            RoofBuilding("Roof Building B",RoofBStart,RoofBEnd);
            Decoration("Factory Backdrop",VisualId.FactoryBackdrop,new(0,G,0));

            // 벽 사다리
            var ladder = new GameObject("Fire Ladder");
            var grip = ladder.AddComponent<BoxCollider>();
            grip.isTrigger = true;
            grip.center = new Vector3(0,1,0);
            grip.size = new Vector3(1.1f,2,1.2f);
            ladder.AddComponent<Ladder>().Configure(G,RoofTop,new Vector3(RoofAStart + .7f,RoofTop + .03f,0));
            AttachVisual(ladder,VisualId.FireLadder);
            SavePrefab(ladder,new(FireLadderX,G,0));
            CityHint("Ladder Hint",new(FireLadderX - 1.6f,G,0),Vector2.up);


            // 옥상 빨래(엄폐물 레인). 숙이면 헬기 빛을 가린다.
            foreach (float x in LaundryA) Laundry("Laundry " + Mathf.RoundToInt(x * 10),x);
            foreach (float x in LaundryB) Laundry("Laundry " + Mathf.RoundToInt(x * 10),x);
            CityHint("Laundry Hint",new(LaundryA[0] - 1.4f,RoofTop,0),Vector2.down);

            // 건물 사이 줄
            var line = new GameObject("Roof Rope");
            var reach = line.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            float gap = RoofBStart - RoofAEnd;
            reach.center = new Vector3(0,1,0);
            reach.size = new Vector3(gap + .8f,2,1);
            line.AddComponent<Rope>().Configure(RoofAEnd,RoofBStart,RoofTop + .95f,RoofTop);
            AttachVisual(line,VisualId.Rope);
            SavePrefab(line,new((RoofAEnd + RoofBStart) * .5f,RoofTop,0));
            CityHint("Rope Hint",new(RoofAEnd - 1.5f,RoofTop,0),Vector2.right);
            // 줄 뒤쪽(엄폐물 레인) 빨랫줄: 군데군데 걸린 빨래가 줄 위를 기어가는 주인공을 헬기 빛에서 가려 준다.
            foreach (var (x,width) in RopeLaundry)
            {
                var sheet = Solid("Rope Laundry " + Mathf.RoundToInt(x * 10),new(width,1.75f,.3f));
                AttachVisual(sheet,VisualId.Laundry);
                SavePrefab(sheet,new(x,RoofTop + .5f,1.2f));
            }

            BuildHelicopters();
            BuildRoofWatchers();

            // 바깥 계단: 옥상 B 끝에서 거리로 내려간다(경사 판정 + 계단 모양).
            float run = StairEndX - RoofBEnd, drop = RoofTop - G;
            float angle = Mathf.Atan2(drop,run) * Mathf.Rad2Deg;
            var stairs = new GameObject("Roof Stairs");
            stairs.AddComponent<BoxCollider>().size = new Vector3(Mathf.Sqrt(run * run + drop * drop),.4f,3);
            stairs.transform.rotation = Quaternion.Euler(0,0,-angle);
            SavePrefab(stairs,new Vector3((RoofBEnd + StairEndX) * .5f,(RoofTop + G) * .5f,0) - stairs.transform.up * .2f);
            Decoration("Stairway",VisualId.Stairway,new(RoofBEnd,RoofTop,0));

            CreateCheckpoint("City Save Ladder",new(FireLadderX - 2.2f,G + .03f,0));
            CreateCheckpoint("City Save Roof A",new(RoofAStart + 2.2f,RoofTop + .03f,0));
            CreateCheckpoint("City Save Roof B",new(RoofBStart + 1.6f,RoofTop + .03f,0));

            // 계단 끝: 천천히 암전 후 처음부터
            var exit = new GameObject("City Exit");
            var trigger = exit.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(3,4,2);
            trigger.center = Vector3.up * 2;
            var body = exit.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            exit.AddComponent<CityExit>();
            SavePrefab(exit,new(CityExitX,G,0));
            var wall = Solid("City End Wall",new(1,8,4));
            SavePrefab(wall,new(CityExitX + 3.2f,G,0));
        }

        static void RoofBuilding(string name, float from, float to)
        {
            // 앞면 z -1.2 ~ 뒷면 z 8. 플레이어 레인(z 0)이 옥상 위를 지나간다.
            var root = new GameObject(name);
            var box = root.AddComponent<BoxCollider>();
            box.size = new Vector3(to - from,RoofTop - G,9.2f);
            box.center = new Vector3(0,(RoofTop - G) * .5f,0);
            AttachVisual(root,VisualId.Rooftop);
            SavePrefab(root,new((from + to) * .5f,G,3.4f));
        }

        static void Laundry(string name, float x)
        {
            var root = Solid(name,new(2.6f,1.35f,1.66f));
            Zone(root,2.2f,-1.2f);
            root.AddComponent<HideSpot>();
            AttachVisual(root,VisualId.Laundry);
            SavePrefab(root,new(x,RoofTop,1.2f));
        }

        static void Window(string name, Vector3 at, Vector2 band, float delay, Material ripple)
        {
            var root = new GameObject(name);
            root.layer = GameLayers.Background;
            AttachVisual(root,VisualId.ResidentWindow);
            // 아래 부품은 스크립트가 켜고 끄는 상태 표시(겉모습 교체와 별개).
            var pane = Shape(root.transform,PrimitiveType.Cube,"Night",new(0,0,-.02f),new(1.1f,1.3f,.04f));
            pane.name = "Pane";
            var person = Shape(root.transform,PrimitiveType.Sphere,"Uniform",new(.05f,.05f,.05f),new(.5f,.62f,.2f));
            person.name = "Resident";
            person.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            // 감시 띠: 사다리와 창문을 덮는 반투명 따뜻한 직사각형(건물 앞면 바로 앞)
            var zone = Shape(root.transform,PrimitiveType.Cube,"Night",Vector3.zero,Vector3.one);
            zone.name = "Watch Band";
            float left = FireLadderX - .75f, right = at.x + .6f;
            zone.localPosition = new Vector3((left + right) * .5f,(band.x + band.y) * .5f,-1.32f) - at;
            zone.localScale = new Vector3(right - left,band.y - band.x,.02f);
            var bandRenderer = zone.GetComponent<Renderer>();
            bandRenderer.sharedMaterial = ripple;
            bandRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var lamp = new GameObject("Window Light").AddComponent<Light>();
            lamp.transform.SetParent(root.transform,false);
            lamp.transform.localPosition = new Vector3(0,0,-.6f);
            lamp.type = LightType.Point;
            lamp.color = MaterialFactory.Tint("FFD58A");
            lamp.range = 5;
            lamp.intensity = 0;
            lamp.shadows = LightShadows.None;
            root.AddComponent<LightEscape.Detection.ResidentWindow>().Configure(
                new Vector2(left,right),band,delay,lamp,pane.GetComponent<Renderer>(),bandRenderer,
                person.GetComponent<Renderer>());
            SavePrefab(root,at);
        }

        // 헬기 두 대: 하나는 옥상 A, 하나는 줄 구간과 옥상 B를 맡는다. 둘 다 오른쪽 끝에서 왼쪽으로 출발.
        static void BuildHelicopters()
        {
            BuildHelicopter("Police Helicopter A",RoofAStart + 2,RoofAEnd,RoofAEnd);
            BuildHelicopter("Police Helicopter B",RoofAEnd - 1,RoofBEnd - 1,RoofBEnd - 1);
        }

        static void BuildHelicopter(string name, float from, float to, float start)
        {
            var root = new GameObject(name);
            AttachVisual(root,VisualId.Helicopter);
            var lamp = new GameObject("Helicopter Searchlight").AddComponent<Light>();
            lamp.transform.SetParent(root.transform,false);
            lamp.transform.localPosition = new Vector3(0,-1.1f,0);
            lamp.transform.localRotation = Quaternion.Euler(18,0,0);
            lamp.type = LightType.Spot;
            lamp.range = 48;
            lamp.spotAngle = 12;
            lamp.innerSpotAngle = 10;
            lamp.color = MaterialFactory.Tint("FFE7A6");
            lamp.intensity = 2600;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowBias = .03f;
            lamp.shadowNormalBias = .1f;
            var detector = lamp.gameObject.AddComponent<SearchLight>();
            detector.ConfigureFlashlight(Beam(lamp,3));
            detector.SetFloor(RoofTop);
            root.AddComponent<Helicopter>().Configure(from,to,RoofTop + .8f,detector);
            SavePrefab(root,new(start,RoofTop + 9,26));
        }

        // 배경 경찰: 공장 건물 뒤(z 22) 높은 철제 통로 위. 가끔 손전등으로 옥상 레인을 카메라 쪽으로 비춘다.
        const float WatchDepth = 22, WatchDeck = RoofTop + 4;
        static readonly (float x, float delay)[] RoofWatchers = { (531,7), (544,15), (568,10) };

        static void BuildRoofWatchers()
        {
            // 철제 통로(배경, 판정 없음): 바닥판 + 난간 + 기둥
            var walk = new GameObject("Police Catwalk");
            walk.layer = GameLayers.Background;
            const float from = RoofAStart, to = RoofBEnd;
            float mid = (from + to) * .5f, length = to - from;
            var parts = new System.Collections.Generic.List<Transform>
            {
                Shape(walk.transform,PrimitiveType.Cube,"Wall",new(0,-.15f,0),new(length,.3f,1.8f)),
                Shape(walk.transform,PrimitiveType.Cube,"Raft",new(0,1.05f,-.85f),new(length,.08f,.08f)),
                Shape(walk.transform,PrimitiveType.Cube,"Raft",new(0,.55f,-.85f),new(length,.06f,.06f)),
            };
            for (float x = from; x <= to + .01f; x += 6)
            {
                parts.Add(Shape(walk.transform,PrimitiveType.Cube,"Raft",new(x - mid,.5f,-.85f),new(.08f,1.1f,.08f)));
                parts.Add(Shape(walk.transform,PrimitiveType.Cube,"Wall",new(x - mid,-(WatchDeck - G) * .5f,0),
                    new(.4f,WatchDeck - G,.4f)));
            }
            foreach (var part in parts)
            {
                part.gameObject.layer = GameLayers.Background;
                part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            SavePrefab(walk,new(mid,WatchDeck,WatchDepth));

            foreach (var (x,delay) in RoofWatchers)
            {
                var root = new GameObject("Roof Watcher " + Mathf.RoundToInt(x));
                root.layer = GameLayers.Background;
                AttachVisual(root,VisualId.Police);
                var lamp = new GameObject("Roof Watcher Flashlight").AddComponent<Light>();
                lamp.transform.SetParent(root.transform,false);
                lamp.transform.localPosition = new Vector3(0,1.3f,.4f);
                lamp.type = LightType.Spot;
                lamp.range = 40;
                lamp.spotAngle = 10;
                lamp.innerSpotAngle = 8;
                lamp.color = MaterialFactory.Tint("FFE7A6");
                lamp.intensity = 1800;
                lamp.shadows = LightShadows.Soft;
                lamp.shadowBias = .03f;
                lamp.shadowNormalBias = .1f;
                lamp.enabled = false;
                var detector = lamp.gameObject.AddComponent<SearchLight>();
                detector.ConfigureFlashlight(Beam(lamp,2.4f));
                detector.SetFloor(RoofTop);
                root.AddComponent<RoofWatcher>().Configure(detector,RoofTop + .8f,delay);
                root.transform.rotation = Quaternion.LookRotation(Vector3.back);
                SavePrefab(root,new(x,WatchDeck,WatchDepth));
            }
        }

        static void ValidateRooftops(System.Action<Vector3,Vector3,float,bool,string> shadow)
        {
            // 헬기(뒤쪽 26, 옥상 위 9): 빨래 앞에 숙이면 가려지고, 서면 머리가 보인다.
            foreach (float x in LaundryA)
            {
                var heli = new Vector3(x,RoofTop + 9 - 1.1f,26);
                var lane = new Vector3(x,RoofTop,.19f);
                shadow(heli,lane,.783f,true,"crouched at laundry");
                shadow(heli,lane,1.566f,false,"standing at laundry");
            }
            // 배경 경찰 손전등(통로 위 z 22): 빨래 앞에 숙이면 가려지고, 서면 머리가 보인다. 옥상 뒤 모서리가 빛을 막지 않는다.
            foreach (float x in LaundryA)
            {
                var watch = new Vector3(x,WatchDeck + 1.3f,WatchDepth - .4f);
                var lane = new Vector3(x,RoofTop,.19f);
                shadow(watch,lane,.783f,true,"crouched at laundry (roof watcher)");
                shadow(watch,lane,1.566f,false,"standing at laundry (roof watcher)");
                shadow(watch,new Vector3(x - 3.2f,RoofTop,.19f),.783f,false,"open roof (roof watcher)");
            }
            // 옥상 바닥과 계단 아래 거리
            foreach (var (x,y) in new[] {(RoofAStart + 2f,RoofTop),(RoofAEnd - .5f,RoofTop),(RoofBStart + 1,RoofTop),
                         (RoofBEnd - .5f,RoofTop),(CityExitX,G)})
                if (!Physics.Raycast(new Vector3(x,RoofTop + 3,0),Vector3.down,out var hit,20,Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) || Mathf.Abs(hit.point.y - y) > .03f)
                    throw new System.InvalidOperationException($"Rooftop ground check failed at {x}");
        }
    }
}
