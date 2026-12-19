using System;
using System.IO;
using UnityEngine;

namespace LightEscape.Editor
{
    // 소리 파일이 없는 칸을 위한 임시 합성음. Assets/_Game/Audio/Generated 에 wav로 한 번만 만든다.
    // 같은 칸에 사람이 넣은 파일이 있으면 그 파일이 우선한다(AudioCatalogSetup).
    static class SoundSynth
    {
        public const string Folder = "Assets/_Game/Audio/Generated";
        const int Rate = 44100;

        // 파일 이름에 소리 칸 이름이 들어가야 자동 연결된다.
        static readonly (string name, Func<float[]> make)[] Sounds =
        {
            ("Gen_Twig",Twig), ("Gen_IceCrack",IceCrack), ("Gen_MetalCan",MetalCan), ("Gen_Land",Land),
            ("Gen_Growl",Growl), ("Gen_Bark",Bark), ("Gen_DogEat",DogEat),
            ("Gen_Caught",Caught), ("Gen_Respawn",Respawn), ("Gen_Checkpoint",Checkpoint),
            ("Gen_FenceOpen",FenceOpen), ("Gen_MeatPick",MeatPick), ("Gen_MeatThrow",MeatThrow),
            ("Gen_Surface",Surface), ("Gen_BuryIn",BuryIn), ("Gen_BuryOut",BuryOut),
            ("Gen_Grab",Grab), ("Gen_Hide",Hide), ("Gen_Mirror",Mirror),
            ("Gen_Ambience",Ambience), ("Gen_Wind",Wind), ("Gen_LightTone",LightTone),
            ("Gen_Heart",Heart), ("Gen_Heli",Heli),
        };

        // 없는 파일만 만든다. 새로 만든 게 있으면 true.
        public static bool EnsureFiles()
        {
            string dir = Path.Combine(Application.dataPath,"_Game/Audio/Generated");
            Directory.CreateDirectory(dir);
            bool made = false;
            foreach (var (name,make) in Sounds)
            {
                string path = Path.Combine(dir,name + ".wav");
                if (File.Exists(path)) continue;
                WriteWav(path,make());
                made = true;
            }
            return made;
        }

        // ── 도구 ──
        static System.Random rng;
        static float Noise() => (float)rng.NextDouble() * 2 - 1;
        static float[] Buffer(float seconds, int seed)
        {
            rng = new System.Random(seed);
            return new float[Mathf.CeilToInt(seconds * Rate)];
        }
        static float T(int i) => i / (float)Rate;
        static float Sin(float hz, float t) => Mathf.Sin(2 * Mathf.PI * hz * t);

        // 한 극 저역 통과(cutoff Hz)
        sealed class Low
        {
            float y;
            public float Run(float x, float hz)
            {
                float a = 1 - Mathf.Exp(-2 * Mathf.PI * hz / Rate);
                return y += a * (x - y);
            }
        }

        // 짧은 소음 알갱이(눈 밟는 소리, 바스락)
        static void Grain(float[] b, float at, float length, float gain, float cutoff, float decay)
        {
            var low = new Low();
            int start = (int)(at * Rate), n = (int)(length * Rate);
            for (int i = 0; i < n && start + i < b.Length; i++)
                b[start + i] += low.Run(Noise(),cutoff) * gain * Mathf.Exp(-T(i) * decay);
        }

        // 짧게 울리는 쇠·얼음 소리
        static void Ring(float[] b, float at, float hz, float gain, float decay)
        {
            int start = (int)(at * Rate);
            for (int i = 0; start + i < b.Length; i++)
            {
                float e = Mathf.Exp(-T(i) * decay);
                if (e < .001f) break;
                b[start + i] += Sin(hz,T(i)) * gain * e;
            }
        }

        static void Thump(float[] b, float at, float hz, float gain, float decay)
        {
            int start = (int)(at * Rate);
            for (int i = 0; start + i < b.Length; i++)
            {
                float t = T(i), e = Mathf.Exp(-t * decay);
                if (e < .001f) break;
                b[start + i] += Sin(hz * (1 + .6f * Mathf.Exp(-t * 30)),t) * gain * e * Mathf.Min(1,t * 400);
            }
        }

        static float[] Normalize(float[] b, float peak = .8f)
        {
            float max = .0001f;
            foreach (float v in b) max = Mathf.Max(max,Mathf.Abs(v));
            for (int i = 0; i < b.Length; i++) b[i] *= peak / max;
            // 끝 10ms 페이드 아웃(딸깍 소리 방지)
            int fade = Mathf.Min(b.Length,Rate / 100);
            for (int i = 0; i < fade; i++) b[b.Length - 1 - i] *= i / (float)fade;
            return b;
        }

        // 반복 재생용: 끝부분을 앞부분에 겹쳐 이음매를 없앤다.
        static float[] Loop(float[] b, float overlap)
        {
            int o = (int)(overlap * Rate), n = b.Length - o;
            var result = new float[n];
            for (int i = 0; i < n; i++) result[i] = b[i];
            for (int i = 0; i < o; i++)
            {
                float k = i / (float)o;
                result[i] = b[i] * k + b[n + i] * (1 - k);
            }
            float max = .0001f;
            foreach (float v in result) max = Mathf.Max(max,Mathf.Abs(v));
            for (int i = 0; i < n; i++) result[i] *= .8f / max;
            return result;
        }

