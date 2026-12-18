using UnityEngine;

namespace LightEscape.UI
{
    public static class IconFactory
    {
        public enum Symbol { Frost, Ring, Alert, Meat, Cover, Arrow, Cutters, Spacebar, Drop, Cold, Lungs, MeatToss, KeyF, KeyA, KeyD, KeyS }

        public static Sprite Create(Symbol symbol)
        {
            int size = symbol == Symbol.Frost ? 256 : 96;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false)
                { wrapMode = TextureWrapMode.Clamp, name = symbol.ToString() };
            var pixels = new Color32[size*size];
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++)
            {
                var p = new Vector2(x+.5f,y+.5f) * (2f/size) - Vector2.one;
                float a = Mathf.Abs(p.x), b = Mathf.Abs(p.y);
                float opacity = 0;
                switch (symbol)
                {
                    case Symbol.Cutters:
                        if ((p.y < .17f && p.y > -.88f && Mathf.Abs(a + .42f*p.y - .1f)<.09f) ||
                            (p.y > .12f && p.y < .8f && Mathf.Abs(a-.14f-.24f*Mathf.Sin((p.y-.12f)*4.6f))<.092f) ||
                            (p-Vector2.up*.12f).magnitude<.18f) opacity=1;
                        break;
                    case Symbol.Spacebar:
                        // 긴 키캡, 스페이스바의 오목한 표시와 누르는 화살표
                        if ((Mathf.Abs(Mathf.Max(a,Mathf.Abs(p.y+.39f)*1.94f)-.91f)<.06f) ||
                            (a<.51f && Mathf.Abs(p.y+.48f)<.055f) ||
                            (Mathf.Abs(a-.49f)<.027f && p.y>-.48f && p.y<-.28f) ||
                            (a<.038f && p.y>.27f && p.y<.9f) ||
                            (a<.21f && Mathf.Abs(p.y-.25f-a*1.9f)<.09f)) opacity=1;
                        break;
                    case Symbol.Arrow:
                        if ((b < .095f && p.x > -.58f && p.x < .54f) ||
                            (b < .5f && Mathf.Abs(b + p.x - .55f) < .13f) ||
                            Mathf.Abs(Mathf.Max(a,b)-.86f)<.045f) opacity = 1;
                        break;
                    case Symbol.Frost:
                        float edge = Mathf.Max(a,b) + .13f*Mathf.PerlinNoise(x*.085f,y*.085f);
                        opacity = Mathf.InverseLerp(.78f,1.05f,edge);
                        break;
                    case Symbol.Cold:
                        // 덜덜 떠는 얼굴: 동그란 얼굴, 꼭 감은 눈(가로선), 이를 딱딱 부딪치는 지그재그 입
                        float zig = Mathf.PingPong((p.x + 1) * 7, 1) * 2 - 1;
                        if (p.magnitude < .74f && !(
                                (Mathf.Abs(Mathf.Abs(p.x) - .27f) < .13f && Mathf.Abs(p.y - .2f) < .045f) ||
                                (a < .4f && Mathf.Abs(p.y + .3f - .075f * zig) < .05f)))
                            opacity = 1;
                        // 얼굴 양옆의 떨림 표시
                        if (Mathf.Abs(p.y) < .42f && Mathf.Abs(a - .875f - .04f * Mathf.Sin(p.y * 16)) < .03f) opacity = 1;
                        break;
                    case Symbol.Lungs:
                        // 폐 두 쪽 + 기관지(가운데 관에서 양쪽으로 갈라짐)
                        float lobe = Mathf.Pow((a - .4f) / .34f, 2) + Mathf.Pow((p.y + .14f) / .7f, 2);
                        if ((lobe < 1 && a > .1f) ||
                            (a < .07f && p.y > .05f && p.y < .9f) ||
                            (a < .36f && Mathf.Abs(p.y - .12f + .55f * a) < .065f)) opacity = 1;
                        break;
                    case Symbol.Drop:
                        // 아래쪽 원 + 위로 뾰족한 물방울
                        var bulb = p - Vector2.up * -.3f;
                        if (bulb.magnitude < .56f ||
                            (p.y > -.3f && p.y < .9f && a < .56f * (.9f - p.y) / 1.2f)) opacity = 1;
                        break;
                    case Symbol.KeyF:
                        // 키보드 키캡 테두리 + 도형으로 그린 F 모양(글자 컴포넌트가 아닌 그림)
                        if (Mathf.Abs(Mathf.Max(a,b)-.86f) < .065f ||
                            (p.x > -.32f && p.x < -.12f && p.y > -.52f && p.y < .52f) ||
                            (p.x > -.32f && p.x < .36f && p.y > .33f && p.y < .52f) ||
                            (p.x > -.32f && p.x < .22f && p.y > -.08f && p.y < .1f)) opacity = 1;
                        break;
                    case Symbol.KeyA:
                    case Symbol.KeyD:
                    case Symbol.KeyS:
                        // 키캡 테두리 + 도형으로 그린 A / D / S 모양(글자 컴포넌트가 아닌 그림)
                        if (Mathf.Abs(Mathf.Max(a,b)-.86f) < .065f || Glyph(symbol,p)) opacity = 1;
                        break;
                    case Symbol.MeatToss:
                        // 오른쪽 아래 고기 덩어리 + 위로 휘어 왼쪽(뒤쪽)으로 떨어지는 화살표
                        var arc = p - new Vector2(-.05f,-.3f);
                        var chunk = p - new Vector2(.5f,-.5f);
                        if (chunk.magnitude < .3f ||
                            (Mathf.Abs(chunk.y - chunk.x) < .1f && chunk.x > -.05f && chunk.x < .4f) ||
                            (chunk - new Vector2(.36f,.42f)).magnitude < .1f ||
                            (Mathf.Abs(arc.magnitude - .58f) < .075f && arc.y > 0 && arc.x > -.6f) ||
                            (p.y < -.25f && p.y > -.85f && Mathf.Abs(p.x + .63f) < .3f * (p.y + .85f) / .6f)) opacity = 1;
                        break;
                    case Symbol.Ring:
                        if (Mathf.Abs(p.magnitude-.88f)<.095f) opacity=1;
                        break;
                    case Symbol.Alert:
                        if ((a<.13f && p.y>-.15f && p.y<.62f) ||
                            (p+Vector2.up*.44f).magnitude<.145f) opacity=1;
                        break;
                    case Symbol.Meat:
                        if ((p+Vector2.one*.24f).magnitude<.53f ||
                            (a<.7f && Mathf.Abs(p.y-p.x)<.18f) ||
                            (p-new Vector2(.48f,.72f)).magnitude<.18f ||
                            (p-new Vector2(.72f,.48f)).magnitude<.18f) opacity=1;
                        break;
                    case Symbol.Cover:
                        if (a<.8f && Mathf.Abs(p.y+.5f*a-.35f)<.14f ||
                            (p+Vector2.up*.4f).magnitude<.23f) opacity=1;
                        break;
                }
                pixels[y*size+x] = new Color(1,1,1,opacity);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return Sprite.Create(texture,new Rect(0,0,size,size),Vector2.one*.5f,100,0,SpriteMeshType.FullRect);
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            var ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a,ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude;
        }

