using LightEscape.Audio;
using UnityEditor;
using UnityEngine;

namespace LightEscape.Editor
{
    // 소리 표(Assets/_Game/Resources/AudioCatalog.asset)가 없으면 만들고, 모든 소리 칸을 채워 둔다.
    // Assets/_Game/Audio 폴더의 소리 파일은 파일 이름을 보고 빈 칸에 자동으로 넣는다(이미 넣은 칸은 건드리지 않는다).
    // 메뉴 Tools/Light Escape/Audio Catalog 로 표를 바로 연다.
    [InitializeOnLoad]
    static class AudioCatalogSetup
    {
        const string Path = "Assets/_Game/Resources/AudioCatalog.asset";
        const string Folder = "Assets/_Game/Audio";

        // 파일 이름(소문자)에 이 글자가 들어 있으면 그 칸으로 간다.
        static readonly (string key, Cue cue, float volume)[] CueNames =
        {
            // 받은 파일들(파일 이름 그대로)
            ("cartoonjump",Cue.Caught,.8f), ("blizzardtransition",Cue.Respawn,.6f), ("reload",Cue.Checkpoint,.5f),
            ("itempickup",Cue.MeatPickup,.35f), ("openingmetaldoor",Cue.FenceOpen,1f), ("throwingclothes",Cue.Hide,.5f),
            ("watersplash",Cue.Surface,.7f),
            ("heavybreath",Cue.Gasp,.8f), ("breathing",Cue.Gasp,.8f),
            ("woodcrack",Cue.Twig,.9f),
            ("swordclash",Cue.FenceSnip,.8f), ("buseffect",Cue.Bus,.8f),
            ("snowfoot",Cue.StepSnow,.45f), ("footsnow",Cue.StepSnow,.45f),
            ("hardfoot",Cue.StepHard,.45f), ("land",Cue.Land,.6f),
            ("twig",Cue.Twig,.8f), ("icecrack",Cue.IceCrack,.8f), ("metalcan",Cue.MetalCan,.8f),
            ("growl",Cue.DogGrowl,.8f), ("bark",Cue.DogBark,.85f), ("dogeat",Cue.DogEat,.7f),
            ("caught",Cue.Caught,.8f), ("respawn",Cue.Respawn,.6f), ("checkpoint",Cue.Checkpoint,.6f),
            ("snip",Cue.FenceSnip,.8f), ("fenceopen",Cue.FenceOpen,.8f),
            ("meatpick",Cue.MeatPickup,.7f), ("meatthrow",Cue.MeatThrow,.7f),
            ("dive",Cue.Dive,.7f), ("surface",Cue.Surface,.7f), ("buryin",Cue.BuryIn,.7f), ("buryout",Cue.BuryOut,.7f),
            ("grab",Cue.Grab,.6f), ("hide",Cue.Hide,.6f), ("mirror",Cue.MirrorFlash,.8f), ("policealert",Cue.PoliceAlert,.8f),
        };

        static AudioCatalogSetup()
        {
            EditorApplication.delayCall += () => Ensure();
            // Play를 누르는 순간(아직 편집 모드)에도 한 번 맞춘다. 스크립트가 Play 직전에만 다시 컴파일되면
            // delayCall은 플레이 중이라 건너뛰므로, 표가 비어 소리가 하나도 안 나던 문제를 막는다.
            EditorApplication.playModeStateChanged += state =>
            {
                if (state is PlayModeStateChange.ExitingEditMode or PlayModeStateChange.EnteredEditMode) Ensure(true);
            };
        }

        static AudioCatalog Ensure(bool force = false)
        {
            if (!force && EditorApplication.isPlayingOrWillChangePlaymode) return null;
            if (EditorApplication.isPlaying) return null;
            // 파일이 없는 칸을 위한 합성음(한 번만 만든다).
            if (SoundSynth.EnsureFiles()) AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(Path);
            if (!catalog)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Resources"))
                    AssetDatabase.CreateFolder("Assets/_Game","Resources");
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                catalog.EnsureAllCues();
                AssetDatabase.CreateAsset(catalog,Path);
            }
            bool changed = catalog.EnsureAllCues();
            changed |= AutoAssign(catalog);
            if (changed)
            {
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            return catalog;
        }

        static bool Generated(Object clip) =>
            clip && AssetDatabase.GetAssetPath(clip).StartsWith(SoundSynth.Folder + "/");

        static bool Managed(Object clip) =>
            clip && AssetDatabase.GetAssetPath(clip).StartsWith(Folder + "/");

        // 칸이 비었거나 합성음만 들어 있으면 새로 채울 수 있다(사람이 넣은 파일은 건드리지 않는다).
        static bool Replaceable(AudioClip[] clips)
        {
            if (clips == null) return true;
            // 소리 폴더에서 자동으로 넣은 칸은 파일 이름 규칙대로 다시 맞춘다(다른 곳에서 직접 넣은 파일만 지킨다).
            foreach (var clip in clips) if (clip && !Managed(clip)) return false;
            return true;
        }