        // ── 한 번 울리는 소리 ──
        static float[] Twig()
        {
            var b = Buffer(.3f,11);
            Grain(b,0,.06f,1,6000,70);
            Grain(b,.025f,.05f,.8f,4500,90);
            Grain(b,.07f,.08f,.5f,3000,60);
            Ring(b,0,1750,.35f,90);
            Thump(b,0,180,.3f,40);
            return Normalize(b);
        }

        static float[] IceCrack()
        {
            var b = Buffer(.9f,12);
            Thump(b,0,90,.6f,12);
            float t = 0;
            for (int k = 0; t < .7f; k++)
            {
                Ring(b,t,1800 + (float)rng.NextDouble() * 2600,.35f * (1 - t),70 + k * 3);
                Grain(b,t,.02f,.5f * (1 - t),7000,150);
                t += .012f + (float)rng.NextDouble() * .05f * (1 + t * 4);
            }
            return Normalize(b);
        }

        static float[] MetalCan()
        {
            var b = Buffer(.8f,13);
            Grain(b,0,.03f,.8f,8000,120);
            foreach (var (hz,decay) in new[] {(520f,6f),(1310f,9f),(2230f,12f),(3470f,16f)})
                Ring(b,0,hz,.3f,decay);
            Ring(b,.16f,1310,.12f,14);
            Ring(b,.16f,2230,.1f,18);
            return Normalize(b,.7f);
        }

        static float[] Land()
        {
            var b = Buffer(.3f,14);
            Thump(b,0,70,1,22);
            Grain(b,0,.18f,.5f,1800,25);
            return Normalize(b,.7f);
        }

        static float[] Growl()
        {
            var b = Buffer(1.3f,15);
            var low = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float env = Mathf.Min(1,t / .2f) * Mathf.Min(1,(1.3f - t) / .25f);
                float rough = .5f + .5f * Sin(68 + 6 * Sin(3,t),t);
                b[i] = low.Run(Noise() * rough,420) * env + Sin(72,t) * .25f * env * rough;
            }
            return Normalize(b,.75f);
        }

        static float[] Bark()
        {
            var b = Buffer(.75f,16);
            foreach (float start in new[] {0f,.3f})
            {
                var low = new Low();
                float phase = 0;
                int s = (int)(start * Rate), n = (int)(.2f * Rate);
                for (int i = 0; i < n && s + i < b.Length; i++)
                {
                    float t = T(i);
                    float hz = Mathf.Lerp(620,330,t / .2f);
                    phase += hz / Rate;
                    float saw = 2 * (phase - Mathf.Floor(phase)) - 1;
                    float env = Mathf.Min(1,t / .008f) * Mathf.Exp(-t * 14);
                    b[s + i] += low.Run(saw * .8f + Noise() * .4f,1600) * env;
                }
            }
            return Normalize(b,.8f);
        }

        static float[] DogEat()
        {
            var b = Buffer(1.1f,17);
            for (float t = 0; t < .95f; t += .17f + (float)rng.NextDouble() * .06f)
            {
                Grain(b,t,.09f,.8f,900,35);
                Thump(b,t,140,.25f,40);
            }
            return Normalize(b,.6f);
        }

