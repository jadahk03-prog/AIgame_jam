using System;
using UnityEngine;

namespace LightEscape.Audio
{
    // 소리 파일을 넣는 표. Assets/_Game/Resources/AudioCatalog.asset 하나만 쓴다.
    // 칸이 비어 있으면 그 소리는 그냥 나지 않는다(에러 없음).
    [CreateAssetMenu(menuName = "Light Escape/Audio Catalog")]
    public sealed class AudioCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Slot
        {
            public Cue cue;
            [Tooltip("여러 개를 넣으면 매번 하나를 골라 튼다(발소리 등)")]
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0, 1)] public float volume = .8f;
            [Range(0, .3f)] public float pitchJitter = .05f;
            [Tooltip("켜면 소리 난 위치에서 들린다(멀면 작게). 끄면 화면 전체에서 같은 크기")]
            public bool positional = true;
            [Tooltip("0보다 크면 파일 앞부분만 이 길이(초)만큼 틀고 끊는다(긴 녹음에서 한 번 소리만 쓸 때)")]
            [Min(0)] public float maxSeconds;
        }

        [Serializable]
        public sealed class Loop
        {
            public AudioClip clip;
            [Range(0, 1)] public float volume = .6f;
        }

        [Header("한 번 울리는 소리")]
        public Slot[] cues = Array.Empty<Slot>();

        [Header("계속 깔리는 소리 (상황에 따라 커졌다 작아짐)")]
        [Tooltip("배경 음악, 항상")] public Loop music = new();
        [Tooltip("숲 밖(감옥·도시·옥상)에서 걷는 동안 나는 딱딱한 바닥 발소리. 플레이어와 경찰·교도관·시민")] public Loop concreteSteps = new();
        [Tooltip("거울 수레를 미는 동안")] public Loop mirrorPush = new();
        [Tooltip("사다리·배관을 오르는 동안(플레이어)")] public Loop climb = new();
        [Tooltip("보급선·순찰정이 움직이는 동안 모터 소리(배 있는 자리에서)")] public Loop boatMotor = new();
        [Tooltip("플레이어 발소리 크기 배율(경찰 등보다 작게)")] [Range(0, 1)] public float playerSteps = .5f;
        [Tooltip("도시 거리(항구~소방 사다리, 지상)에서만 들리는 사람들 웅성거림. 옥상·공장 위로 오르면 꺼진다")] public Loop cityCrowd = new();
        [Tooltip("눈 더미에 파묻혀 있는 동안 추워 떠는 소리")] public Loop shiver = new();
        [Tooltip("배경 저음 드론, 항상")] public Loop ambience = new();
        [Tooltip("바람(WindGust)이 부는 동안")] public Loop wind = new();
        [Tooltip("감옥 탈옥 경보·도시 경찰 수색 중")] public Loop siren = new();
        [Tooltip("빛에 노출될수록 커지는 고음")] public Loop lightTone = new();
        [Tooltip("노출 게이지가 높을 때 심장 소리")] public Loop heartbeat = new();
        [Tooltip("헬기가 가까울수록 커짐")] public Loop helicopter = new();
        [Tooltip("잠수 중 물속 소리")] public Loop underwater = new();

        public Slot Find(Cue cue)
        {
            foreach (var slot in cues)
                if (slot != null && slot.cue == cue) return slot;
            return null;
        }

#if UNITY_EDITOR
        // 모든 신호가 표에 한 칸씩 있게 채운다(기존 칸과 넣어 둔 파일은 그대로).
        public bool EnsureAllCues()
        {
            var names = (Cue[])Enum.GetValues(typeof(Cue));
            var list = new System.Collections.Generic.List<Slot>(cues);
            bool changed = false;
            foreach (var cue in names)
            {
                if (Find(cue) != null) continue;
                bool global = cue is Cue.Caught or Cue.Respawn or Cue.Checkpoint or Cue.MirrorFlash or Cue.Bus or Cue.Gasp;
                list.Add(new Slot { cue = cue, positional = !global });
                changed = true;
            }
            if (changed) cues = list.ToArray();
            return changed;
        }
#endif
    }
}
