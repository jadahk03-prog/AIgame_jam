using LightEscape.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    internal static partial class LevelBuilder
    {
        static bool BuildPrisonVisual(VisualSlot slot, Transform v)
        {
            Transform Block(string mat, float x, float y, float z, float w, float h, float d) =>
                Shape(v,PrimitiveType.Cube,mat,new(x,y,z),new(w,h,d));
            void Wheels()
            {
                foreach (var sign in new[] {-1,1})
                {
                    float x = sign * (slot.Id == VisualId.LaundryCart ? 1.85f : .55f);
                    Shape(v,PrimitiveType.Cylinder,"Hair",new(x,.18f,-.69f),new(.38f,.1f,.38f))
                        .localRotation = Quaternion.Euler(90,0,0);
                    Block("SnowShade",x,.18f,-.81f,.14f,.14f,.05f);
                }
            }

            switch (slot.Id)
            {
                case VisualId.LaundryCart:
                    Wheels();
                    Block("SnowShade",0,.8f,0,4.94f,1,1.54f);
                    Block("Wall",0,1.25f,0,5,.12f,1.64f);
                    for (int i=-2;i<=2;i++)
                    {
                        Block("Wall",i,.8f,-.79f,.065f,1,.06f);
                        Shape(v,PrimitiveType.Sphere,"Prisoner",new(i*.89f,1.27f,0),new(1.35f,.33f,1.23f));
                    }
                    break;
                case VisualId.Woodpile:
                    var size = slot.GetComponent<BoxCollider>().size;
                    for (int i=0;i<5;i++)
                    {
                        var log = Shape(v,PrimitiveType.Cylinder,i%2==0?"Trunk":"Wall",
                            new(0,.23f+i*.45f,0),new(.48f,size.x/2,.48f));
                        log.localRotation = Quaternion.Euler(0,0,90);
                    }
                    Block("Trunk",0,1.1f,.3f,size.x,2.2f,.86f);
                    foreach (int side in new[] {-1,1})
                        Block("Hair",side*size.x*.38f,1.1f,-.37f,.18f,2.2f,.25f);
                    Block("Snow",0,2.27f,0,size.x+.09f,.12f,1.6f);
                    break;
                case VisualId.Marker:
                    for(int i=-1;i<=1;i+=2)
                    {
                        Block("TargetGold",i*.95f,.027f,-.4f,.075f,.035f,2.6f);
                        Block("TargetGold",0,.027f,-.4f+i*1.3f,1.97f,.035f,.075f);
                    }
                    break;
                case VisualId.MirrorStand:
                    Wheels();
                    Block("Trunk",0,.34f,0,1.6f,.15f,1.6f);
                    Block("TargetGold",0,1.25f,0,1.55f,1.45f,.2f);
                    Block("Ice",0,1.25f,-.11f,1.37f,1.27f,.04f);
                    Block("Icon",-.18f,1.36f,-.14f,.12f,1.09f,.02f).localRotation=Quaternion.Euler(0,0,-32);
                    Block("Icon",.16f,1.28f,-.14f,.045f,.94f,.02f).localRotation=Quaternion.Euler(0,0,-32);
                    foreach (int side in new[] {-1,1})
                        Block("Trunk",side*.74f,.8f,0,.1f,.95f,.35f);
                    break;
                case VisualId.BoltCutters:
                    foreach (int side in new[] {-1,1})
                    {
                        Block("TargetGold",side*.17f,-.21f,0,.105f,.65f,.1f)
                            .localRotation = Quaternion.Euler(0,0,side*20);
                        Block("Flake",side*.13f,.24f,0,.09f,.35f,.1f)
                            .localRotation = Quaternion.Euler(0,0,side*32);
                        Block("Icon",side*.16f,.44f,0,.11f,.19f,.11f)
                            .localRotation = Quaternion.Euler(0,0,side*35);
                    }
                    Shape(v,PrimitiveType.Sphere,"Trunk",new(0,.085f,0),Vector3.one*.22f);
                    break;
                case VisualId.CuttableFence:
                    var panel = new GameObject("Wire Panel").transform;
                    panel.SetParent(v,false);
                    panel.localRotation = Quaternion.Euler(0,55,0);
                    for (int side=-1;side<=1;side+=2)
                        Shape(panel,PrimitiveType.Cube,"Trunk",new(side*1.85f,2,0),new(.16f,4,.16f));
                    for (int i=0;i<=8;i++)
                    {
                        Shape(panel,PrimitiveType.Cube,"SnowShade",new(0,.16f+i*.46f,0),new(3.7f,.055f,.065f));
                        Shape(panel,PrimitiveType.Cube,"Wall",new(-1.8f+i*.45f,2,0),new(.055f,3.8f,.065f));
                    }
                    for (int side=-1;side<=1;side+=2)
                        Shape(panel,PrimitiveType.Cube,"TargetGold",new(0,1.14f,-.09f),new(.1f,.65f,.07f))
                            .localRotation=Quaternion.Euler(0,0,side*45);
                    break;
                case VisualId.Culvert:
                    float pipeLength = slot.GetComponent<BoxCollider>().size.x;
                    Block("Hair",0,.55f,1.1f,pipeLength,1.1f,.4f);
                    Block("Wall",0,1.38f,0,pipeLength,.6f,2.7f);
                    Block("Snow",0,1.84f,0,pipeLength,.34f,3);
                    Block("SnowShade",0,.06f,-.74f,pipeLength,.12f,.35f);
                    for (int i=0;i<=14;i++)
                    {
                        float x = i*2 - pipeLength/2;
                        Block("SnowShade",x,1.32f,0,.15f,.5f,2.8f);
                        Block("SnowShade",x,.52f,.86f,.13f,1.04f,.14f);
                        if(i%3==0) Block("Flake",x,1.06f,.4f,.47f,.04f,.14f);
                    }
                    foreach (int side in new[] {-1,1})
                    {
                        float x = side*pipeLength/2;
                        Shape(v,PrimitiveType.Sphere,"Snow",new(x,1.84f,.3f),new(5,1.36f,3));
                        Shape(v,PrimitiveType.Sphere,"Snow",new(x,0,-.94f),new(3,.55f,1.5f));
                        Block("Trunk",x,1.38f,0,.3f,.58f,2.9f);
                    }
                    Block("Warning",-pipeLength/2,1.71f,-1.5f,.38f,.24f,.15f);
                    break;
                case VisualId.CellBlock:
                    Block("Hair",27,4,11,62,9,.4f);
                    Block("Wall",27,6.4f,5,62,.65f,12);
                    for (int i=0;i<10;i++)
                    {
                        float x = 2+i*5.6f;
                        Block("Wall",x-2.7f,3,10,1,6,1.25f);
                        Block("Trunk",x,4.9f,9.7f,5,.28f,.5f);
                        Block("SnowShade",x,2.3f,9.98f,4.7f,4.7f,.16f);
                        for (int bar=-4;bar<=4;bar++)
                            Block("Hair",x+bar*.5f,2.3f,9.67f,.085f,4.65f,.18f);
                        Block("Trunk",x,1.4f,9.56f,4.65f,.15f,.2f);
                        Block("Flake",x,5.5f,9.2f,1.35f,.08f,.32f);
                    }
                    // 감방동 왼쪽 끝을 막는 두꺼운 벽(그 너머 빈 눈밭이 보이지 않게)
                    Block("Wall",-6,4.5f,4,4,9,30);
                    Block("Snow",-6,9.08f,4,4.2f,.16f,30.2f);
                    Block("Wall",57,3,2,2,6,3);
                    Block("Hair",57,1.6f,.46f,1.65f,3.2f,.09f);
                    Block("Trunk",57,4.7f,0,2.3f,3.1f,4);
                    Block("Icon",57,3.27f,-.16f,1.6f,.1f,.18f);
                    break;
                case VisualId.Fence:
                    float span = FenceX-DoorX;
                    for (int i=0;i<=30;i++)
                    {
                        float x=i*span/30;
                        Block("Trunk",x,1.82f,0,.16f,3.64f,.18f);
                        Block("Trunk",x,3.85f,-.24f,.12f,.82f,.12f).localRotation = Quaternion.Euler(-35,0,0);
                        if(i%2==0) Block("Trunk",x+.65f,1.15f,.1f,.09f,2.6f,.11f).localRotation = Quaternion.Euler(0,0,30);
                    }
                    for(int i=0;i<8;i++) Block("Hair",span/2,.54f+i*.49f,i==7?-.34f:0,span,.044f,.05f);
                    Block("Wall",span,3.1f,0,.52f,6.2f,.7f);
                    Block("Snow",span,6.28f,0,.68f,.16f,.8f);
                    break;
                case VisualId.Watchtower:
                    for(int s=-1;s<=1;s+=2)
                    {
                        Block("Wall",s*2,5,0,.53f,10,.6f);
                        Block("Trunk",0,4,0,.21f,8.9f,.3f).localRotation=Quaternion.Euler(0,0,28*s);
                    }
                    Block("Wall",0,7.6f,0,7,.65f,5);
                    Block("Hair",0,9,0,5.5f,2.6f,3);
                    Block("Light",0,9,-1.55f,4.8f,1.6f,.1f);
                    Block("Snow",0,10.6f,0,7.5f,.36f,5.7f);
                    break;
                case VisualId.PrisonSkyline:
                    // 감옥 뒤 건물 줄은 없애고, 어두운 바다 위로 감시탑 뒤에 거대한 성벽 하나만 세운다.
                    var sea = new GameObject("Depth_40").transform;
                    sea.SetParent(v,false);
                    sea.localPosition = Vector3.forward*40;
                    Shape(sea,PrimitiveType.Cube,"Sea",new(100,-.8f,0),new(330,1,46));
                    GiantWall(v);
                    break;
                case VisualId.Hillside:
                    Shape(v,PrimitiveType.Sphere,"Snow",new(-5,0,2),new(22,7,7));
                    // 숲 가장자리 나무: 죽은 나무 모델만 (도형 나무 없음). 듬성듬성, 앞뒤로 흩어 놓는다.
                    for (int i=0;i<6;i++)
                        DeadTree(v,i,new(1.5f+i*3.4f,-.3f,3.5f+(i*5)%4),7.5f+(i*7)%4,i*67,false);
                    break;
                default: return false;
            }
            if (slot.gameObject.layer == GameLayers.Background)
                foreach (var renderer in v.GetComponentsInChildren<Renderer>())
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            return true;
        }

        // 감시탑(z 32) 뒤로 섬을 통째로 가로막는 거대한 성벽. 앞면 z 44, 높이 약 40.
        // 양 끝은 화면 안쪽으로 완만하게 휘어 들어가 끝이 안 보이는 느낌. 안개에 반쯤 묻힌 실루엣이 된다.
        static void GiantWall(Transform v)
        {
            const float front = 44, height = 40, thick = 9, center = 75, segment = 10;
            var wall = new GameObject("Giant Wall").transform;
            wall.SetParent(v,false);
            for (float x = -45; x < 195; x += segment)
            {
                float mid = x + segment * .5f;
                // 휘어짐: 가운데서 멀어질수록 뒤로 물러난다.
                float bend = (mid - center) / 150f;
                float z = front + bend * bend * 60;
                float yaw = -Mathf.Atan(2 * bend * 60 / 150f) * Mathf.Rad2Deg;
                var piece = new GameObject("Wall Section").transform;
                piece.SetParent(wall,false);
                piece.localPosition = new Vector3(mid,0,z + thick * .5f);
                piece.localRotation = Quaternion.Euler(0,yaw,0);
                Transform Part(string mat, Vector3 at, Vector3 size) => Shape(piece,PrimitiveType.Cube,mat,at,size);

                // 몸통: 아래가 조금 더 두꺼운 두 단
                Part("Wall",new(0,height * .3f,0),new(segment + .05f,height * .6f,thick + 1.2f));
                Part("Wall",new(0,height * .8f,.3f),new(segment + .05f,height * .4f,thick));
                // 단 사이 돌출 띠와 그 위의 눈
                foreach (float y in new[] {height * .6f, height * .32f})
                {
                    Part("Night",new(0,y,-thick * .5f - .7f),new(segment + .05f,.9f,.9f));
                    Part("SnowShade",new(0,y + .5f,-thick * .5f - .7f),new(segment + .05f,.12f,1));
                }
                // 큰 돌 블록 줄눈(가로 줄)
                for (float y = 4; y < height - 2; y += 4)
                    Part("Night",new(0,y,-thick * .5f - (y < height * .6f ? .62f : .02f)),new(segment + .05f,.08f,.05f));
                // 꼭대기 흉벽(톱니)과 눈
                Part("Wall",new(0,height + .8f,-thick * .5f + .6f),new(segment + .05f,1.6f,1.2f));
                for (float k = -segment * .5f + 1; k < segment * .5f; k += 2.5f)
                    Part("Wall",new(k,height + 2.2f,-thick * .5f + .6f),new(1.2f,1.2f,1.2f));
                Part("Snow",new(0,height + .05f,.3f),new(segment + .05f,.2f,thick - 1.4f));
            }
            // 버팀벽(세로 기둥): 일정한 간격으로 앞으로 튀어나온다. 거대함의 기준이 된다.
            for (float x = -40; x < 195; x += 30)
            {
                float bend = (x - center) / 150f;
                float z = front + bend * bend * 60;
                var pillar = Shape(wall,PrimitiveType.Cube,"Wall",new(x,height * .5f - 1,z - 1.2f),new(4.5f,height + 2,4));
                pillar.localRotation = Quaternion.Euler(0,-Mathf.Atan(2 * bend * 60 / 150f) * Mathf.Rad2Deg,0);
                Shape(wall,PrimitiveType.Cube,"Snow",new(x,height + 1.05f,z - 1.2f),new(4.6f,.2f,4.1f));
            }
        }
    }
}