        // 키캡 안쪽의 A, D, S 모양을 선분과 호로 그린다.
        static bool Glyph(Symbol symbol, Vector2 p)
        {
            const float w = .095f;
            switch (symbol)
            {
                case Symbol.KeyA:
                    return Segment(p,new(-.38f,-.5f),new(0,.5f)) < w || Segment(p,new(.38f,-.5f),new(0,.5f)) < w ||
                        (Mathf.Abs(p.y + .12f) < .075f && Mathf.Abs(p.x) < .2f);
                case Symbol.KeyD:
                {
                    if (p.x > -.36f && p.x < -.17f && Mathf.Abs(p.y) < .52f) return true;
                    var q = p - new Vector2(-.22f,0);
                    float r = q.magnitude;
                    return q.x > 0 && r > .33f && r < .52f;
                }
                case Symbol.KeyS:
                {
                    var top = p - new Vector2(0,.25f);
                    var low = p - new Vector2(0,-.25f);
                    bool upper = Mathf.Abs(top.magnitude - .26f) < .085f && !(top.x > 0 && top.y < 0) && !(top.x > .1f && top.y > 0 && top.y < .12f);
                    bool lower = Mathf.Abs(low.magnitude - .26f) < .085f && !(low.x < 0 && low.y > 0) && !(low.x < -.1f && low.y < 0 && low.y > -.12f);
                    return upper || lower;
                }
            }
            return false;
        }

        public static Sprite Create(bool ring)
        {
            const int size = 192;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = ring ? "Exposure arc" : "Eye",
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = (new Vector2(x + .5f, y + .5f) / size - Vector2.one * .5f) * 2;
                float r = p.magnitude;
                float lid = Mathf.Abs(p.y) - .44f * (1 - p.x * p.x / .81f);
                float distance = ring ? Mathf.Abs(r - .89f) - .075f :
                    Mathf.Min(Mathf.Abs(lid) - .054f, r - .24f);
                pixels[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(.5f - distance * size / 2));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var bounds = ring ? new Rect(0, size / 2, size, size / 2) : new Rect(0, 0, size, size);
            return Sprite.Create(texture, bounds, Vector2.one * .5f,
                100, 0, SpriteMeshType.FullRect);
        }
    }
}
