using LightEscape.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    // 단계 7 도시의 기본 도형 겉모습. 판정 콜라이더 밖으로 나가는 장식은 그림자를 끈다(보이는 그림자 = 판정 그림자).
    internal static partial class LevelBuilder
    {
        static bool BuildCityVisual(VisualSlot slot, Transform v)
        {
            Transform Block(string mat, Vector3 at, Vector3 size, bool shadow = true)
            {
                var part = Shape(v,PrimitiveType.Cube,mat,at,size);
                if (!shadow) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }
            Transform Round(PrimitiveType type, string mat, Vector3 at, Vector3 size, bool shadow = false)
            {
                var part = Shape(v,type,mat,at,size);
                if (!shadow) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }
            var box = slot.GetComponent<BoxCollider>();
            var size = box && !box.isTrigger ? box.size : Vector3.one;
            if (box && box.isTrigger)
                foreach (var collider in slot.GetComponents<BoxCollider>())
                    if (!collider.isTrigger) { size = collider.size; break; }
            float w = size.x, h = size.y, d = size.z, front = -d * .5f;

            switch (slot.Id)
            {
                case VisualId.CityGround:
                    Block("Snow",box.center,box.size);
                    // 카메라 쪽의 낮은 눈 둔덕(판정 없음)
                    var rng = new System.Random(77);
                    for (float x = -24; x < 24; x += 5 + (float)rng.NextDouble() * 4)
                        Round(PrimitiveType.Sphere,"Snow",new(x,0,-34 + (float)rng.NextDouble() * 3),
                            new(4 + (float)rng.NextDouble() * 3,.9f,2.2f));
                    return true;

                case VisualId.ClearedPath:
                    // 눈을 치운 젖은 길: 발자국이 남지 않는다.
                    Block("Asphalt",new(0,.012f,0),new(box.size.x,.02f,box.size.z),false);
                    Block("SnowShade",new(0,.02f,box.size.z * .5f),new(box.size.x,.04f,.12f),false);
                    Block("SnowShade",new(0,.02f,-box.size.z * .5f),new(box.size.x,.04f,.12f),false);
                    return true;

                case VisualId.Car:
                    // 주차된 승용차. 높이 1.4 = 숙여야 숨는다.
                    Block("Uniform",new(0,.5f,0),new(w,.62f,d));
                    Block("Uniform",new(-.15f,1.08f,0),new(w * .56f,.56f,d * .9f));
                    Block("Night",new(-.15f,1.1f,front * .91f),new(w * .5f,.38f,.02f),false);
                    Block("Snow",new(-.15f,1.375f,0),new(w * .55f,.05f,d * .88f),false);
                    Block("Snow",new(w * .33f,.83f,0),new(w * .3f,.04f,d * .9f),false);
                    foreach (float x in new[] {-w * .32f,w * .32f})
                    foreach (float z in new[] {front + .12f,-front - .12f})
                        Round(PrimitiveType.Cylinder,"Trunk",new(x,.24f,z),new(.5f,.1f,.5f))
                            .localRotation = Quaternion.Euler(90,0,0);
                    Block("Glow",new(w * .5f - .02f,.55f,front * .6f),new(.04f,.12f,.25f),false);
                    return true;

                case VisualId.Dumpster:
                    Block("Raft",new(0,h * .45f,0),new(w,h * .9f,d * .92f));
                    Block("Trunk",new(0,h * .93f,0),new(w + .06f,h * .08f,d));
                    Block("Snow",new(0,h + .03f,0),new(w * .95f,.06f,d * .9f),false);
                    Block("Trunk",new(0,h * .55f,front * .93f),new(w * .9f,.06f,.02f),false);
                    return true;

                case VisualId.Doorway:
                    // 건물 현관: 오목한 문 안쪽에 서면 서 있어도 가려진다.
                    Block("Wall",new(0,h * .5f,0),new(w,h,d));
                    Block("Night",new(0,h * .4f,front - .005f),new(w * .55f,h * .78f,.02f),false);
                    Block("Trunk",new(0,h * .4f,front - .02f),new(w * .62f,.06f,.04f),false);
                    Block("Snow",new(0,h + .04f,0),new(w + .1f,.08f,d + .1f),false);
                    Block("SnowShade",new(0,.06f,front - .25f),new(w * .8f,.12f,.5f),false);
                    Round(PrimitiveType.Sphere,"Glow",new(0,h * .88f,front - .08f),Vector3.one * .16f);
                    return true;

                case VisualId.CargoCrate:
                    Block("Trunk",new(0,h * .25f,0),new(w,h * .5f,d));
                    Block("Wall",new(w * .05f,h * .75f,0),new(w * .9f,h * .5f,d * .95f));
                    Block("SnowShade",new(0,h * .5f,front - .005f),new(w,.05f,.02f),false);
                    Block("Snow",new(w * .05f,h + .03f,0),new(w * .85f,.06f,d * .9f),false);
                    return true;

                case VisualId.Lamp:
                    Round(PrimitiveType.Cylinder,"Trunk",new(0,2.25f,0),new(.14f,2.25f,.14f));
                    Block("Trunk",new(0,4.45f,-.35f),new(.08f,.08f,.8f),false);
                    Round(PrimitiveType.Sphere,"Glow",new(0,4.35f,-.72f),new(.32f,.2f,.32f));
                    Block("Snow",new(0,4.52f,-.35f),new(.1f,.04f,.8f),false);
                    return true;

                case VisualId.BusStop:
                    foreach (float x in new[] {-1.6f,1.6f})
                        Block("Trunk",new(x,1.15f,.6f),new(.1f,2.3f,.1f),false);
                    Block("Ice",new(0,1.3f,.65f),new(3.3f,1.7f,.05f),false);
                    Block("Trunk",new(0,2.33f,.2f),new(3.6f,.08f,1.1f),false);
                    Block("Snow",new(0,2.4f,.2f),new(3.5f,.08f,1.05f),false);
                    Block("Trunk",new(0,.5f,.42f),new(2.6f,.08f,.36f),false);
                    Round(PrimitiveType.Cylinder,"Trunk",new(2.2f,1.25f,.1f),new(.07f,1.25f,.07f));
                    Round(PrimitiveType.Cylinder,"Icon",new(2.2f,2.55f,.1f),new(.55f,.03f,.55f))
                        .localRotation = Quaternion.Euler(90,0,0);
                    return true;

                case VisualId.Citizen:
                case VisualId.PhoneCitizen:
                    Round(PrimitiveType.Capsule,"Uniform",new(0,.84f,0),new(.72f,.84f,.66f));
                    Round(PrimitiveType.Sphere,"Head",new(0,1.76f,0),Vector3.one * .5f);
                    Round(PrimitiveType.Sphere,"SnowShade",new(0,1.95f,-.02f),new(.52f,.3f,.52f));
                    Block("Stripe",new(0,1.45f,0),new(.6f,.14f,.56f),false);
                    if (slot.Id == VisualId.PhoneCitizen)
                    {
                        Block("Uniform",new(.12f,1.25f,.3f),new(.14f,.14f,.4f),false);
                        Block("Glow",new(.12f,1.33f,.52f),new(.1f,.16f,.03f),false)
                            .localRotation = Quaternion.Euler(-35,0,0);
                    }
                    return true;

                case VisualId.Police:
                    Round(PrimitiveType.Capsule,"Uniform",new(0,.86f,0),new(.8f,.86f,.78f));
                    Round(PrimitiveType.Sphere,"Head",new(0,1.8f,0),Vector3.one * .52f);
                    Block("Night",new(0,2.04f,.03f),new(.62f,.14f,.66f),false);
                    Block("Night",new(0,1.98f,.32f),new(.5f,.04f,.22f),false);
                    Block("Icon",new(0,2.04f,.35f),new(.12f,.1f,.02f),false);
                    Block("Night",new(0,.95f,0),new(.84f,.1f,.8f),false);
                    Block("Trunk",new(0,1.27f,.48f),new(.2f,.2f,.5f),false);
                    Round(PrimitiveType.Sphere,"Light",new(0,1.27f,.74f),Vector3.one * .2f);
                    return true;

                case VisualId.PoliceCar:
                    // 순찰차는 판정 콜라이더(1.9 x 1.5 x 4.3)가 있어 몸통이 그림자를 드리운다. 앞쪽(+z)이 차 머리.
                    Block("Night",new(0,.55f,0),new(1.9f,.7f,4.3f));
                    Block("Night",new(0,1.15f,-.25f),new(1.7f,.55f,2.2f));
                    Block("Prisoner",new(0,.62f,-.25f),new(1.92f,.34f,1.6f),false);
                    Block("Snow",new(0,1.45f,-.25f),new(1.6f,.05f,2.1f),false);
                    Block("Night",new(0,1.18f,.86f),new(1.5f,.4f,.02f),false);
                    Block("SirenRed",new(-.38f,1.55f,-.1f),new(.5f,.14f,.3f),false);
                    Block("SirenBlue",new(.38f,1.55f,-.1f),new(.5f,.14f,.3f),false);
                    foreach (float x in new[] {-.62f,.62f})
                        Block("Glow",new(x,.62f,2.16f),new(.36f,.16f,.03f),false);
                    foreach (float x in new[] {-.92f,.92f})
                    foreach (float z in new[] {-1.35f,1.35f})
                        Round(PrimitiveType.Cylinder,"Trunk",new(x,.28f,z),new(.55f,.1f,.55f))
                            .localRotation = Quaternion.Euler(0,0,90);
                    return true;

                case VisualId.Building:
                    // 거리 뒤편 집 줄은 버스 정류장 거리와 함께 없앴다(순찰차·경찰을 가리지 않게).
                    return true;

                case VisualId.CityBackdrop:
                    CitySkyline(v);
                    return true;

                default: return false;
            }
        }

        // 먼 실루엣: 눈 덮인 지붕, 굴뚝 연기, 창문 불빛. 거리(뒤 z 30~50)와 골목(뒤 x 495~520) 양쪽.
        static void CitySkyline(Transform v)
        {
            var rng = new System.Random(808);
            float R() => (float)rng.NextDouble();
            Transform Part(string mat, Vector3 at, Vector3 size)
            {
                var part = Shape(v,PrimitiveType.Cube,mat,at,size);
                part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }
            void Roof(Vector3 at, float width, float height, bool alongX)
            {
                var size = alongX ? new Vector3(width,height,5) : new Vector3(5,height,width);
                Part("Night",at + Vector3.up * height * .5f,size);
                var roof = Part("SnowShade",at + Vector3.up * (height + .6f),
                    alongX ? new Vector3(width * .95f,1.2f,3.6f) : new Vector3(3.6f,1.2f,width * .95f));
                roof.localRotation = Quaternion.Euler(alongX ? 0 : 45,0,alongX ? 45 : 0);
                roof.localScale = alongX ? new Vector3(width * .95f,2.2f,2.2f) : new Vector3(2.2f,2.2f,width * .95f);
                if (R() > .4f)
                {
                    var face = alongX ? Vector3.back * 2.55f : Vector3.right * 2.55f;
                    Part("Glow",at + Vector3.up * (height * .55f) + face + (alongX ? Vector3.right : Vector3.forward) * (R() - .5f) * width * .6f,
                        alongX ? new Vector3(.9f,.7f,.05f) : new Vector3(.05f,.7f,.9f));
                }
                if (R() > .55f) Smoke(at + Vector3.up * (height + 2.2f));
            }
            for (float x = 492; x < 600 - 42; x += 6 + R() * 5)   // 바다·부두에서는 안 보이게 도시부터
                Roof(new(x,0,34 + R() * 14),6 + R() * 4,5 + R() * 7,true);
            for (float z = 30; z < 84; z += 6 + R() * 5)   // 순찰차·경찰(z 8~15)을 가리지 않게 멀리부터
                Roof(new(498 + R() * 18,0,z),6 + R() * 4,6 + R() * 8,false);
            // 먼 산
            for (float x = 512; x < 610 - 42; x += 26)
                Part("SnowShade",new(x,-2,78),new(34,30,5)).localRotation = Quaternion.Euler(0,0,40 + R() * 10);

            void Smoke(Vector3 at)
            {
                var smoke = new GameObject("Chimney Smoke").AddComponent<ParticleSystem>();
                smoke.transform.SetParent(v,false);
                smoke.transform.localPosition = at;
                smoke.transform.localRotation = Quaternion.Euler(-90,0,0);
                smoke.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = smoke.main;
                main.loop = main.prewarm = true;
                main.startLifetime = 9;
                main.startSpeed = .35f;
                main.startSize = new ParticleSystem.MinMaxCurve(1.2f,2.4f);
                main.startColor = new Color(.55f,.6f,.66f,.16f);
                main.maxParticles = 30;
                var emission = smoke.emission;
                emission.rateOverTime = 1.6f;
                var shape = smoke.shape;
                shape.shapeType = ParticleSystemShapeType.Cone;
                shape.angle = 8;
                shape.radius = .2f;
                var drift = smoke.velocityOverLifetime;
                drift.enabled = true;
                drift.space = ParticleSystemSimulationSpace.World;
                drift.x = new ParticleSystem.MinMaxCurve(.25f);
                drift.y = new ParticleSystem.MinMaxCurve(0f);
                drift.z = new ParticleSystem.MinMaxCurve(0f);
                var grow = smoke.sizeOverLifetime;
                grow.enabled = true;
                grow.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,.6f,1,1.8f));
                var fade = smoke.colorOverLifetime;
                fade.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(new[] {new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
                    new[] {new GradientAlphaKey(0,0),new GradientAlphaKey(1,.25f),new GradientAlphaKey(0,1)});
                fade.color = gradient;
                var renderer = smoke.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(
                    "Packages/com.unity.render-pipelines.universal/Runtime/Materials/ParticlesUnlit.mat");
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
