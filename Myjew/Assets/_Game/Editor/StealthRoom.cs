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
        static BoxCollider Zone(GameObject root, float width, float depthOffset = 0)
        {
            var trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0,.12f,depthOffset);
            trigger.size = new Vector3(width,.24f,1);
            return trigger;
        }

        static void CreateNoiseRings()
        {
            const string path = "Assets/_Game/Materials/Ripple.mat";
            var ripple = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!ripple)
            {
                ripple = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(ripple,path);
            }
            new GameObject("Noise Rings").AddComponent<NoiseRings>().Configure(ripple);
        }

        static void BuildStealthTest()
        {
            CreateNoiseRings();
            Tree("PineA",-27.85f);
            Tree("PineB",-20.5f);
            Surface("TwigA",VisualId.Twig,SurfaceKind.Twig,-29.4f,.55f);
            Surface("TwigB",VisualId.Twig,SurfaceKind.Twig,-26,.55f);
            Surface("TwigC",VisualId.Twig,SurfaceKind.Twig,-19,.55f);
            Surface("FrozenPuddle",VisualId.FrozenPuddle,SurfaceKind.FrozenPuddle,-22.5f,2);
            Surface("MetalCan",VisualId.MetalCan,SurfaceKind.MetalCan,-17.5f,.45f);

            var snow = new GameObject("SnowDrift");
            Zone(snow,1.5f);
            snow.AddComponent<SnowDrift>();
            AttachVisual(snow,VisualId.SnowDrift);
            SavePrefab(snow,new(-24.6f,0,0));

            var meat = new GameObject("Meat");
            Zone(meat,1.1f);
            meat.AddComponent<PickupItem>();
            AttachVisual(meat,VisualId.Meat);
            SavePrefab(meat,new(-32.6f,0,0));

            PatrolPair("PatrolDog","DogHandler",-26.2f,10,1.1f,forest:false);
        }

        static void PatrolPair(string dogName,string handlerName,float x,float depth,float width,
            float alert = 1.5f,float grace = 0,float delay = 0,bool forest = true)
        {
            var patrol = Hound(dogName,x,depth,width,alert,grace,delay);
            // 숲의 개는 두 마리씩 다닌다(조련사는 한 명). 두 번째 개는 반 걸음 뒤에서 따로 귀를 기울인다.
            if (forest) Hound(dogName + " Mate",x - 1.5f,depth + .8f,width,alert,grace,delay + .25f);

            var handler = new GameObject(handlerName);
            handler.transform.forward = Vector3.right;
            var partner = handler.AddComponent<DogHandler>();
            AttachVisual(handler,VisualId.Handler);
            var light = new GameObject("Handler Flashlight").AddComponent<Light>();
            light.transform.SetParent(handler.transform,false);
            light.type = LightType.Spot;
            light.range = 45;
            light.spotAngle = 14;
            light.innerSpotAngle = 11;
            light.color = MaterialFactory.Tint("FFE7A6");
            light.intensity = 1500;
            light.shadows = LightShadows.Soft;
            if (forest)
            {
                partner.EnablePatrolLight();
                light.range = 24;
                light.intensity = 550;
                light.spotAngle = 12;
                light.innerSpotAngle = 9;
            }
            light.gameObject.AddComponent<SearchLight>().ConfigureFlashlight(forest ? Beam(light,3) : null);
            light.gameObject.SetActive(false);
            SavePrefab(handler,new(x+1,0,depth));
            partner.Link(patrol);
            PrefabUtility.RecordPrefabInstancePropertyModifications(partner);
        }

        static PatrolDog Hound(string name,float x,float depth,float width,float alert,float grace,float delay)
        {
            var dog = new GameObject(name);
            dog.transform.forward = Vector3.right;
            var patrol = dog.AddComponent<PatrolDog>();
            patrol.Configure(width,alert,grace,delay);
            AttachVisual(dog,VisualId.Dog);
            SavePrefab(dog,new(x,0,depth));
            return patrol;
        }

        static void Surface(string name, VisualId id, SurfaceKind kind, float x, float width)
        {
            var root = new GameObject(name);
            Zone(root,width);
            root.AddComponent<NoiseSurface>().Configure(kind);
            AttachVisual(root,id);
            SavePrefab(root,new(x,0,0));
        }

        static int treeVariant;
        static void Tree(string name, float x)
        {
            var root = new GameObject(name);
            var solid = root.AddComponent<BoxCollider>();
            solid.center = new Vector3(0,2,0);
            solid.size = new Vector3(1.6f,4,1.6f);
            Zone(root,1.06f,-1.2f);
            root.AddComponent<HideSpot>();
            AttachVisual(root,VisualId.Tree);
            SavePrefab(root,new(x,0,1.2f));
            var ground = new GameObject(name + "Ground");
            ground.layer = GameLayers.NoFootprint;
            Zone(ground,2);
            SavePrefab(ground,new(x,0,0));
        }

        static bool BuildStealthVisual(VisualId id, Transform v)
        {
            Transform Cube(string mat, Vector3 p, Vector3 size) => Shape(v,PrimitiveType.Cube,mat,p,size);
            Transform Ball(string mat, Vector3 p, Vector3 size) => Shape(v,PrimitiveType.Sphere,mat,p,size);
            switch (id)
            {
                case VisualId.Tree:
                    // 판정 줄기(굵기 1.6, 높이 4)는 그대로 두고, 그 위로 팀원 죽은 나무 가지를 올린다.
                    var trunk = Shape(v,PrimitiveType.Cylinder,"Trunk",new(0,2,0),new(1.6f,2,1.6f));
                    // 도형 잎(사각 나무)은 쓰지 않는다. 죽은 나무 모델이 없으면 굵은 줄기만 남는다.
                    DeadTree(v,treeVariant++,new(0,-.1f,0),10,treeVariant * 137 % 360,true);
                    var bark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/본토/DeadTree.mat");
                    if (bark) trunk.GetComponent<Renderer>().sharedMaterial = bark;
                    break;
                case VisualId.Twig:
                    Cube("Trunk",new(0,.06f,0),new(.82f,.09f,.09f)).localRotation = Quaternion.Euler(0,23,0);
                    Cube("Trunk",new(.1f,.08f,.1f),new(.46f,.07f,.07f)).localRotation = Quaternion.Euler(0,-45,0);
                    break;
                case VisualId.FrozenPuddle:
                    Ball("Ice",Vector3.zero,new(2,.09f,2));
                    for (int i=-1;i<=1;i++)
                        Cube("Snow",new(i*.45f,.048f,i*.2f),new(.49f,.01f,.04f))
                            .localRotation = Quaternion.Euler(0,30,0);
                    break;
                case VisualId.MetalCan:
                    Shape(v,PrimitiveType.Cylinder,"Icon",new(0,.17f,0),new(.34f,.25f,.34f))
                        .localRotation = Quaternion.Euler(0,0,90);
                    break;
                case VisualId.SnowDrift:
                    Ball("Snow",new(0,0,.15f),new(2.55f,2,1.8f));
                    Ball("Snow",new(.65f,0,-.2f),new(1.6f,1.25f,1.45f));
                    break;
                case VisualId.Meat:
                    Ball("Meat",new(0,.25f,0),new(.65f,.46f,.46f));
                    Cube("Icon",new(.34f,.26f,0),new(.46f,.14f,.15f));
                    break;
                case VisualId.Dog:
                    Cube("Dog",new(0,.66f,0),new(.53f,.56f,1.27f));
                    for(int i=-1;i<=1;i+=2)
                    for(int j=-1;j<=1;j+=2)
                        Cube("Trunk",new(.16f*i,.26f,.45f*j),new(.17f,.52f,.2f));
                    Cube("Dog",new(0,.86f,-.8f),new(.13f,.16f,.63f)).localRotation = Quaternion.Euler(32,0,0);
                    var head = new GameObject("DogHead").transform;
                    head.SetParent(v,false);
                    head.localPosition = new Vector3(0,1,.58f);
                    Shape(head,PrimitiveType.Cube,"Dog",Vector3.zero,new(.56f,.54f,.52f));
                    Shape(head,PrimitiveType.Cube,"Trunk",new(0,-.08f,.34f),new(.32f,.24f,.35f));
                    for(int i=-1;i<=1;i+=2)
                    {
                        Shape(head,PrimitiveType.Cube,"Trunk",new(.18f*i,.32f,0),new(.14f,.28f,.16f));
                        Shape(head,PrimitiveType.Sphere,"Icon",new(.2f*i,.07f,.26f),Vector3.one*.08f);
                    }
                    break;
                case VisualId.Guard:
                case VisualId.Handler:
                    Shape(v,PrimitiveType.Capsule,"Uniform",new(0,.86f,0),new(.78f,.86f,.78f));
                    Ball("Head",new(0,1.81f,0),Vector3.one*.54f);
                    Cube("Uniform",new(0,2.03f,.04f),new(.64f,.23f,.68f));
                    Cube("Trunk",new(0,1.27f,.48f),new(.23f,.22f,.56f));
                    Ball("Light",new(0,1.27f,.76f),Vector3.one*.21f);
                    break;
                default: return false;
            }
            return true;
        }
    }
}