        static float[] Caught()
        {
            var b = Buffer(1f,18);
            Thump(b,0,48,1,5);
            var low = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] += low.Run(Noise(),300 + 3000 * t) * .35f * Mathf.Exp(-t * 3);
                b[i] += (Sin(233,t) + Sin(247,t)) * .12f * Mathf.Exp(-t * 4) * Mathf.Min(1,t * 60);
            }
            return Normalize(b,.8f);
        }

        static float[] Respawn()
        {
            var b = Buffer(.8f,19);
            var low = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = low.Run(Noise(),200 + 2200 * t) * Mathf.Sin(Mathf.PI * t / .8f) * .5f;
            }
            return Normalize(b,.45f);
        }

        static float[] Checkpoint()
        {
            var b = Buffer(1.3f,20);
            Ring(b,0,880,.35f,3.5f);
            Ring(b,0,1760,.1f,6);
            Ring(b,.12f,1318.5f,.3f,3.5f);
            Ring(b,.12f,2637,.08f,6);
            return Normalize(b,.5f);
        }

        static float[] FenceOpen()
        {
            var b = Buffer(1f,21);
            for (float t = 0; t < .7f; t += .05f + (float)rng.NextDouble() * .09f)
            {
                Ring(b,t,900 + (float)rng.NextDouble() * 1800,.25f,30);
                Grain(b,t,.03f,.3f,6000,100);
            }
            Thump(b,.62f,95,.6f,14);
            return Normalize(b,.7f);
        }

        static float[] MeatPick()
        {
            var b = Buffer(.35f,22);
            Grain(b,0,.2f,1,700,20);
            Thump(b,0,210,.3f,30);
            return Normalize(b,.55f);
        }

        static float[] MeatThrow()
        {
            var b = Buffer(.45f,23);
            var low = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = low.Run(Noise(),600 + 2500 * Mathf.Sin(Mathf.PI * t / .45f)) * Mathf.Sin(Mathf.PI * t / .45f);
            }
            return Normalize(b,.5f);
        }

        static float[] Surface()
        {
            var b = Buffer(.9f,24);
            Grain(b,0,.5f,1,2200,8);
            for (int k = 0; k < 7; k++)
            {
                float at = .05f + (float)rng.NextDouble() * .6f;
                int s = (int)(at * Rate), n = (int)(.06f * Rate);
                float from = 300 + (float)rng.NextDouble() * 300;
                for (int i = 0; i < n && s + i < b.Length; i++)
                {
                    float t = T(i);
                    b[s + i] += Sin(from + 9000 * t,t) * .2f * Mathf.Exp(-t * 50);
                }
            }
            return Normalize(b,.6f);
        }

        static float[] BuryIn()
        {
            var b = Buffer(.7f,25);
            for (float t = 0; t < .5f; t += .03f + (float)rng.NextDouble() * .04f)
                Grain(b,t,.08f,.6f + (float)rng.NextDouble() * .4f,1500,30);
            Thump(b,0,85,.4f,15);
            return Normalize(b,.6f);
        }

        static float[] BuryOut()
        {
            var b = Buffer(.55f,26);
            for (float t = 0; t < .35f; t += .025f + (float)rng.NextDouble() * .04f)
                Grain(b,t,.07f,.5f + (float)rng.NextDouble() * .4f,2600,35);
            return Normalize(b,.55f);
        }

        static float[] Grab()
        {
            var b = Buffer(.22f,27);
            Grain(b,0,.15f,1,1300,30);
            Thump(b,0,160,.3f,50);
            return Normalize(b,.45f);
        }

        static float[] Hide()
        {
            var b = Buffer(.4f,28);
            Grain(b,0,.3f,.7f,1100,12);
            Grain(b,.12f,.2f,.5f,1600,18);
            return Normalize(b,.35f);
        }

        static float[] Mirror()
        {
            var b = Buffer(1.4f,29);
            foreach (float hz in new[] {2093f,2637f,3136f,4186f})
            {
                for (int i = 0; i < b.Length; i++)
                {
                    float t = T(i);
                    b[i] += Sin(hz,t) * .2f * Mathf.Min(1,t / .05f) * Mathf.Exp(-t * 2.5f) * (.7f + .3f * Sin(7,t));
                }
            }
            return Normalize(b,.5f);
        }

        // ── 계속 깔리는 소리(반복 재생) ──
        static float[] Ambience()
        {
            var b = Buffer(8.5f,30);
            var low = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), wobble = .75f + .25f * Sin(.25f,t);
                b[i] = (Sin(55,t) * .5f + Sin(82.5f,t) * .3f + Sin(110,t) * .1f) * wobble + low.Run(Noise(),120) * .6f;
            }
            return Loop(b,.5f);
        }

        static float[] Wind()
        {
            var b = Buffer(6.5f,31);
            var low = new Low();
            var air = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float gust = .55f + .45f * Mathf.Sin(2 * Mathf.PI * (t / 6.5f)) * Mathf.Sin(2 * Mathf.PI * (t / 2.1f) + 1);
                float n = Noise();
                b[i] = (low.Run(n,500 + 900 * gust) - air.Run(n,120) * .8f) * gust;
            }
            return Loop(b,.5f);
        }

        static float[] LightTone()
        {
            var b = Buffer(4.25f,32);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                b[i] = (Sin(2093,t) * .6f + Sin(2100,t) * .4f) * (.8f + .2f * Sin(4,t));
            }
            return Loop(b,.25f);
        }

        static float[] Heart()
        {
            var b = Buffer(.85f,33);
            Thump(b,0,52,1,16);
            Thump(b,.26f,46,.7f,18);
            return Normalize(b,.85f);
        }

        static float[] Heli()
        {
            var b = Buffer(2.25f,34);
            var low = new Low();
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i);
                float blade = Mathf.Pow(.5f + .5f * Sin(12,t),6);
                b[i] = low.Run(Noise(),700) * (.25f + blade) + Sin(36,t) * .25f * (.4f + blade);
            }
            return Loop(b,.25f);
        }

        // ── wav 쓰기(16비트 모노) ──
        static void WriteWav(string path, float[] samples)
        {
            using var stream = new FileStream(path,FileMode.Create);
            using var w = new BinaryWriter(stream);
            int bytes = samples.Length * 2;
            w.Write(new[] {'R','I','F','F'});
            w.Write(36 + bytes);
            w.Write(new[] {'W','A','V','E','f','m','t',' '});
            w.Write(16);
            w.Write((short)1);
            w.Write((short)1);
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(new[] {'d','a','t','a'});
            w.Write(bytes);
            foreach (float s in samples)
                w.Write((short)Mathf.Clamp(Mathf.RoundToInt(s * 32767),-32768,32767));
        }
    }
}
