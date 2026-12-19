using System;
using UnityEngine;

namespace LightEscape.Audio
{
    // 게임 속 한 번 울리는 소리 신호. 다른 스크립트는 GameAudio.Play(신호, 위치)만 부른다.
    // 새 신호는 반드시 맨 끝에 추가한다(AudioCatalog에 저장된 칸이 밀리지 않게).
    public enum Cue
    {
        StepSnow, StepHard, Land, Twig, IceCrack, MetalCan,
        DogGrowl, DogBark, DogEat,
        Caught, Respawn, Checkpoint,
        FenceSnip, FenceOpen, MeatPickup, MeatThrow,
        Dive, Surface, BuryIn, BuryOut, Grab, Hide,
        MirrorFlash, PoliceAlert,
        Bus, Gasp,
    }

    public static class GameAudio
    {
        public static event Action<Cue, Vector3> Played;
        public static void Play(Cue cue, Vector3 at) => Played?.Invoke(cue, at);
    }
}
