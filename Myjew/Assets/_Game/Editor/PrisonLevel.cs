using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Gimmicks;
using LightEscape.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    internal static partial class LevelBuilder
    {
        const float MirrorTarget = 110;
        const float DoorX = 30, CartX = 11;
        const float FenceX = 157.5f;
        const float EntryCover = FenceX - 4, ExitCover = FenceX + 4;

        static void BuildPrison(InputActionAsset actions, Color night)
        {
            var player = CreatePlayer(actions,new(0,.03f,0));
            CreateCamera(player,night).SetOutdoorArea(player,DoorX);
            CreateNoiseRings();
            var moon = new GameObject("Moon").AddComponent<Light>();
            var lamp = new GameObject("Prison Searchlight").AddComponent<Light>();
            ConfigureLights(moon,lamp);
            lamp.range = 70;
            lamp.spotAngle = 27;
            lamp.innerSpotAngle = 23;
            var tower = lamp.gameObject.AddComponent<SearchLight>();
            tower.ConfigureTower(Beam(lamp,3.4f));
            tower.MakeStrict();
            SavePrefab(lamp.gameObject,new(117,9,30));

            var floor = new GameObject("Cell Floor");
            floor.layer = GameLayers.NoFootprint;
            floor.AddComponent<BoxCollider>().size = new Vector3(90,1,40);
            AttachVisual(floor,VisualId.SnowFloor);
            SavePrefab(floor,new(DoorX-45,-.5f,0));
            Box("Prison Snow",new((224+DoorX)/2,-.5f,0),new(224-DoorX,1,40),VisualId.SnowFloor);
            Boundary("Cell Boundary",-1);
            Decoration("Backdrop_Prison", VisualId.PrisonSkyline,Vector3.zero);
            Decoration("Cell Block",VisualId.CellBlock,new(DoorX-58,0,0));
            Decoration("Wire Fence",VisualId.Fence,new(DoorX,0,4));
            Decoration("Watchtower",VisualId.Watchtower,new(117,0,32));
            Decoration("Hill",VisualId.Hillside,new(168,0,3));

            // 감방동. 수레의 실제 몸체와 앞면 트리거는 서로 다른 콜라이더다.
            var cart = Solid("Laundry Cart",new(5,1.38f,1.64f));
            Zone(cart,4.6f,-1.2f);
            cart.AddComponent<HideSpot>();
            AttachVisual(cart,VisualId.LaundryCart);
            SavePrefab(cart,new(CartX,0,1.2f));
            Guard();
            Hint("Crouch Hint",CartX-1.6f,Vector2.down);

            // 마당의 두 순찰 구간은 고정 엄폐물로 통과한다.
            Cover("Yard Shelter A",45,3.5f,2.3f);
            Cover("Yard Shelter B",77,3.5f,2.3f);
            Cover("Log Stack A",96,2.3f,2.3f);
            Cover("Log Stack B",122,3.5f,2.3f);
            Box("Yard Crate",new(131,.5f,1.2f),new(2,1,1.66f),VisualId.Crate);
            Cover("Log Stack C",139,3,2.3f);
            Surface("Yard Can",VisualId.MetalCan,SurfaceKind.MetalCan,88,.55f);
            BuildMirror(tower);
            BuildFenceExit();

            CreateCheckpoint("Prison Save A",new(0,.03f,0));
            CreateCheckpoint("Prison Save B",new(DoorX+1,.03f,0));
            CreateCheckpoint("Prison Save C",new(96,.03f,0));
            CreateCheckpoint("Prison Save D",new(EntryCover,.03f,0));
            ValidatePrison(tower);
        }

        static void ValidatePrison(SearchLight tower)
        {
            Physics.SyncTransforms();
            int mask = 1 << GameLayers.Occluder;
            void CheckShadow(Vector3 source, float x, float height, bool expected)
            {
                var point = new Vector3(x,height,.19f);
                if (Physics.Linecast(source,point,mask,QueryTriggerInteraction.Ignore) != expected)
                    throw new System.InvalidOperationException($"Prison shadow check failed at {point}.");
            }

            var guard = new Vector3(CartX,8,26);
            CheckShadow(guard,CartX,.783f,true);
            CheckShadow(guard,CartX,1.566f,false);
            foreach (float x in new[] {45f,77f})
                CheckShadow(new Vector3(x,8,26),x,1.566f,true);
            CheckShadow(tower.transform.position,96,1.566f,true);
            CheckShadow(tower.transform.position,122,1.566f,true);
            CheckShadow(tower.transform.position,131,.783f,true);
            CheckShadow(tower.transform.position,131,1.566f,false);
            CheckShadow(tower.transform.position,MirrorTarget,1.45f,false);
            var source = new Vector3(FenceX,9,30);
            CheckShadow(source,EntryCover,1.566f,true);
            CheckShadow(source,ExitCover,1.566f,true);
            CheckShadow(source,FenceX-1.3f,.783f,false);
            CheckShadow(source,FenceX-.5f,1.566f,false);
            Debug.Log("[Light Escape] Prison cover and fence checks passed.");
        }

        static void Boundary(string name,float x)
        {
            var root = new GameObject(name);
            root.AddComponent<BoxCollider>().size = new Vector3(1,8,4);
            SavePrefab(root,new(x,3,0));
        }

        static void Decoration(string name, VisualId id, Vector3 position)
        {
            var root = new GameObject(name);
            root.layer = GameLayers.Background;
            AttachVisual(root,id);
            SavePrefab(root,position);
        }

        static GameObject Solid(string name, Vector3 size)
        {
            var root = new GameObject(name);
            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * size.y * .5f;
            return root;
        }

        static void Cover(string name, float x, float width, float height)
        {
            var root = Solid(name,new(width,height,1.66f));
            AttachVisual(root,VisualId.Woodpile);
            SavePrefab(root,new(x,0,1.2f));
        }

        static GameObject Movable(string name, float travel, float height)
        {
            var root = Solid(name,new(1.6f,height,1.66f));
            var handle = Zone(root,3.2f,-1.2f);
            handle.size = new Vector3(3.2f,5,1);
            root.AddComponent<PushableBox>().Configure(travel);
            return root;
        }

        static void Guard()
        {
            var guard = new GameObject("Guard");
            guard.transform.forward = Vector3.left;
            AttachVisual(guard,VisualId.Guard);
            var beam = new GameObject("Guard Flashlight").AddComponent<Light>();
            beam.transform.SetParent(guard.transform,false);
            beam.type = LightType.Spot;
            beam.range = 40;
            beam.spotAngle = 8;
            beam.innerSpotAngle = 6;
            beam.color = MaterialFactory.Tint("FFE7A6");
            beam.intensity = 1650;
            beam.shadows = LightShadows.Soft;
            var detector = beam.gameObject.AddComponent<SearchLight>();
            detector.ConfigureFlashlight();
            guard.AddComponent<GuardPatrol>().Configure(detector);
            SavePrefab(guard,new(20,0,8));
            var prefab = PrefabUtility.GetCorrespondingObjectFromSource(guard);
            foreach (float x in new[] {51f,83f})
            {
                var patrol = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                patrol.name = x == 51 ? "Yard Guard A" : "Yard Guard B";
                patrol.transform.position = new Vector3(x,0,8);
                PrefabUtility.RecordPrefabInstancePropertyModifications(patrol);
                PrefabUtility.RecordPrefabInstancePropertyModifications(patrol.transform);
            }
        }

        static Light Beacon(GameObject root,string name,Color tint,float range)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(root.transform,false);
            light.type = LightType.Point;
            light.color = tint;
            light.range = range;
            light.intensity = 7;
            light.enabled = false;
            return light;
        }

        static void BuildMirror(SearchLight tower)
        {
            Decoration("Mirror Target",VisualId.Marker,new(MirrorTarget,0,1.2f));
            const float start = 106;
            var root = Movable("Mirror Stand",MirrorTarget-start,1.9f);
            AttachVisual(root,VisualId.MirrorStand);
            var beam = new GameObject("Reflected Beam").AddComponent<LineRenderer>();
            beam.transform.SetParent(root.transform,false);
            beam.positionCount = 2;
            beam.useWorldSpace = true;
            beam.sharedMaterial = MaterialFactory.Get("Flake");
            beam.shadowCastingMode = ShadowCastingMode.Off;
            beam.enabled = false;
            var flash = Beacon(root,"Tower Flash",Color.white,14);
            var glint = Beacon(root,"Mirror Glint",Color.white,2);
            glint.transform.localPosition = new Vector3(0,1.6f,-.95f);
            var mirror = root.AddComponent<MirrorStand>();
            mirror.Configure(beam,flash,glint);
            SavePrefab(root,new(start,0,1.2f));
            mirror.Link(tower);
            PrefabUtility.RecordPrefabInstancePropertyModifications(mirror);
        }

        static LineRenderer Beam(Light lamp,float width)
        {
            var shaft = new GameObject("Incident Beam").AddComponent<LineRenderer>();
            shaft.transform.SetParent(lamp.transform,false);
            shaft.sharedMaterial = MaterialFactory.Get("Ripple");
            shaft.startColor = new Color(1,.9f,.65f,.18f);
            shaft.endColor = new Color(1,.9f,.65f,.035f);
            shaft.startWidth = .28f;
            shaft.endWidth = width;
            shaft.positionCount = 2;
            shaft.useWorldSpace = true;
            shaft.shadowCastingMode = ShadowCastingMode.Off;
            return shaft;
        }

        static void BuildFenceExit()
        {
            Cover("Fence Shelter",EntryCover,2.6f,2.3f);
            Cover("Outside Shelter",ExitCover,2.6f,2.3f);
            Decoration("Fence Tower",VisualId.Watchtower,new(FenceX,0,32));
            var lamp = new GameObject("Fence Searchlight").AddComponent<Light>();
            lamp.type = LightType.Spot;
            lamp.transform.rotation = Quaternion.Euler(17,180,0);
            lamp.range = 55;
            lamp.spotAngle = 14;
            lamp.innerSpotAngle = 11;
            lamp.color = MaterialFactory.Tint("FFE7A6");
            lamp.intensity = 2400;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowBias = .03f;
            lamp.shadowNormalBias = .1f;
            var fenceLight = lamp.gameObject.AddComponent<SearchLight>();
            fenceLight.ConfigureTower(Beam(lamp,3),16,8);
            SavePrefab(lamp.gameObject,new(FenceX,9,30));
            BuildEscapeSquad(fenceLight);

            var tool = new GameObject("Bolt Cutters");
            AttachVisual(tool,VisualId.BoltCutters);
            SavePrefab(tool,new(FenceX-1.3f,.44f,0));
            var gate = Solid("Escape Fence",new(.3f,4.5f,3.6f));
            var area = Zone(gate,3.1f);
            area.center = new Vector3(-1.35f,.12f,0);
            AttachVisual(gate,VisualId.CuttableFence);
            var flash = Beacon(gate,"Snip",Color.white,2.5f);
            flash.transform.localPosition = new Vector3(-.32f,1.12f,-.4f);
            var exit = gate.AddComponent<FenceExit>();
            exit.Configure(flash);
            SavePrefab(gate,new(FenceX,0,0));
            exit.Link(tool.transform);
            PrefabUtility.RecordPrefabInstancePropertyModifications(exit);
        }

        // 탈옥 직후: 사이렌 → 경비대 3명이 손전등을 들고 숲 쪽으로 달려 나온다(숲 초입 눈 더미에 숨어서 피함).
        static void BuildEscapeSquad(SearchLight fenceLight)
        {
            var root = new GameObject("Escape Squad");
            var guards = new Transform[3];
            var beams = new Light[3];
            for (int i = 0; i < guards.Length; i++)
            {
                var guard = new GameObject("Squad Guard " + (i + 1));
                guard.transform.SetParent(root.transform,false);
                guard.transform.localPosition = new Vector3(150 - i * 2.4f,0,8);
                guard.transform.forward = Vector3.right;
                AttachVisual(guard,VisualId.Guard);
                guards[i] = guard.transform;
                var beam = new GameObject("Squad Flashlight " + (i + 1)).AddComponent<Light>();
                beam.transform.SetParent(root.transform,false);
                beam.type = LightType.Spot;
                beam.range = 40;
                beam.spotAngle = 8;
                beam.innerSpotAngle = 6;
                beam.color = MaterialFactory.Tint("FFE7A6");
                beam.intensity = 1650;
                beam.shadows = LightShadows.Soft;
                beam.gameObject.AddComponent<SearchLight>().ConfigureFlashlight();
                beams[i] = beam;
            }
            var sirens = new Light[2];
            var spots = new[] { new Vector3(FenceX,7,28), new Vector3(FenceX - 22,6,14) };
            for (int i = 0; i < sirens.Length; i++)
            {
                var siren = new GameObject("Prison Siren " + (i + 1)).AddComponent<Light>();
                siren.transform.SetParent(root.transform,false);
                siren.transform.localPosition = spots[i];
                siren.type = LightType.Point;
                siren.color = MaterialFactory.Tint("E07A5F");
                siren.range = 30;
                siren.intensity = 0;
                siren.enabled = false;
                sirens[i] = siren;
            }
            var squad = root.AddComponent<EscapeSquad>();
            squad.Configure(guards,beams,sirens,null);
            SavePrefab(root,Vector3.zero);
            // 장면 안의 감시탑 조명 참조는 프리팹 저장 뒤에 인스턴스에 연결한다.
            squad.Configure(guards,beams,sirens,fenceLight);
            PrefabUtility.RecordPrefabInstancePropertyModifications(squad);
        }

        static void Hint(string name, float x, Vector2 direction)
        {
            var root = new GameObject(name);
            var trigger = Zone(root,1.2f);
            trigger.size = new Vector3(1.2f,5,2);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            root.AddComponent<ControlHint>().Configure(direction);
            SavePrefab(root,new(x,0,0));
        }
    }
}
