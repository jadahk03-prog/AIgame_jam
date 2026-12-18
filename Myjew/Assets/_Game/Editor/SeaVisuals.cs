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
                    // 배경 조명(감지 없음): 탑의 작은 창, 바위 위 관리인 오두막 창, 탑 아래를 비추는 은은한 불빛
                    foreach (float y in new[] {5.6f,9f})
                        Block("Glow",new(.25f,y,-1.2f),new(.35f,.55f,.05f),false);
                    Block("Night",new(3.6f,3.4f,.4f),new(3.2f,2.2f,2.6f));
                    Block("Snow",new(3.6f,4.55f,.4f),new(3.4f,.12f,2.8f),false);
                    Block("Glow",new(3.1f,3.3f,-.92f),new(.8f,.6f,.04f),false);
                    Glim(v,new(3.1f,3.4f,-1.6f),"FFC874",6,3);
                    Glim(v,new(0,7.5f,-1.8f),"FFE3A8",7,2.5f);
                    Glim(v,new(0,13.2f,0),"E05A50",5,2);
                    Block("SirenRed",new(0,12.4f,0),new(.25f,.25f,.25f),false);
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

        // 배경용 작은 점광원(그림자 없음, 감지 없음). 루트 기준 로컬 위치.
        static Light Glim(Transform parent, Vector3 at, string hex, float range, float intensity)
        {
            var lamp = new GameObject("Background Light").AddComponent<Light>();
            lamp.transform.SetParent(parent,false);
            lamp.transform.localPosition = at;
            lamp.type = LightType.Point;
            lamp.color = MaterialFactory.Tint(hex);
            lamp.range = range;
            lamp.intensity = intensity;
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        public const string LinerPath = "Assets/_Game/모델/여객선/여객선.prefab";
        public static readonly Vector3 LinerAt = new(433,0,46);

        // 큰 화물선 실루엣. at = 선체 가운데 수면 위치. 길이 약 72, 선교 꼭대기 약 +21.
        static void BigShip(System.Func<string,Vector3,Vector3,Transform> part, Vector3 at)
        {
            const float length = 72, beam = 11, hullTop = 6;
            // 선체: 검은 몸통 + 아래 짙은 띠 + 갑판 눈
            part("Night",at + new Vector3(0,hullTop*.5f - 1,0),new(length,hullTop + 2,beam));
            part("Wall",at + new Vector3(0,.2f,-beam*.5f - .02f),new(length,.9f,.05f));
            part("Snow",at + new Vector3(0,hullTop + .06f,0),new(length - 2,.12f,beam - .6f));
            // 선수: 비스듬히 깎인 뱃머리
            part("Night",at + new Vector3(-length*.5f - 2.2f,hullTop*.5f,0),new(7,hullTop + 1,beam*.72f))
                .localRotation = Quaternion.Euler(0,0,-28);
            // 화물 컨테이너 더미(위에 눈)
            string[] colors = {"Wall","SnowShade","Night","Trunk"};
            for (int i=0;i<7;i++)
            {
                float x = -length*.5f + 8 + i*6.2f;
                int rows = 1 + (i*7)%3;
                for (int r=0;r<rows;r++)
                    part(colors[(i+r)%colors.Length],at + new Vector3(x,hullTop + 1.25f + r*2.5f,0),new(5.6f,2.4f,beam - 2));
                part("Snow",at + new Vector3(x,hullTop + rows*2.5f + .08f,0),new(5.6f,.16f,beam - 2.2f));
            }
            // 크레인 두 대
            foreach (float x in new[] {-14f,6f})
            {
                part("Trunk",at + new Vector3(x,hullTop + 6,0),new(.6f,12,.6f));
                part("Trunk",at + new Vector3(x - 4,hullTop + 10.5f,0),new(9,.4f,.4f))
                    .localRotation = Quaternion.Euler(0,0,-18);
            }
            // 선미 선교(층층이) + 창문 불빛 + 굴뚝
            float bx = length*.5f - 8;
            part("Wall",at + new Vector3(bx,hullTop + 4,0),new(11,8,beam - 1));
            part("Wall",at + new Vector3(bx,hullTop + 9.4f,0),new(13,2.8f,beam - 2));
            part("Snow",at + new Vector3(bx,hullTop + 10.9f,0),new(13.2f,.16f,beam - 1.8f));
            for (int floor=0;floor<3;floor++)
                for (int w=0;w<5;w++)
                    if ((floor*5 + w)%4 != 1)
                        part("Glow",at + new Vector3(bx - 4 + w*2,hullTop + 2 + floor*2.6f,-(beam - 1)*.5f - .03f),new(.9f,.6f,.05f));
            for (int w=0;w<6;w++)
                part("Glow",at + new Vector3(bx - 5 + w*2,hullTop + 9.6f,-(beam - 2)*.5f - .03f),new(1.3f,.5f,.05f));
            part("Night",at + new Vector3(bx + 3,hullTop + 13.5f,0),new(2.2f,5,2.2f));
            part("Icon",at + new Vector3(bx + 3,hullTop + 15.2f,-1.12f),new(2.2f,.5f,.05f));
            // 돛대 꼭대기 표시등(선수·선미)
            part("Trunk",at + new Vector3(-length*.5f + 3,hullTop + 4,0),new(.25f,8,.25f));
            part("Glow",at + new Vector3(-length*.5f + 3,hullTop + 8.2f,0),new(.45f,.45f,.45f));
            part("Glow",at + new Vector3(bx,hullTop + 12.6f,0),new(.45f,.45f,.45f));
            // 선체 옆 둥근 창 한 줄
            for (float x=-length*.5f + 6;x<length*.5f - 14;x+=4.5f)
                part("Glow",at + new Vector3(x,hullTop - 1.6f,-beam*.5f - .03f),new(.35f,.35f,.05f));
        }

        // 멀어지는 섬(왼쪽 뒤), 등대 바위곶, 정박한 큰 배와 부두 불빛(오른쪽 뒤). 루트 = (0, 수면, 0)
        static void SeaSilhouettes(Transform v)
        {
            var rng = new System.Random(631);
            float Sample() => (float)rng.NextDouble();
            // 조각마다 이름 붙은 묶음에 넣어, 장면 Hierarchy에서 하나씩 찾아 끄거나 지울 수 있게 한다.
            Transform group = v;
            Transform Group(string name)
            {
                var g = new GameObject(name).transform;
                g.SetParent(v,false);
                return group = g;
            }
            Transform Part(string mat, Vector3 at, Vector3 size)
            {
                var part = Shape(group,PrimitiveType.Cube,mat,at,size);
                part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }

            // 섬: 낮은 바위 능선과 침엽수 실루엣
            int rock = 0;
            for (float x=280;x<402;x+=9+Sample()*5)
            {
                Group("Island Rock " + (++rock).ToString("00"));
                float h = 3+Sample()*5;
                Part("Wall",new(x,h*.5f-1,50+Sample()*6),new(12+Sample()*6,h+2,8))
                    .localRotation = Quaternion.Euler(0,0,Sample()*10-5);
                for (int j=0;j<2;j++)
                    Part("Pine",new(x+Sample()*8-4,h+1.5f,48),new(1.2f,3+Sample()*3,1.2f));
            }
            // 건물 대신, 바다 뒤쪽에 정박한 큰 화물선. 선수는 왼쪽(섬 쪽), 선교는 오른쪽 선미.
            Group("Big Ship");
            // 여객선 모델이 있으면 그것을, 없으면 상자로 만든 화물선을 세운다.
            var liner = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(LinerPath);
            if (liner) ((GameObject)UnityEditor.PrefabUtility.InstantiatePrefab(liner,group)).transform.localPosition = LinerAt;
            else BigShip(Part,new Vector3(418,0,46));
            // 배경 조명(감지 없음): 선교 창 불빛, 갑판 작업등, 크레인 끝, 돛대 표시등이 은은하게 배를 밝힌다.
            foreach (var (at,hex,range,power) in new[] {
                (new Vector3(446,10,39.5f),"FFC874",9f,5f), (new Vector3(446,16,40),"FFD9A0",7f,3f),
                (new Vector3(404,15.5f,42),"FFE3A8",10f,4f), (new Vector3(424,15.5f,42),"FFE3A8",10f,4f),
                (new Vector3(385,14.6f,45),"FFFFFF",5f,2f), (new Vector3(446,18.8f,46),"E05A50",5f,2f),
                (new Vector3(400,7.5f,39.5f),"FFC874",8f,2.5f), (new Vector3(428,7.5f,39.5f),"FFC874",8f,2.5f)})
                Glim(group,at,hex,range,power);

            // 부두 가로등(기둥 + 불빛)
            Group("Harbor Lamps");
            for (int i=0;i<6;i++)
            {
                var lamp = new GameObject("Harbor Light").AddComponent<Light>();
                lamp.transform.SetParent(group,false);
                lamp.transform.localPosition = new Vector3(428+i*12,3.5f,24+(i%2)*6);
                lamp.type = LightType.Point;
                lamp.color = MaterialFactory.Tint("FFD58A");
                lamp.range = 10;
                lamp.intensity = 6;
                lamp.shadows = LightShadows.None;
                Part("Glow",lamp.transform.localPosition,new(.35f,.35f,.35f));
                Part("Trunk",lamp.transform.localPosition + Vector3.down * 2.6f,new(.14f,5.2f,.14f));
            }
        }
    }
}
