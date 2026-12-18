using LightEscape.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    internal static partial class LevelBuilder
    {
        // 판정 콜라이더 밖으로 나가는 장식은 그림자를 끄고, 보이는 그림자 = 판정 그림자가 되게 한다.
        static bool BuildSeaVisual(VisualSlot slot, Transform v)
        {
            Transform Block(string mat, Vector3 at, Vector3 size, bool shadow = true)
            {
                var part = Shape(v,PrimitiveType.Cube,mat,at,size);
                if (!shadow) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }
            Transform Round(PrimitiveType type, string mat, Vector3 at, Vector3 size)
            {
                var part = Shape(v,type,mat,at,size);
                part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }

            switch (slot.Id)
            {
                case VisualId.Boat:
                    // 고무보트(양옆 튜브 + 평평한 바닥 + 가로 좌석) + 선미 선외기. 갑판 위에 다른 물체는 없다.
                    // 판정 콜라이더 = 6.4 x 1 x 2.2, 윗면(튜브 꼭대기) 수면 +.4. 튜브·바닥만 그림자를 드리운다.
                    foreach (float z in new[] {-.82f,.82f})
                    {
                        Shape(v,PrimitiveType.Capsule,"Raft",new(-.15f,.12f,z),new(.55f,2.9f,.55f))
                            .localRotation = Quaternion.Euler(0,0,90);
                        // 튜브 옆 검은 띠와 윗면 밧줄
                        Block("Trunk",new(-.15f,.04f,z * 1.335f),new(5.5f,.07f,.02f),false);
                        Block("Trunk",new(-.15f,.405f,z),new(5.2f,.02f,.02f),false);
                        foreach (float x in new[] {-2,0f,2})
                            Block("Hair",new(x,.3f,z * 1.3f),new(.28f,.12f,.04f),false);
                    }
                    Shape(v,PrimitiveType.Capsule,"Raft",new(2.75f,.12f,0),new(.55f,.82f,.55f))
                        .localRotation = Quaternion.Euler(90,0,0);
                    Block("Hair",new(-.1f,-.25f,0),new(6,.2f,1.9f));
                    Block("SnowShade",new(-.15f,-.08f,0),new(5.6f,.06f,1.35f),false);
                    Block("Prisoner",new(.6f,.28f,0),new(.38f,.05f,1.4f),false);
                    Block("Trunk",new(-3.02f,.05f,0),new(.1f,.5f,1.45f),false);
                    // 선미 선외기
                    Block("Hair",new(-3.35f,.68f,0),new(.45f,.55f,.42f),false);
                    Block("Raft",new(-3.35f,.98f,0),new(.4f,.08f,.36f),false);
                    Block("Wall",new(-3.35f,0,0),new(.1f,1.1f,.1f),false);
                    Block("Hair",new(-3.35f,-.55f,0),new(.05f,.32f,.32f),false);
                    Block("Trunk",new(-2.75f,.72f,0),new(.9f,.04f,.04f),false);
                    // 카메라 쪽 튜브에 건 사다리 (물속까지 내려간다)
                    const float ladder = .6f;
                    foreach (float side in new[] {-.24f,.24f})
                    {
                        Block("Trunk",new(ladder+side,-.85f,-1.16f),new(.05f,2.55f,.05f),false);
                        Block("Trunk",new(ladder+side,.43f,-1.0f),new(.05f,.05f,.34f),false);
                    }
                    for (float y=-1.95f;y<.3f;y+=.3f)
                        Block("Icon",new(ladder,y,-1.17f),new(.5f,.04f,.04f),false);
                    return true;

                case VisualId.PatrolBoat:
                    // 순찰정 자체는 판정 콜라이더가 없으므로 그림자를 드리우지 않는다.
                    Block("Uniform",new(0,-.2f,0),new(5.5f,1,2.2f),false);
                    Block("Uniform",new(-3,-.1f,0),new(1,.8f,1.6f),false);
                    Block("Wall",new(.7f,.9f,.1f),new(2.2f,1.2f,1.8f),false);
                    Block("Glow",new(.7f,1.05f,-.81f),new(1.4f,.35f,.03f),false);
                    Block("Snow",new(.7f,1.53f,.1f),new(2.3f,.06f,1.9f),false);
                    Block("Hair",new(0,3.2f,-1.22f),new(.42f,.36f,.42f),false);
                    Round(PrimitiveType.Cylinder,"Trunk",new(0,2.3f,-1.1f),new(.1f,.9f,.1f));
                    return true;

                case VisualId.Lighthouse:
                    Round(PrimitiveType.Sphere,"Wall",new(0,0,1),new(16,5,10));
                    Round(PrimitiveType.Sphere,"Snow",new(0,1.4f,1.4f),new(10,2.2f,6.5f));
                    Round(PrimitiveType.Cylinder,"Prisoner",new(0,5.6f,0),new(2.4f,5,2.4f));
                    foreach (float y in new[] {3.8f,7.4f})
                        Round(PrimitiveType.Cylinder,"Stripe",new(0,y,0),new(2.46f,.35f,2.46f));
                    Round(PrimitiveType.Cylinder,"Hair",new(0,10.7f,0),new(3.2f,.12f,3.2f));
                    Block("Glow",new(0,11.2f,0),new(1.5f,1.1f,1.5f),false);
                    Round(PrimitiveType.Cylinder,"Hair",new(0,12,0),new(1.9f,.3f,1.9f));
                    return true;

                case VisualId.IceFloe:
                    var size = slot.GetComponent<BoxCollider>().size;
                    float top = size.y - .5f;
                    Block("Ice",new(0,top * .5f - .25f,0),new(size.x,top + .5f,size.z));
                    Block("Snow",new(0,top,0),new(size.x * .92f,.06f,size.z * .9f),false);
                    if (size.y > 2)
                        Block("Ice",new(size.x * .18f,top * .55f,-size.z * .38f),new(size.x * .5f,top * .7f,.4f),false)
                            .localRotation = Quaternion.Euler(0,0,9);
                    return true;

                case VisualId.Pier:
                    Block("Trunk",new(0,-.2f,0),new(8.4f,.4f,2.4f));
                    for (int i=0;i<10;i++)
                        Block("Wall",new(-3.8f+i*.85f,.005f,0),new(.06f,.01f,2.38f),false);
                    Block("Snow",new(-1.5f,.02f,.5f),new(5,.03f,1.3f),false);
                    foreach (float x in new[] {-3.9f,0f,3.9f})
                    foreach (float z in new[] {-1.05f,1.05f})
                        Round(PrimitiveType.Cylinder,"Trunk",new(x,-1.2f,z),new(.24f,1.1f,.24f));
                    return true;

                case VisualId.Quay:
                    Block("Wall",new(0,-1.5f,1),new(29,3,6));
                    Block("Snow",new(1,.02f,1.4f),new(27,.04f,5.2f),false);
                    Block("SnowShade",new(0,-.9f,-2.01f),new(29,.08f,.03f),false);
                    foreach (float x in new[] {-13.6f,-6,3,11})
                        Round(PrimitiveType.Cylinder,"Hair",new(x,.25f,-1.5f),new(.36f,.25f,.36f));
                    return true;

                case VisualId.SeaSurface:
                    Block("Sea",new(0,-.05f,45),new(280,.1f,150),false);
                    return true;

                case VisualId.SeaBackdrop:
                    SeaSilhouettes(v);
                    return true;

                default: return false;
            }
        }

        // 멀어지는 감옥 섬(왼쪽 뒤), 등대 바위곶, 본토 항구 불빛(오른쪽 뒤). 루트 = (0, 수면, 0)
        static void SeaSilhouettes(Transform v)
        {
            var rng = new System.Random(631);
            float Sample() => (float)rng.NextDouble();
            Transform Part(string mat, Vector3 at, Vector3 size)
            {
                var part = Shape(v,PrimitiveType.Cube,mat,at,size);
                part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }

            // 섬: 낮은 바위 능선과 침엽수 실루엣
            for (float x=330;x<452;x+=9+Sample()*5)
            {
                float h = 3+Sample()*5;
                Part("Wall",new(x,h*.5f-1,50+Sample()*6),new(12+Sample()*6,h+2,8))
                    .localRotation = Quaternion.Euler(0,0,Sample()*10-5);
                for (int j=0;j<2;j++)
                    Part("Pine",new(x+Sample()*8-4,h+1.5f,48),new(1.2f,3+Sample()*3,1.2f));
            }
            // 섬 위 감옥 건물 (등대 옆, 멀리)
            for (int i=0;i<5;i++)
            {
                float x = 398+i*7.5f, h = 9+(i*5)%6;
                Part("Night",new(x,h*.5f+3,58),new(6.5f,h,5));
                for (int w=0;w<3;w++)
                    Part("Glow",new(x-2+w*2,h*.62f+3,55.4f),new(.5f,.35f,.05f));
            }
            Part("Night",new(392,11,57),new(1.4f,16,1.4f));
            Part("Glow",new(392,19.4f,56),new(1.8f,.9f,.1f));

            // 본토 항구: 창고, 크레인, 창문 불빛
            for (float x=468;x<560;x+=7+Sample()*4)
            {
                float h = 4+Sample()*6, z = 30+Sample()*12;
                Part(Sample() > .5f ? "Wall" : "Night",new(x,h*.5f+.8f,z),new(6+Sample()*3,h,6));
                Part("Snow",new(x,h+.85f,z),new(6.5f,.18f,6.2f));
                for (int w=0;w<2;w++)
                    if (Sample() > .35f) Part("Glow",new(x-1.5f+w*3,h*.5f+1,z-3.05f),new(.8f,.55f,.05f));
            }
            foreach (float x in new[] {486f,522f})
            {
                Part("Trunk",new(x,7,36),new(.5f,14,.5f));
                Part("Trunk",new(x-3,13.5f,36),new(9,.4f,.4f));
            }
            for (int i=0;i<6;i++)
            {
                var lamp = new GameObject("Harbor Light").AddComponent<Light>();
                lamp.transform.SetParent(v,false);
                lamp.transform.localPosition = new Vector3(478+i*12,3.5f,24+(i%2)*6);
                lamp.type = LightType.Point;
                lamp.color = MaterialFactory.Tint("FFD58A");
                lamp.range = 10;
                lamp.intensity = 6;
                lamp.shadows = LightShadows.None;
                Part("Glow",lamp.transform.localPosition,new(.35f,.35f,.35f));
            }
            // 본토 산 실루엣
            for (float x=470;x<600;x+=22)
                Part("SnowShade",new(x,-4,70),new(30+Sample()*12,30,5))
                    .localRotation = Quaternion.Euler(0,0,38+Sample()*14);
        }
    }
}
