using UnityEngine;

namespace LightEscape.UI
{
    public static class IconFactory
    {
        public enum Symbol { Frost, Ring, Alert, Meat, Cover, Arrow, Cutters, Spacebar }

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
