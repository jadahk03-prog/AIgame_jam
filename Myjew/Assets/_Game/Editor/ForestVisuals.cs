using LightEscape.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    internal static partial class LevelBuilder
    {
        static bool BuildForestVisual(VisualSlot slot,Transform visual)
        {
            Transform Block(string mat,Vector3 at,Vector3 scale) =>
                Shape(visual,PrimitiveType.Cube,mat,at,scale);
            switch (slot.Id)
            {
                case VisualId.Rock:
                    var size = slot.GetComponent<BoxCollider>().size;
                    Block("Wall",Vector3.up * (size.y/2),size);
                    Block("SnowShade",new(0,size.y,0),new(size.x-.2f,.05f,size.z));
                    for (int i=-1;i<=1;i++)
                        Block(i==0 ? "Trunk" : "Wall",new(i*size.x*.29f,.27f,-1.49f),
                            new(size.x*.36f,.75f,.75f)).localRotation = Quaternion.Euler(13,9*i,7*i);
                    return true;
                case VisualId.HuntingCabin:
                    Block("Trunk",new(0,1.7f,0),new(8,3.4f,4));
                    for (int i=0;i<11;i++)
                        Block("Wall",new(0,.17f+i*.31f,-2),new(8.3f,.27f,.18f));
                    Block("Trunk",new(-.4f,1.25f,-2.2f),new(1.6f,2.5f,.24f));
                    Block("Wall",new(-3,4.6f,1),new(.8f,2.4f,.8f));
                    for(int side=-1;side<=1;side+=2)
                    {
                        Block("Snow",new(side*2.25f,4.23f,0),new(4.95f,.32f,5))
                            .localRotation = Quaternion.Euler(0,0,-side*22);
                        Block("Light",new(side*2.55f,1.85f,-2.13f),new(1.25f,1.1f,.08f));
                        Block("Trunk",new(side*2.55f,1.85f,-2.21f),new(.09f,1.12f,.1f));
                        Block("Trunk",new(side*3.7f,1.5f,-3.9f),new(.24f,3,.24f));
                    }
                    Block("Trunk",new(0,3,-3.3f),new(8.5f,.22f,3));
                    Block("Snow",new(0,3.15f,-3.3f),new(8.5f,.1f,3));
                    // Freestanding drying rack beside the porch.
                    foreach (float post in new[]{4.65f,7.35f})
                    {
                        Block("Trunk",new(post,1.25f,-3.85f),new(.17f,2.5f,.17f));
                        Block("Wall",new(post,.12f,-3.85f),new(.38f,.24f,1.1f));
                    }
                    Block("Trunk",new(6,2.37f,-4),new(3.35f,.2f,.22f));
                    Block("Snow",new(6,2.5f,-4),new(3.28f,.08f,.24f));
                    for (int i=-1;i<=1;i++)
                    {
                        float x = 6+i*.83f;
                        Block("Icon",new(x,2.03f,-4),new(.04f,.65f,.04f));
                        Block("Wall",new(x+.06f,1.71f,-4),new(.16f,.07f,.06f));
                    }
                    return true;
                case VisualId.Coast:
                    // 바다 면은 바다 구간의 Sea Surface가 그린다. 얼음 조각만 수면(-4.8)에 띄운다.
                    for (int i=0;i<14;i++)
                        Block("Ice",new((i*17)%31-9,-.76f,7+i*1.2f),new(2+i%4,.05f,.35f));
                    return true;
                case VisualId.ForestBackdrop:
                    ForestSilhouettes(visual);
                    return true;
                default: return false;
            }
        }

        static void ForestSilhouettes(Transform visual)
        {
            var rng = new System.Random(602);
            float Sample() => (float)rng.NextDouble();
            foreach (int depth in new[]{5,15,40,53})
            {
                var layer = new GameObject(depth==53 ? "Mountains" : "Pines " + depth).transform;
                layer.SetParent(visual,false);
                layer.localPosition = Vector3.forward * depth;
                Transform Part(string mat,Vector3 at,Vector3 scale)
                {
                    var part = Shape(layer,PrimitiveType.Cube,mat,at,scale);
                    part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    return part;
                }
                for (float x=169;x<348;x+= depth==53 ? 18 : (depth==5 ? 4 : 1.75f)+2*Sample())
                {
                    if (depth==53)
                    {
                        Part("SnowShade",new(x,-6,0),new(26+Sample()*16,34,5))
                            .localRotation = Quaternion.Euler(0,0,35+20*Sample());
                        continue;
                    }
                    if (depth==5 && (Mathf.Abs(x-259)<8 || Mathf.Abs(x-197)<4 ||
                        Mathf.Abs(x-233)<4 || Mathf.Abs(x-278)<4 || Mathf.Abs(x-315)<5)) continue;
                    float height = 8+Sample()*7+depth*.15f;
                    float width = .32f+Sample()*.68f;
                    float z = Sample()*2;
                    string mat = depth==5 ? "Trunk" : depth==15 ? "Pine" : "Wall";
                    Part(mat,new(x,height*.5f-1,z),new(width,height+2,width))
                        .localRotation = Quaternion.Euler(0,0,Sample()*5-2.5f);
                    for (int j=0;j<3;j++)
                    {
                        float w = (5-j*1.25f)*(.8f+Sample()*.4f);
                        Part(mat,new(x,height*(.6f+j*.17f),z),new(w,height*.22f,w))
                            .localRotation = Quaternion.Euler(0,Sample()*60,0);
                    }
                }
            }
        }
    }
}
