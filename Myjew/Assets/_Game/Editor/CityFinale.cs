using LightEscape.Core;
using LightEscape.Gimmicks;
using LightEscape.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    // 도시 마지막: 헬기 옥상 B → 널빤지 → 팀원 옥상 건물 1 → 널빤지·배관 → 건물 2(옥탑방)
    // → 위층 실내(팀원 연출 그대로) → 사다리 아래 통로 끝 → 바깥 계단으로 거리까지 내려가며 암전.
    // 팀원 프리팹(골목 옥상, 위층)은 장면에 풀어서 놓고, 앞쪽 건물 2개만 남긴다(골목·창고 순간이동·나머지 건물 삭제).
    internal static partial class LevelBuilder
    {
        const string TeamRoofPrefab = "Assets/_Game/골목옥상/골목 옥상.prefab";
        const string TeamUpperPrefab = "Assets/_Game/위층/위층.prefab";
        // 팀원 프리팹 원래 자리: 건물 1 왼쪽 679, 옥상 높이 5.98 → 옥상 B 바로 옆(581), 같은 높이(RoofTop)로 옮긴다.
        static readonly Vector3 TeamShift = new(TeamRoofStart - 679,RoofTop - 5.98f,0);
        const float TeamKeepMin = TeamRoofStart - 2, TeamKeepMax = TeamRoofStart + 49;   // 건물 1·2가 있는 x 범위
        const float B1End = TeamRoofStart + 30, B2Start = TeamRoofStart + 33, B2End = TeamRoofStart + 47, B2Top = RoofTop + 4;
        const float UpperX = B2Start + 5;                     // 옥탑방(계단실 문) 자리
        const float PassageLength = 48;                       // 위층 아래 통로 끝(위층 기준)

        static void Plank(string name, float from, float to, float top)
        {
            var root = Solid(name,new(to - from,.12f,.9f));
            var board = Shape(root.transform,PrimitiveType.Cube,"Raft",new(0,.06f,0),new(to - from,.12f,.9f));
            board.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            foreach (float z in new[] {-.3f,.3f})
                Shape(root.transform,PrimitiveType.Cube,"Trunk",new(0,.125f,z),new(to - from,.015f,.06f));
            SavePrefab(root,new((from + to) * .5f,top - .12f,0));
        }

        internal static void PlaceTeamRooftops()
        {
            foreach (var name in new[] {"도시 끝 창고","골목 옥상","위층","배관 안내","City Finale","Pipe Hint","Plank B1","Ending Bus Stop"})
            {
                var old = GameObject.Find(name);
                if (old) Object.DestroyImmediate(old);
            }
            var roofAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TeamRoofPrefab);
            var upperAsset = AssetDatabase.LoadAssetAtPath<GameObject>(TeamUpperPrefab);
            if (!roofAsset || !upperAsset)
            {
                Debug.LogWarning("[Light Escape] 팀원 옥상/위층 프리팹이 없어 도시 마지막 구간을 잇지 못함");
                return;
            }

            // ── 팀원 옥상: 앞쪽 건물 2개만 남긴다 ──
            var roof = (GameObject)PrefabUtility.InstantiatePrefab(roofAsset);
            PrefabUtility.UnpackPrefabInstance(roof,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            roof.transform.position += TeamShift;
            // 순간이동·카메라 전환을 하던 구역 스크립트는 쓰지 않는다(옥상 B에서 그대로 걸어 들어간다).
            foreach (var zone in roof.GetComponents<RooftopZone>()) Object.DestroyImmediate(zone);
            var always = roof.transform.Find("항상 있는 바닥");
            if (always) Object.DestroyImmediate(always.gameObject);
            var content = roof.transform.Find("내용");
            content.gameObject.SetActive(true);
            foreach (var name in new[] {"시작 골목","첫 배관","기운 지붕","기중기","철골 탑","타는 사슬","빨간 신호등",
                         "흐린 하늘빛","화면 효과"})
                DestroyChildren(content,name);
            // 아래 거리(사람들·경찰차)는 원래 높이(도시 지면 G)를 지킨다.
            foreach (Transform child in content)
                if (child.name is "아래 길" or "사람들" or "경찰차")
                    child.position -= Vector3.up * TeamShift.y;
            var top = content.Find("옥상");
            var fall = top.Find("떨어지면 잡힘");
            var end = top.Find("끝 벽");
            for (int i = top.childCount - 1; i >= 0; i--)
            {
                var child = top.GetChild(i);
                if (child == fall || child == end) continue;
                if (child.position.x < TeamKeepMin || child.position.x > TeamKeepMax) Object.DestroyImmediate(child.gameObject);
                // 건물 관통 방지: 벽 상자에도 충돌판(옥상 바닥판만 있던 문제)
                else if ((child.name == "건물 앞" || child.name == "건물 뒤") && !child.GetComponent<Collider>())
                    child.gameObject.AddComponent<BoxCollider>();
            }
            // 떨어지면 잡히는 구간은 남긴 건물 사이만, 끝 벽은 건물 2 오른쪽 끝
            if (fall) fall.position = new Vector3((TeamKeepMin + TeamKeepMax) * .5f,fall.position.y,0);
            if (fall && fall.TryGetComponent<BoxCollider>(out var pit)) pit.size = new Vector3(TeamKeepMax - TeamKeepMin,pit.size.y,pit.size.z);
            if (end) end.position = new Vector3(B2End + .6f,B2Top + 6,0);
            var props = content.Find("옥상 물건");
            if (props)
                for (int i = props.childCount - 1; i >= 0; i--)
                {
                    var child = props.GetChild(i);
                    if (child.GetComponent<LineRenderer>()) continue;
                    if (child.position.x < TeamKeepMin || child.position.x > TeamKeepMax) Object.DestroyImmediate(child.gameObject);
                }
            // 지운 건물로 이어지던 전선
            foreach (var line in content.GetComponentsInChildren<LineRenderer>(true))
            {
                bool outside = false;
                for (int i = 0; i < line.positionCount && !outside; i++)
                {
                    var p = line.useWorldSpace ? line.GetPosition(i) : line.transform.TransformPoint(line.GetPosition(i));
                    outside = p.x < TeamKeepMin || p.x > TeamKeepMax;
                }
                if (outside) Object.DestroyImmediate(line.gameObject);
            }
            // 뒤쪽 배경: 거대한 하늘 판(바다 구간까지 밝게 덮음)과 남긴 건물 밖의 배경 건물(헬기 옥상 사이 "성냥갑")은 지운다.
            var backdrop = content.Find("뒤 건물");
            if (backdrop)
                for (int i = backdrop.childCount - 1; i >= 0; i--)
                {
                    var child = backdrop.GetChild(i);
                    if (child.name == "하늘" || child.position.x < TeamKeepMin || child.position.x > TeamKeepMax)
                        Object.DestroyImmediate(child.gameObject);
                }
            // 헬기 옥상 구간 아래 거리에도 사람들(배경)을 깐다. 항구·바다 쪽과 마지막 계단 쪽에는 사람이 없게 범위를 자른다.
            var crowd = content.Find("사람들");
            if (crowd)
            {
                var copy = Object.Instantiate(crowd.gameObject,crowd.parent);
                copy.name = "사람들 (헬기 옥상 아래)";
                copy.transform.position = crowd.position + Vector3.left * 62;
                TrimCrowd(copy.transform,RoofAStart - 2,TeamRoofStart - 1);
                TrimCrowd(crowd,TeamRoofStart - 8,TeamKeepMax + 8);
                PoliceCrowd(copy.transform);
                PoliceCrowd(crowd);
            }
            for (int i = content.childCount - 1; i >= 0; i--)
                if (content.GetChild(i).name == "경찰차" && content.GetChild(i).position.x > TeamKeepMax + 8)
                    Object.DestroyImmediate(content.GetChild(i).gameObject);
            int cars = 0;
            foreach (Transform child in content)
                if (child.name == "경찰차" && cars < 2 && child.position.x < TeamKeepMax)
                {
                    var copy = Object.Instantiate(child.gameObject,content);
                    copy.name = "경찰차 (헬기 옥상 아래)";
                    copy.transform.position = child.position + Vector3.left * (cars == 0 ? 52 : 38);
                    cars++;
                }

            // ── 옥탑방 + 위층 실내: 건물 2 위로 옮긴다 ──
            var upper = (GameObject)PrefabUtility.InstantiatePrefab(upperAsset);
            PrefabUtility.UnpackPrefabInstance(upper,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            upper.transform.position = new Vector3(UpperX,B2Top,0);
            var passage = upper.transform.Find("내용/아래 통로");
            if (passage)
            {
                // 통로 끝을 막던 벽을 치우고, 통로를 계단 시작점(PassageLength)까지만 남긴다.
                foreach (var t in passage.GetComponentsInChildren<Transform>(true))
                    if (t && t.name == "통로 오른쪽") Object.DestroyImmediate(t.gameObject);
                foreach (var t in passage.GetComponentsInChildren<Transform>(true))
                {
                    if (!t || t == passage) continue;
                    // 철망 바닥은 통로 전체(24~80)를 덮는 한 덩어리 모델: 24~48만 남도록 가로로 줄인다(버스와 겹치지 않게).
                    if (t.name == "철망 바닥" && t.parent == passage)
                    {
                        const float k = (PassageLength - 24) / 56f;
                        var at = t.localPosition;
                        t.localPosition = new Vector3(24 * (1 - k),at.y,at.z);
                        var size = t.localScale;
                        t.localScale = new Vector3(size.x * k,size.y,size.z);
                        continue;
                    }
                    var local = passage.InverseTransformPoint(t.position);
                    var s = t.localScale;
                    if (s.x > 20) { t.position = passage.TransformPoint(new Vector3(36,local.y,local.z)); s.x = 24; t.localScale = s; }
                    else if (s.y > 20) { t.position = passage.TransformPoint(new Vector3(36,local.y,local.z)); s.y = 24; t.localScale = s; }
                    else if (local.x > PassageLength + .5f && t.childCount == 0) Object.DestroyImmediate(t.gameObject);
                }
            }
            var floor = upper.GetComponent<UpperFloorZone>();
            var so = new SerializedObject(floor);
            so.FindProperty("enterX").floatValue = UpperX + .3f;
            so.FindProperty("leaveX").floatValue = UpperX - 1.5f;
            so.FindProperty("endX").floatValue = 1e6f;      // 끝은 바깥 계단 아래 City Exit이 맡는다
            so.FindProperty("hideWhileInside").objectReferenceValue = content.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();

            // ── 이음새: 건물 1 → 2 널빤지, 배관 안내, 마지막 바깥 계단·거리·출구 ──
            Plank("Plank B1",B1End - .3f,B2Start,RoofTop);
            CityHint("Pipe Hint",new(B1End - 1.6f,RoofTop,0),Vector2.up);
            var finale = new GameObject("City Finale");
            float startX = UpperX + PassageLength, startY = B2Top - 9.03f;
            float drop = startY - G, run = drop * 2;
            var slope = new GameObject("Finale Stairs");
            slope.transform.SetParent(finale.transform,false);
            slope.AddComponent<BoxCollider>().size = new Vector3(Mathf.Sqrt(run * run + drop * drop),.4f,3);
            slope.transform.rotation = Quaternion.Euler(0,0,-Mathf.Atan2(drop,run) * Mathf.Rad2Deg);
            slope.transform.position = new Vector3(startX + run * .5f,(startY + G) * .5f,0) - slope.transform.up * .2f;
            int steps = Mathf.CeilToInt(run / .5f);
            for (int i = 0; i < steps; i++)
            {
                float y = startY - drop * (i + .5f) / steps;
                Shape(finale.transform,PrimitiveType.Cube,"Wall",new(startX + .5f * i + .25f,y - .1f,0),new(.5f,.2f,2.4f));
                Shape(finale.transform,PrimitiveType.Cube,"Snow",new(startX + .5f * i + .2f,y + .01f,.1f),new(.4f,.03f,2f));
            }
            // 계단 아래 길: 버스가 떠나갈 만큼 길게
            var ground = Shape(finale.transform,PrimitiveType.Cube,"Asphalt",new(startX + run + 55,G - .5f,0),new(114,1,10));
            ground.gameObject.AddComponent<BoxCollider>();
            // 엔딩: 계단을 내려 조금 걸으면(약 6) 서 있는 버스 뒤에 매달려 떠나는 컷신
            float busRear = startX + run + 9;
            var bus = BuildBus(finale.transform,new Vector3(busRear,G,1.55f));
            // 버스 정류장 하나(배경): 계단과 버스 사이, 엄폐물 레인 뒤쪽
            Decoration("Ending Bus Stop",VisualId.BusStop,new(busRear - 5.6f,G,1.1f));
            var grip = new GameObject("Bus Grip").transform;
            grip.SetParent(bus,false);
            grip.localPosition = new Vector3(-.42f,.55f,-1.0f);
            var ride = new GameObject("Bus Ride");
            ride.transform.SetParent(finale.transform,false);
            var trigger = ride.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.size = new Vector3(1.5f,4,3);
            trigger.center = Vector3.up * 2;
            var body = ride.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            ride.AddComponent<BusRide>().Configure(bus,grip);
            ride.transform.position = new Vector3(busRear - 3,G,0);
            var wall = new GameObject("Finale End Wall");
            wall.transform.SetParent(finale.transform,false);
            wall.AddComponent<BoxCollider>().size = new Vector3(1,8,4);
            wall.transform.position = new Vector3(busRear - 1.2f,G + 4,0);
            SavePrefab(finale,Vector3.zero);
        }

        // 엔딩 버스(기본 도형). 원점 = 뒤쪽 범퍼 아래, +x가 앞. 뒤에 사다리와 빨간 미등.
        static Transform BuildBus(Transform parent, Vector3 rear)
        {
            var bus = new GameObject("Ending Bus").transform;
            bus.SetParent(parent,false);
            bus.position = rear;
            void Part(string mat, Vector3 at, Vector3 size, PrimitiveType type = PrimitiveType.Cube, Vector3 euler = default)
            {
                var p = Shape(bus,type,mat,at,size);
                p.localRotation = Quaternion.Euler(euler);
            }
            const float length = 11, height = 3, width = 2.5f;
            // 팀원 버스 모델이 있으면 그걸 쓰고, 없으면 아래 도형 버스.
            if (!ModelBus(bus))
            {
            Part("Uniform",new(length * .5f,.45f + height * .5f,0),new(length,height,width));
            Part("Snow",new(length * .5f,.47f + height,0),new(length - .2f,.08f,width - .1f));
            Part("Night",new(length * .5f,.35f,0),new(length - .3f,.3f,width - .2f));
            for (float x = 1.4f; x < length - 1; x += 1.55f)
                Part("Glow",new(x,2.4f,-width * .5f - .01f),new(1.2f,.85f,.03f));
            Part("Glow",new(length - .02f,2.2f,0),new(.03f,1.1f,2f));
            Part("Night",new(-.01f,2.3f,0),new(.03f,1f,1.8f));
            foreach (float z in new[] {-.95f,.95f})
            {
                Part("SirenRed",new(-.02f,1f,z),new(.04f,.3f,.25f));
                foreach (float x in new[] {2.2f,length - 2.2f})
                    Part("Hair",new(x,.45f,z * 1.3f),new(.9f,.15f,.9f),PrimitiveType.Cylinder,new(90,0,0));
            }
            }
            // 뒤쪽 사다리(주인공이 매달리는 곳, 카메라 쪽 모서리)
            foreach (float z in new[] {-1.25f,-.75f})
                Part("Trunk",new(-.12f,1.9f,z),new(.05f,2.6f,.05f));
            for (float y = .8f; y < 3.3f; y += .4f)
                Part("Trunk",new(-.12f,y,-1f),new(.05f,.04f,.5f));
            var tail = new GameObject("Bus Tail Light").AddComponent<Light>();
            tail.transform.SetParent(bus,false);
            tail.transform.localPosition = new Vector3(-.6f,1,0);
            tail.type = LightType.Point;
            tail.color = MaterialFactory.Tint("E05A50");
            tail.range = 4;
            tail.intensity = 3;
            foreach (var r in bus.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            return bus;
        }

        // 버스 모델(Assets/_Game/모델/버스/버스.prefab)을 도형 버스 자리에 맞춘다: 긴 쪽이 +x(앞), 뒤 범퍼가 원점, 바닥이 y 0.
        // 앞뒤가 거꾸로 보이면 BusModelYaw를 90 ↔ -90으로 바꾼다.
        const float BusModelYaw = 90;
        static bool ModelBus(Transform bus)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/모델/버스/버스.prefab");
            if (!prefab) return false;
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            model.name = "Bus Model";
            var t = model.transform;
            t.SetParent(bus,false);
            Bounds Measure()
            {
                var renderers = model.GetComponentsInChildren<Renderer>();
                var b = new Bounds(t.position,Vector3.zero);
                for (int i = 0; i < renderers.Length; i++)
                    if (i == 0) b = renderers[i].bounds; else b.Encapsulate(renderers[i].bounds);
                b.center -= bus.position;
                return b;
            }
            if (model.GetComponentsInChildren<Renderer>().Length == 0) { Object.DestroyImmediate(model); return false; }
            var size = Measure().size;
            if (size.z > size.x) t.localRotation = Quaternion.Euler(0,BusModelYaw,0) * t.localRotation;
            size = Measure().size;
            // 폭 2.6, 높이 3.5를 넘지 않게 같은 비율로 맞춘다.
            t.localScale *= Mathf.Min(2.6f / Mathf.Max(.01f,size.z),3.5f / Mathf.Max(.01f,size.y));
            var bounds = Measure();
            t.localPosition += new Vector3(-bounds.min.x,-bounds.min.y,-bounds.center.z);
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return true;
        }

        // 걸어 다니는 사람들을 x 범위(월드) 안으로만: 밖의 사람은 지우고, 오가는 범위도 그 안으로 묶는다.
        static void TrimCrowd(Transform crowd, float from, float to)
        {
            for (int i = crowd.childCount - 1; i >= 0; i--)
            {
                float x = crowd.GetChild(i).position.x;
                if (x < from || x > to) Object.DestroyImmediate(crowd.GetChild(i).gameObject);
            }
            var walker = crowd.GetComponent<StreetCrowd>();
            if (!walker) return;
            var so = new SerializedObject(walker);
            var people = so.FindProperty("people");
            for (int i = people.arraySize - 1; i >= 0; i--)
                if (!people.GetArrayElementAtIndex(i).FindPropertyRelative("body").objectReferenceValue)
                    people.DeleteArrayElementAtIndex(i);
            so.FindProperty("minX").floatValue = from - crowd.position.x;
            so.FindProperty("maxX").floatValue = to - crowd.position.x;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 군중 한 사람 한 사람을 경찰 모델 겉모습으로 바꾼다(도형 몸은 숨김). 경찰 기능은 없고 걷기 동작만 한다.
        static void PoliceCrowd(Transform crowd)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/모델/경찰/경찰.prefab");
            var walker = crowd.GetComponent<StreetCrowd>();
            if (!prefab || !walker) return;
            var people = new SerializedObject(walker).FindProperty("people");
            for (int i = 0; i < people.arraySize; i++)
            {
                var item = people.GetArrayElementAtIndex(i);
                var body = item.FindPropertyRelative("body").objectReferenceValue as Transform;
                if (!body) continue;
                float speed = item.FindPropertyRelative("speed").floatValue;
                foreach (var r in body.GetComponentsInChildren<Renderer>()) r.enabled = false;
                var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                model.name = "Police Look";
                model.transform.SetParent(body,false);
                model.transform.localPosition = Vector3.zero;
                if (speed != 0) model.transform.rotation = Quaternion.LookRotation(speed > 0 ? Vector3.right : Vector3.left);
                foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                foreach (var t in model.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = body.gameObject.layer;
                if (!body.GetComponent<ModelWalk>()) body.gameObject.AddComponent<ModelWalk>();
            }
        }

        static void DestroyChildren(Transform parent, string name)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
                if (parent.GetChild(i).name == name) Object.DestroyImmediate(parent.GetChild(i).gameObject);
        }
    }
}
