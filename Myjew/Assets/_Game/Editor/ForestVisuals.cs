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
                        Block(i==0 ? "Trunk" : "Wall",new(i*size.x*.29f,Mathf.Min(.27f,size.y*.4f),-1.49f),
                            new(size.x*.36f,Mathf.Min(.75f,size.y+.12f),.75f)).localRotation = Quaternion.Euler(13,9*i,7*i);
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

        // 팀원 죽은 나무 모델(Assets/_Game/본토/DeadTree_1~3). 밑동이 at에 오고 키가 height가 되게 맞춘다. 없으면 null.
        internal static Transform DeadTree(Transform parent, int variant, Vector3 at, float height, float yaw, bool shadows)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/본토/DeadTree_" + (1 + (variant % 3 + 3) % 3) + ".prefab");
            if (!prefab) return null;
            var tree = Object.Instantiate(prefab).transform;
            tree.name = "Model";
            var renderers = tree.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) { Object.DestroyImmediate(tree.gameObject); return null; }
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            float scale = height / Mathf.Max(.01f,bounds.size.y);
            var root = new GameObject("DeadTree").transform;
            root.SetParent(parent,false);
            root.localPosition = at;
            root.localRotation = Quaternion.Euler(0,yaw,0);
            tree.SetParent(root,false);
            tree.localScale *= scale;
            tree.localPosition = new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z) * scale;
            foreach (var t in tree.GetComponentsInChildren<Transform>()) t.gameObject.layer = parent.gameObject.layer;
            foreach (var r in renderers) r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            foreach (var c in tree.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            return root;
        }

        static void ForestSilhouettes(Transform visual)
        {
            // 숲 배경은 죽은 나무 모델만 쓴다(도형 나무·도형 산 없음).
            // 세 줄(z 5, 12, 22): 가까울수록 듬성듬성 크고, 멀수록 촘촘하고 작다. 줄마다 깊이를 흩어 원근감을 준다.
            int deadTrees = 0;
            var rng = new System.Random(602);
            float Sample() => (float)rng.NextDouble();
            foreach (int depth in new[]{5,12,22})
            {
                var layer = new GameObject("Dead Trees " + depth).transform;
                layer.SetParent(visual,false);
                layer.localPosition = Vector3.forward * depth;
                for (float x=169;x<289;x+= depth==5 ? 9+5*Sample() : depth==12 ? 6+4*Sample() : 4.5f+3*Sample())
                {
                    // 가까운 줄은 플레이 구간의 나무·오두막·개 떼 자리를 비워 둔다.
                    if (depth==5 && (Mathf.Abs(x-259)<8 || Mathf.Abs(x-197)<4 ||
                        Mathf.Abs(x-233)<4 || Mathf.Abs(x-276)<6)) continue;
                    float z = Sample()*5-2;
                    float height = (depth==5 ? 10 : depth==12 ? 8.5f : 7)+Sample()*3;
                    DeadTree(layer,deadTrees++,new(x,-.2f,z),height,Sample()*360,false);
                }
            }
        }
    }
}
