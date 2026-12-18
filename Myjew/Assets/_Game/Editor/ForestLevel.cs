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
        static void BuildForest()
        {
            Box("Forest Snow",new(281,-.5f,0),new(114,1,40),VisualId.SnowFloor);
            Decoration("Backdrop_Forest",VisualId.ForestBackdrop,Vector3.zero);
            new GameObject("Forest Fog").AddComponent<ForestAtmosphere>();
            foreach (int x in new[]{174,211,250,293})
                CreateCheckpoint("Forest Save " + x,new(x,.03f,0));

            foreach (int x in new[]{181,195,201,208,216,226,239,246,253,269,280,286,301,305,319,332})
                Tree("Pine " + x,x);
            foreach (int x in new[]{190,198,223,231,242,266,274,278,295,308,315})
            {
                var snow = new GameObject("Drift " + x);
                Zone(snow,2.1f);
                snow.AddComponent<SnowDrift>();
                AttachVisual(snow,VisualId.SnowDrift);
                SavePrefab(snow,new(x,0,0));
            }
            Hint("Burrow Hint",188,Vector2.down);
            Hint("Snow Crossing",221,Vector2.down);
            foreach (int x in new[]{204,236,283})
            {
                Surface("Ice " + x,VisualId.FrozenPuddle,SurfaceKind.FrozenPuddle,x,2);
                Hint("Jump " + x,x-3.6f,Vector2.up);
            }

            // Keep the interaction volume on the walking line while scattering the twigs.
            var random = new System.Random(612);
            foreach (float x in new[]{192.6f,218.3f,219.5f,225.1f,227.8f,228.65f,276.1f,311.4f,313.25f})
            {
                var branch = new GameObject("Forest Twig " + Mathf.RoundToInt(x*100));
                float z = (float)random.NextDouble()*.54f-.27f;
                Zone(branch,.55f,-z);
                branch.AddComponent<NoiseSurface>().Configure(SurfaceKind.Twig);
                AttachVisual(branch,VisualId.Twig);
                branch.transform.rotation = Quaternion.Euler(0,random.Next(-65,50),0);
                SavePrefab(branch,new(x,0,z));
            }
            PatrolPair("Scout Dog","Scout Handler",197,15,1.6f,3,1.1f,.6f);
            PatrolPair("Thicket Dog","Thicket Handler",233,15,1);

            Decoration("Hunter Cabin",VisualId.HuntingCabin,new(258,0,4));
            var meat = new GameObject("Hanging Meat");
            var pickup = Zone(meat,2.2f);
            pickup.center = Vector3.zero;
            pickup.size = new Vector3(2.2f,2.8f,1);
            meat.AddComponent<PickupItem>();
            AttachVisual(meat,VisualId.Meat);
            SavePrefab(meat,new(264,1.2f,0));
            PatrolPair("Cabin Dog","Cabin Handler",278,15,1.5f);
            PatrolPair("Coast Dog A","Coast Handler A",314,14,.65f,1.5f,0,.65f);
            PatrolPair("Coast Dog B","Coast Handler B",316,15,.65f,1.5f,0,.65f);
            var rock = Solid("Coast Ledge",new(7,.85f,3));
            AttachVisual(rock,VisualId.Rock);
            SavePrefab(rock,new(324,0,0));
            foreach (int x in new[]{186,205,225,246,264,283,307,331})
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
            SavePrefab(slope,new Vector3(352,-2,0)-slope.transform.up*.5f);
            Box("Beach",new(383,-4.5f,0),new(34,1,40),VisualId.SnowFloor);
            Decoration("Shoreline",VisualId.Coast,new(370,-4,0));
            var end = Solid("Beach End",new(1,8,4));
            SavePrefab(end,new(375,-4,0));

            Physics.SyncTransforms();
            foreach (var handler in Object.FindObjectsByType<DogHandler>(FindObjectsSortMode.None))
                if (!handler.Partner) throw new System.InvalidOperationException(handler.name);
            foreach (int x in new[]{174,211,224,250,293,324,338,352,366,374})
            {
                float height = x == 324 ? .85f : -4*Mathf.InverseLerp(338,366,x);
                if (!Physics.Raycast(new Vector3(x,3,0),Vector3.down,out var hit,9,~0,QueryTriggerInteraction.Ignore)
                    || Mathf.Abs(hit.point.y-height) > .03f ||
                    (height > 0 && hit.collider.gameObject.layer != GameLayers.NoFootprint))
                    throw new System.InvalidOperationException($"Forest ground check failed at {x}");
            }
        }
    }
}
