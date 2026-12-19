using LightEscape.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    // 도시 옥상 구간의 기본 도형 겉모습(벤치, 빨래, 사다리, 줄, 계단, 건물, 주민 창문, 헬기).
    internal static partial class LevelBuilder
    {
        static bool BuildRooftopVisual(VisualSlot slot, Transform v)
        {
            Transform Block(string mat, Vector3 at, Vector3 size, bool shadow = true)
            {
                var part = Shape(v,PrimitiveType.Cube,mat,at,size);
                if (!shadow) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }
            Transform Round(PrimitiveType type, string mat, Vector3 at, Vector3 size, bool shadow = true)
            {
                var part = Shape(v,type,mat,at,size);
                if (!shadow) part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                return part;
            }
            Vector3 size = Vector3.one;
            foreach (var collider in slot.GetComponents<BoxCollider>())
                if (!collider.isTrigger) { size = collider.size; break; }
            float w = size.x;

            switch (slot.Id)
            {
                case VisualId.Bench:
                    // 공원 벤치 + 그 밑에 쌓인 눈(판정 상자와 같은 높이로 시선을 가린다)
                    Round(PrimitiveType.Sphere,"Snow",new(0,.28f,.15f),new(w * .96f,.75f,1.45f));
                    Block("Trunk",new(0,.5f,-.3f),new(w,.08f,.55f));
                    Block("Snow",new(0,.555f,-.3f),new(w * .94f,.04f,.5f),false);
                    Block("Trunk",new(0,.8f,.02f),new(w,.36f,.08f));
                    Block("Snow",new(0,1f,.02f),new(w * .94f,.05f,.12f),false);
                    foreach (float x in new[] {-w * .42f,w * .42f})
                    {
                        Block("Wall",new(x,.23f,-.5f),new(.08f,.46f,.08f));
                        Block("Wall",new(x,.48f,.02f),new(.08f,.96f,.08f));
                    }
                    return true;

                case VisualId.Laundry:
                {
                    // 기둥 두 개 사이 빨랫줄 세 줄, 줄마다 이불·셔츠가 걸려 있다.
                    // 얇은 판정(건물 사이 빨랫줄)은 줄 하나에 빈틈 없이 건다(기둥은 줄 쪽 겉모습이 맡는다).
                    float h = size.y;
                    bool thin = size.z < .6f;
                    if (!thin)
                        foreach (float x in new[] {-w * .5f,w * .5f})
                            Block("Trunk",new(x,.8f,0),new(.08f,1.6f,.08f));
                    string[] cloth = {"Prisoner","Icon","SnowShade","Uniform"};
                    int k = 0;
                    foreach (float z in thin ? new[] {0f} : new[] {-.6f,0f,.6f})
                    {
                        Round(PrimitiveType.Cylinder,"Trunk",new(0,h + .03f,z),new(.025f,w * .5f,.025f),false)
                            .localRotation = Quaternion.Euler(0,0,90);
                        for (float x = -w * .5f + .1f; x < w * .5f - .25f; k++)
                        {
                            float width = .6f + (k * 37 % 5) * .08f;
                            width = Mathf.Min(width,w * .5f - .1f - x);
                            float drop = (.95f + (k * 13 % 4) * .08f) * h / 1.35f;
                            Block(cloth[k % cloth.Length],new(x + width * .5f,h + .01f - drop * .5f,z),new(width - .04f,drop,.04f))
                                .localRotation = Quaternion.Euler(0,(k % 3 - 1) * 4,0);
                            x += width + .02f;
                        }
                    }
                    Block("Snow",new(0,h + .06f,0),new(w,.03f,thin ? .3f : 1.3f),false);
                    return true;
                }

                case VisualId.FireLadder:
                {
                    // 건물 왼쪽 모서리에 붙은 철제 사다리(벽까지 지지대)
                    const float height = 8.9f;
                    foreach (float x in new[] {-.32f,.32f})
                        Block("Wall",new(x,height * .5f,.45f),new(.07f,height,.07f));
                    for (float y = .3f; y < height - .2f; y += .34f)
                        Block("Wall",new(0,y,.45f),new(.64f,.05f,.05f));
                    for (float y = 1; y < height; y += 2.2f)
                        Block("Wall",new(.5f,y,.45f),new(.36f,.06f,.06f));
                    Block("Snow",new(0,height + .02f,.45f),new(.75f,.05f,.12f),false);
                    return true;
                }

                case VisualId.Rope:
                {
                    // 각 옥상 끝에 박힌 흰 말뚝 두 개와, 그 사이에 묶인 검은 굵은 줄(가운데가 살짝 처진다, 어두운 배경에서도 선으로 보이게)
                    // 줄에는 잡기 범위(트리거)만 있으니 그 너비(틈 + .8)로 건물 끝을 잰다.
                    var reach = slot.GetComponent<BoxCollider>();
                    float half = (reach ? reach.size.x : w) * .5f - .4f, stake = half + .55f;
                    foreach (float x in new[] {-stake,stake})
                    {
                        Block("Snow",new(x,(RopeHeight + .35f) * .5f,0),new(.24f,RopeHeight + .35f,.24f));
                        Round(PrimitiveType.Sphere,"Night",new(x,RopeHeight + .03f,0),new(.2f,.16f,.2f),false); // 줄 매듭
                    }
                    for (int i = 0; i < 2; i++)
                    {
                        float a = i == 0 ? -stake : 0, b = i == 0 ? 0 : stake;
                        float ya = i == 0 ? RopeHeight + .03f : RopeHeight - .05f, yb = i == 0 ? RopeHeight - .05f : RopeHeight + .03f;
                        var piece = Round(PrimitiveType.Cylinder,"Night",new((a + b) * .5f,(ya + yb) * .5f,0),
                            new(.13f,(b - a) * .5f,.13f),false);
                        piece.localRotation = Quaternion.Euler(0,0,90 + Mathf.Atan2(yb - ya,b - a) * Mathf.Rad2Deg);
                    }
                    return true;
                }

                case VisualId.Stairway:
                {
                    // 옥상 끝에서 거리로 내려가는 바깥 계단(뒤쪽 난간). 디딤판 가운데가 경사 판정 면과 맞는다.
                    const int steps = 32;
                    for (int i = 0; i < steps; i++)
                    {
                        float top = -.25f * i - .125f;
                        Block("Wall",new(.5f * i + .25f,top - .1f,0),new(.5f,.2f,2.4f));
                        Block("Snow",new(.5f * i + .2f,top + .01f,.1f),new(.4f,.03f,2f),false);
                    }
                    float angle = Mathf.Atan2(8,16) * Mathf.Rad2Deg;
                    foreach (float z in new[] {-1.2f,1.2f})
                        Block("Wall",new(8,-4.35f,z),new(17.9f,.35f,.12f)).localRotation = Quaternion.Euler(0,0,-angle);
                    Block("Trunk",new(8,-3.05f,1.25f),new(17.9f,.06f,.06f),false).localRotation = Quaternion.Euler(0,0,-angle);
                    for (float x = .5f; x < 16; x += 2.5f)
                        Block("Trunk",new(x,-x * .5f + .5f,1.25f),new(.06f,1f,.06f),false);
                    return true;
                }

                case VisualId.Rooftop:
                {
                    // 공장 건물(팀원 공장 재질): 골함석 외벽, 긴 공장 창, 셔터 문, 옥상 톱날 채광창과 환기구.
                    // 판정 상자는 그대로(옥상 바닥 = 상자 윗면). 옥상 위 구조물은 헬기 빛줄기 아래로만 낮게 둔다.
                    float h = size.y, d = size.z, front = -d * .5f;
                    Transform F(string factory, string fallback, Vector3 at, Vector3 s, bool shadow = false)
                    {
                        var part = Block(fallback,at,s,shadow);
                        var mat = FactoryMaterial(factory);
                        if (mat) part.GetComponent<Renderer>().sharedMaterial = mat;
                        return part;
                    }
                    var rng = new System.Random(Mathf.RoundToInt(w * 31));
                    // 몸통과 콘크리트 밑단
                    F("공장_벽","Wall",new(0,h * .5f,0),new(w,h,d),true);
                    F("공장_앞벽","Night",new(0,.4f,front - .03f),new(w + .06f,.8f,.06f));
                    // 아래층: 긴 공장 창(창살 있음) + 셔터 문
                    float door = w * .28f;
                    for (float x = -w * .5f + 1.8f; x < w * .5f - 1.6f; x += 3.3f)
                    {
                        if (Mathf.Abs(x - door) < 2.4f) continue;
                        bool lit = rng.NextDouble() > .55;
                        F(lit ? "공장_불켜진창" : "공장_앞벽","Night",new(x,2.25f,front - .02f),new(2.6f,1.9f,.03f));
                        for (int m = -1; m <= 1; m++)
                            F("공장_함석어두움","Wall",new(x + m * .87f,2.25f,front - .05f),new(.07f,1.95f,.05f));
                        F("공장_함석어두움","Wall",new(x,2.25f,front - .05f),new(2.6f,.07f,.05f));
                        F("공장_함석","Wall",new(x,1.22f,front - .1f),new(2.8f,.1f,.2f));
                    }
                    F("공장_함석어두움","Wall",new(door,1.45f,front - .03f),new(3.2f,2.9f,.05f));
                    for (float y = .25f; y < 2.9f; y += .24f)
                        F("공장_함석","Wall",new(door,y,front - .07f),new(3.1f,.06f,.04f));
                    F("공장_앞벽","Night",new(door,3.05f,front - .12f),new(3.5f,.3f,.24f));
                    // 위층: 골함석 외벽(세로 골) + 위아래 철 띠 + 높은 창
                    float low = 3.6f, high = h - .5f;
                    F("공장_함석어두움","Wall",new(0,(low + high) * .5f,front - .01f),new(w,high - low,.02f));
                    for (float x = -w * .5f + .2f; x < w * .5f; x += .45f)
                        F("공장_함석","Wall",new(x,(low + high) * .5f,front - .05f),new(.14f,high - low,.06f));
                    foreach (float y in new[] {low,high})
                        F("공장_함석어두움","Wall",new(0,y,front - .1f),new(w + .1f,.26f,.12f));
                    for (float x = -w * .5f + 2.2f; x < w * .5f - 1.5f; x += 4.1f)
                        F(rng.NextDouble() > .5 ? "공장_불켜진창" : "공장_앞벽","Night",new(x,high - 1.2f,front - .09f),new(1.6f,.7f,.03f));
                    // 옥상: 눈 덮인 바닥, 앞 처마 철 테, 뒤쪽 낮은 톱날 채광창과 환기구
                    Block("Snow",new(0,h + .03f,0),new(w,.06f,d),false);
                    F("공장_함석어두움","Wall",new(0,h - .05f,front - .06f),new(w + .12f,.2f,.14f));
                    for (float x = -w * .5f + 1.8f; x < w * .5f - 1.5f; x += 3.4f)
                    {
                        F("공장_옥상","SnowShade",new(x,h + .55f,d * .28f),new(2.9f,1.1f,2.4f))
                            .localRotation = Quaternion.Euler(-14,0,0);
                        F("공장_불켜진창","Glow",new(x,h + .6f,d * .28f - 1.22f),new(2.5f,.55f,.03f))
                            .localRotation = Quaternion.Euler(-14,0,0);
                        Block("Snow",new(x,h + 1.15f,d * .28f + .1f),new(2.8f,.06f,2.2f),false)
                            .localRotation = Quaternion.Euler(-14,0,0);
                    }
                    for (float x = -w * .5f + 3.5f; x < w * .5f - 2; x += 7.3f)
                    {
                        Round(PrimitiveType.Cylinder,"Wall",new(x,h + .35f,d * .02f),new(.55f,.35f,.55f),false);
                        Round(PrimitiveType.Cylinder,"Snow",new(x,h + .72f,d * .02f),new(.7f,.04f,.7f),false);
                    }
                    return true;
                }

                case VisualId.FactoryBackdrop:
                    FactorySkyline(v);
                    return true;

                case VisualId.ResidentWindow:
                    Block("Trunk",new(0,0,.02f),new(1.3f,1.5f,.04f),false);
                    Block("Snow",new(0,-.74f,-.08f),new(1.45f,.08f,.2f),false);
                    Block("Wall",new(0,.8f,-.06f),new(1.4f,.08f,.14f),false);
                    return true;

                // ── 버스 정류장 주변 소품: 판정 없음, 그림자 없음(보이는 그림자 = 판정 그림자) ──
                case VisualId.Kiosk:
                    Block("Uniform",new(0,1,0),new(1.8f,2,1.4f),false);
                    Block("Glow",new(0,1.25f,-.71f),new(1.4f,.6f,.02f),false);
                    Block("Wall",new(0,.55f,-.75f),new(1.6f,.12f,.25f),false);
                    for (int i = 0; i < 4; i++)
                        Block(i % 2 == 0 ? "Icon" : "Prisoner",new(-.55f + i * .37f,.68f,-.78f),new(.3f,.16f,.03f),false);
                    Block("Wall",new(0,2.1f,-.1f),new(2.1f,.15f,1.8f),false);
                    Block("Snow",new(0,2.2f,-.1f),new(2,.07f,1.7f),false);
                    return true;

                case VisualId.Planter:
                    Block("Wall",new(0,.3f,0),new(.9f,.6f,.9f),false);
                    Block("Snow",new(0,.62f,0),new(.85f,.06f,.85f),false);
                    Block("Trunk",new(0,1.4f,0),new(.12f,1.6f,.12f),false);
                    foreach (var (y,angle) in new[] {(1.6f,35f),(1.85f,-40f),(2.05f,25f)})
                        Block("Trunk",new(Mathf.Sign(angle) * .22f,y,0),new(.05f,.6f,.05f),false)
                            .localRotation = Quaternion.Euler(0,0,-angle);
                    Round(PrimitiveType.Sphere,"Snow",new(0,2.25f,0),new(.35f,.15f,.35f),false);
                    return true;

                case VisualId.Mailbox:
                    Block("SirenRed",new(0,.75f,0),new(.45f,.7f,.4f),false);
                    Round(PrimitiveType.Cylinder,"SirenRed",new(0,1.1f,0),new(.45f,.06f,.4f),false);
                    Block("Night",new(0,.95f,-.21f),new(.28f,.05f,.02f),false);
                    Block("Wall",new(0,.2f,0),new(.12f,.4f,.12f),false);
                    Block("Snow",new(0,1.16f,0),new(.4f,.05f,.36f),false);
                    return true;

                case VisualId.BikeRack:
                    Block("Wall",new(0,.05f,0),new(2.2f,.08f,.3f),false);
                    foreach (float x in new[] {-.6f,.55f})
                    {
                        foreach (float dx in new[] {-.42f,.42f})
                            Round(PrimitiveType.Cylinder,"Trunk",new(x + dx,.36f,0),new(.66f,.02f,.66f),false)
                                .localRotation = Quaternion.Euler(90,0,0);
                        Block("Uniform",new(x,.55f,0),new(.85f,.05f,.05f),false);
                        Block("Trunk",new(x - .1f,.75f,0),new(.25f,.05f,.06f),false);
                    }
                    return true;

                case VisualId.Snowman:
                    Round(PrimitiveType.Sphere,"Snow",new(0,.42f,0),new(.85f,.8f,.85f),false);
                    Round(PrimitiveType.Sphere,"Snow",new(0,1.0f,0),new(.6f,.58f,.6f),false);
                    Round(PrimitiveType.Sphere,"Snow",new(0,1.45f,0),new(.42f,.42f,.42f),false);
                    Round(PrimitiveType.Cylinder,"Night",new(0,1.72f,0),new(.32f,.12f,.32f),false);
                    Round(PrimitiveType.Sphere,"Meat",new(0,1.45f,-.22f),new(.06f,.06f,.18f),false);
                    Block("Trunk",new(.45f,1.05f,0),new(.5f,.04f,.04f),false).localRotation = Quaternion.Euler(0,0,25);
                    Block("Trunk",new(-.45f,1.05f,0),new(.5f,.04f,.04f),false).localRotation = Quaternion.Euler(0,0,-25);
                    return true;

                case VisualId.Helicopter:
                    // 멀리 떠 있는 경찰 헬기(그림자 없음)
                    Block("Uniform",new(0,0,0),new(3.2f,1.4f,1.6f),false);
                    Block("Night",new(-1.2f,.15f,0),new(.9f,.8f,1.5f),false);
                    Block("Uniform",new(2.6f,.25f,0),new(2.6f,.3f,.3f),false);
                    Block("Uniform",new(3.85f,.7f,0),new(.25f,1,.12f),false);
                    Block("Wall",new(0,.95f,0),new(6f,.05f,.25f),false);
                    Block("Wall",new(0,.95f,0),new(.25f,.05f,6f),false);
                    foreach (float z in new[] {-.6f,.6f})
                        Block("Wall",new(0,-.95f,z),new(2.8f,.07f,.07f),false);
                    Block("SirenRed",new(.2f,.8f,0),new(.2f,.12f,.2f),false);
                    return true;
            }
            return false;
        }

        // 팀원 공장 재질(Assets/_Game/공장시험). 없으면 null → 기본 단색 재질을 쓴다.
        static Material FactoryMaterial(string name) =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/공장시험/" + name + ".mat");

        // 옥상 뒤 먼 공장 지대(월드 좌표, 루트 = (0, 지면, 0)): 팀원 공장 건물 모델(Factory_Row2) + 높은 굴뚝.
        static void FactorySkyline(Transform v)
        {
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/모델/Factory_Row2.fbx");
            var tall = FactoryMaterial("공장_큰건물");
            if (model)
                foreach (var (x,z,height,yaw) in new[] {(528f,58f,15f,0f),(566f,64f,18f,180f),(600f,56f,14f,0f)})
                {
                    var root = new GameObject("Factory Row").transform;
                    root.SetParent(v,false);
                    root.localPosition = new Vector3(x,-.2f,z);
                    root.localRotation = Quaternion.Euler(0,yaw,0);
                    var building = Object.Instantiate(model).transform;
                    building.name = "Model";
                    var renderers = building.GetComponentsInChildren<Renderer>();
                    if (renderers.Length == 0) { Object.DestroyImmediate(building.gameObject); continue; }
                    var bounds = renderers[0].bounds;
                    foreach (var r in renderers) bounds.Encapsulate(r.bounds);
                    float scale = height / Mathf.Max(.01f,bounds.size.y);
                    building.SetParent(root,false);
                    building.localScale *= scale;
                    building.localPosition = new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z) * scale;
                    foreach (var t in building.GetComponentsInChildren<Transform>()) t.gameObject.layer = v.gameObject.layer;
                    foreach (var r in renderers) r.shadowCastingMode = ShadowCastingMode.Off;
                    foreach (var c in building.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                }
            // 높은 굴뚝(꼭대기에 빨간 항공 표시등)
            foreach (var (x,z,height) in new[] {(519f,52f,26f),(546f,60f,31f),(583f,54f,24f)})
            {
                var stack = Shape(v,PrimitiveType.Cylinder,"Wall",new(x,height * .5f,z),new(1.8f,height * .5f,1.8f));
                if (tall) stack.GetComponent<Renderer>().sharedMaterial = tall;
                stack.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                foreach (float y in new[] {height * .7f,height * .9f})
                    Shape(v,PrimitiveType.Cylinder,"Night",new(x,y,z),new(1.95f,.25f,1.95f))
                        .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Shape(v,PrimitiveType.Sphere,"SirenRed",new(x,height + .3f,z),Vector3.one * .5f)
                    .GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
        }
    }
}
