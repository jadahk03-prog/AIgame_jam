using LightEscape.Core;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Gimmicks;
using UnityEditor;
using UnityEngine;

namespace LightEscape.Editor
{
    internal static partial class LevelBuilder
    {
        // 개 떼 길목: 오두막 고기(x 264)를 줍고 나면 바로 x 274~278에 개 네 마리가 모여 있다.
        // 개들에게서 PackWatch 안으로 들어가면 바로 달려든다. 고기를 뒤로 던지면 PackLure 안의 개가 모두 먹으러 간다.
        const float PackWatch = 6.5f, PackLure = 22;
        static readonly Vector2[] PackDogs = { new(274,3.2f), new(275.4f,4.4f), new(276.8f,3.4f), new(278.2f,4.6f) };

        static void BuildForest()
        {
            Box("Forest Snow",new(256,-.5f,0),new(64,1,40),VisualId.SnowFloor);
            Decoration("Backdrop_Forest",VisualId.ForestBackdrop,Vector3.zero);
            new GameObject("Forest Fog").AddComponent<ForestAtmosphere>();
            foreach (int x in new[]{174,211,250,286})
                CreateCheckpoint("Forest Save " + x,new(x,.03f,0));

            foreach (int x in new[]{181,195,201,208,216,226,239,246,253,269,280,286})
                Tree("Pine " + x,x);
            // 177: 탈옥 직후 경비대를 피해 바로 숨는 숲 초입의 눈 더미.
            foreach (int x in new[]{177,190,198,223,231,242,266})
            {
                var snow = new GameObject("Drift " + x);
                Zone(snow,2.1f);
                snow.AddComponent<SnowDrift>();
                AttachVisual(snow,VisualId.SnowDrift);
                SavePrefab(snow,new(x,0,0));
            }
            Hint("Burrow Hint",175,Vector2.down);
            Hint("Snow Crossing",221,Vector2.down);

            // Keep the interaction volume on the walking line while scattering the twigs.
            var random = new System.Random(612);
            // 나뭇가지는 한 번에 하나씩만(연달아 두 개 놓지 않는다).
            foreach (float x in new[]{192.6f,206.5f,219,228})
            {
                var branch = new GameObject("Forest Twig " + Mathf.RoundToInt(x*100));
                float z = (float)random.NextDouble()*.54f-.27f;
                Zone(branch,.55f,-z);
                branch.AddComponent<NoiseSurface>().Configure(SurfaceKind.Twig);
                AttachVisual(branch,VisualId.Twig);
                branch.transform.rotation = Quaternion.Euler(0,random.Next(-65,50),0);
                SavePrefab(branch,new(x,0,z));
            }
            // 배경 레인(z 15)에서 넓게 오간다(좌우 각 6, 5).
            PatrolPair("Scout Dog","Scout Handler",197,15,6,3,1.1f,.6f);
            PatrolPair("Thicket Dog","Thicket Handler",233,15,5);

            Decoration("Hunter Cabin",VisualId.HuntingCabin,new(258,0,4));
            var meat = new GameObject("Hanging Meat");
            var pickup = Zone(meat,2.2f);
            pickup.center = Vector3.zero;
            pickup.size = new Vector3(2.2f,2.8f,1);
            meat.AddComponent<PickupItem>();
            AttachVisual(meat,VisualId.Meat);
            SavePrefab(meat,new(264,1.2f,0));

            // 개 떼 길목: 오두막 바로 뒤, 가까이 가면 달려드는 개 네 마리. 고기를 뒤쪽으로 던져 유인해야만 지나갈 수 있다.
            for (int i = 0; i < PackDogs.Length; i++)
            {
                var guard = Hound("Pack Dog " + (i + 1),PackDogs[i].x,PackDogs[i].y,.5f,1,0,0);
                guard.ConfigureGuard(PackWatch,PackLure);
                PrefabUtility.RecordPrefabInstancePropertyModifications(guard);
            }
            // 개 떼를 지나면 숲은 끝나고 바로 해안 비탈로 내려간다.
            foreach (int x in new[]{186,205,225,246,264,283})
            {
                var moon = new GameObject("Moon Shaft " + x).AddComponent<Light>();
                moon.type = LightType.Spot;
                moon.transform.SetPositionAndRotation(new(x,10,10),Quaternion.Euler(45,180,0));
                moon.color = MaterialFactory.Tint("B5D8FF");
                moon.range = 26;
                moon.intensity = 85;
                moon.spotAngle = 32;
                moon.innerSpotAngle = 14;
                moon.shadows = LightShadows.Soft;
            }

            float angle = Mathf.Atan2(4,28) * Mathf.Rad2Deg;
            var slope = new GameObject("Coastal Descent");
            slope.AddComponent<BoxCollider>().size = new Vector3(Mathf.Sqrt(800),1,40);
            slope.transform.rotation = Quaternion.Euler(0,0,-angle);
            AttachVisual(slope,VisualId.SnowFloor);
            SavePrefab(slope,new Vector3(302,-2,0)-slope.transform.up*.5f);
            // 해변은 x 330에서 끝나고 바다 구간의 부두로 이어진다 (단계 6).
            Box("Beach",new(323,-4.5f,0),new(14,1,40),VisualId.SnowFloor);
            Decoration("Shoreline",VisualId.Coast,new(320,-4,0));
            CoastDeadTrees();

            Physics.SyncTransforms();
            foreach (var handler in Object.FindObjectsByType<DogHandler>(FindObjectsSortMode.None))
                if (!handler.Partner) throw new System.InvalidOperationException(handler.name);
            foreach (int x in new[]{174,211,224,250,286,288,302,316,324})
            {
                float height = -4*Mathf.InverseLerp(288,316,x);
                if (!Physics.Raycast(new Vector3(x,3,0),Vector3.down,out var hit,9,~0,QueryTriggerInteraction.Ignore)
                    || Mathf.Abs(hit.point.y-height) > .03f ||
                    (height > 0 && hit.collider.gameObject.layer != GameLayers.NoFootprint))
                    throw new System.InvalidOperationException($"Forest ground check failed at {x}");
            }
        }

        // 숲이 끝난 해안 비탈(288~316)과 해변의 죽은 나무: 보기만 하는 배경(Background, 충돌체 없음).
        // 세 줄로 가까울수록 크고 듬성듬성, 멀수록 작고 촘촘하게. 해변 끝(바다 쪽 섬·등대 배경)은 비워 둔다.
        static void CoastDeadTrees()
        {
            var root = new GameObject("Coast Dead Trees");
            root.layer = GameLayers.Background;
            float Ground(float x) => -4 * Mathf.InverseLerp(288,316,x);
            var rows = new (float depth, float height, float[] xs)[]
            {
                (6,10,new[] {293.5f,305,314.5f}),
                (12,8.5f,new[] {290.5f,298,309.5f,319}),
                (19,7,new[] {292,296.5f,302,307,312,317.5f,322}),
            };
            int variant = 0;
            foreach (var (depth,height,xs) in rows)
                foreach (float x in xs)
                {
                    float z = depth + (variant * 7 % 5 - 2) * .5f;
                    float h = height + (variant * 5 % 4) * .5f;
                    var tree = DeadTree(root.transform,variant,new(x,Ground(x) - .2f,z),h,variant * 97 % 360,false);
                    if (tree) foreach (var part in tree.GetComponentsInChildren<Transform>()) part.gameObject.layer = GameLayers.Background;
                    variant++;
                }
            SavePrefab(root,Vector3.zero);
        }
    }
}