        static bool AutoAssign(AudioCatalog catalog)
        {
            if (!AssetDatabase.IsValidFolder(Folder)) return false;
            var found = new System.Collections.Generic.Dictionary<Cue,System.Collections.Generic.List<AudioClip>>();
            var volumes = new System.Collections.Generic.Dictionary<Cue,float>();
            AudioClip cold = null, crowd = null, boat = null, ladder = null, cart = null, concrete = null, music = null, siren = null, wind = null, heart = null, heli = null, underwater = null, ambience = null, tone = null;
            // 사람이 넣은 파일을 먼저 보고, 합성음은 그 칸에 파일이 없을 때만 쓴다.
            var paths = new System.Collections.Generic.List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip",new[] {Folder}))
                paths.Add(AssetDatabase.GUIDToAssetPath(guid));
            paths.Sort((a,b) => a.StartsWith(SoundSynth.Folder).CompareTo(b.StartsWith(SoundSynth.Folder)));
            foreach (var path in paths)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (!clip) continue;
                bool generated = Generated(clip);
                string name = clip.name.ToLowerInvariant().Replace("_","").Replace(" ","").Replace("-","").Replace("sound","");
                if (name.Contains("siren")) { siren ??= clip; continue; }
                // 추워 떠는 소리 파일 이름에 "music"이 들어 있어 음악보다 먼저 본다.
                if (name.Contains("shiver") || name.Contains("cold")) { cold ??= clip; continue; }
                if (name.Contains("horror") || name.Contains("thriller") || name.Contains("bgm") || name.Contains("music")) { music ??= clip; continue; }
                if (name.Contains("concrete")) { concrete ??= clip; continue; }
                if (name.Contains("ladder")) { ladder ??= clip; continue; }
                if (name.Contains("boat")) { boat ??= clip; continue; }
                if (name.Contains("crowd")) { crowd ??= clip; continue; }
                if (name.Contains("orecart")) { cart ??= clip; continue; }
                if (name.Contains("softwind")) { ambience ??= clip; continue; }
                if (name.Contains("wind")) { wind ??= clip; continue; }
                if (name.Contains("heart")) { heart ??= clip; continue; }
                // 헬기는 계속 도는 소리를 우선(지나가는 소리 "flying over"는 다른 게 없을 때만)
                if (name.Contains("heli")) { if (!heli || (heli.name.ToLowerInvariant().Contains("flying") && !name.Contains("flying"))) heli = clip; continue; }
                if (name.Contains("underwater") || name.Contains("diving")) { underwater ??= clip; continue; }
                if (name.Contains("ambience") || name.Contains("drone")) { ambience ??= clip; continue; }
                if (name.Contains("lighttone")) { tone ??= clip; continue; }
                foreach (var (key,cue,volume) in CueNames)
                {
                    if (!name.Contains(key)) continue;
                    if (!found.TryGetValue(cue,out var list)) found[cue] = list = new();
                    if (generated && list.Count > 0) break;
                    list.Add(clip);
                    volumes[cue] = volume;
                    break;
                }
            }

            bool changed = false;
            bool Same(AudioClip[] a, AudioClip[] b)
            {
                if (a == null || a.Length != b.Length) return false;
                for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
                return true;
            }
            void Set(Cue cue, AudioClip[] clips, float volume)
            {
                var slot = catalog.Find(cue);
                if (slot == null || !Replaceable(slot.clips) || Same(slot.clips,clips)) return;
                slot.clips = clips;
                slot.volume = volume;
                slot.maxSeconds = 0;
                if (cue is Cue.StepSnow or Cue.StepHard) slot.pitchJitter = .08f;
                changed = true;
            }
            foreach (var pair in found)
            {
                pair.Value.Sort((a,b) => string.CompareOrdinal(a.name,b.name));
                Set(pair.Key,pair.Value.ToArray(),volumes[pair.Key]);
            }
            // 개 먹는 소리: 2초만, 화면 전체에서 같은 크기.
            var eat = catalog.Find(Cue.DogEat);
            if (eat != null && eat.maxSeconds <= 0 && eat.clips != null && eat.clips.Length > 0) { eat.maxSeconds = 2; eat.positional = false; changed = true; }
            // 나뭇가지: 숲 걷기 녹음은 앞부분만 짧게 쓴다.
            var twig = catalog.Find(Cue.Twig);
            if (twig != null && twig.maxSeconds <= 0 && twig.clips != null && twig.clips.Length > 0 && twig.clips[0] &&
                twig.clips[0].name.ToLowerInvariant().Contains("forest"))
            {
                twig.maxSeconds = .45f;
                changed = true;
            }
            // 경찰 경보는 사이렌 소리를 쓴다.
            if (siren) Set(Cue.PoliceAlert,new[] {siren},.7f);
            void Fill(AudioCatalog.Loop loop, AudioClip clip, float volume)
            {
                if (loop == null || !clip || loop.clip == clip || (loop.clip && !Managed(loop.clip))) return;
                loop.clip = clip;
                loop.volume = volume;
                changed = true;
            }
            Fill(catalog.music,music,.2f);
            Fill(catalog.concreteSteps,concrete,.85f);
            Fill(catalog.climb,ladder,1f);
            Fill(catalog.boatMotor,boat,.6f);
            Fill(catalog.cityCrowd,crowd,.5f);
            Fill(catalog.shiver,cold,.06f);
            Fill(catalog.mirrorPush,cart,1f);
            Fill(catalog.siren,siren,.65f);
            Fill(catalog.wind,wind,.5f);
            Fill(catalog.heartbeat,heart,.6f);
            Fill(catalog.helicopter,heli,1f);
            Fill(catalog.underwater,underwater,.6f);
            Fill(catalog.ambience,ambience,.06f);
            Fill(catalog.lightTone,tone,.25f);
            return changed;
        }

        // 소리 폴더에 새 파일이 들어오면 다시 맞춘다.
        sealed class AudioImportWatcher : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                foreach (var path in imported)
                    if (path.StartsWith(Folder + "/"))
                    {
                        EditorApplication.delayCall += () => Ensure();
                        return;
                    }
            }
        }

        [MenuItem("Tools/Light Escape/Audio Catalog")]
        static void Open()
        {
            var catalog = Ensure();
            if (!catalog) return;
            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }
    }
}
