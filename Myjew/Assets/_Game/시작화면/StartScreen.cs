using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace LightEscape.UI
{
    // 타이틀 → 시작 영상 → 게임. 끝날 때까지 게임 시간을 멈춰 둔다.
    // 타이틀 없이 바로 시험하려면 장면에서 이 오브젝트를 꺼 두면 된다.
    [DefaultExecutionOrder(-1000)]
    public sealed class StartScreen : MonoBehaviour
    {
        [SerializeField] RawImage title, movie;
        [SerializeField] Image black, key;
        [SerializeField] VideoPlayer video;
        [SerializeField] float titleFade = .9f, cutFade = .5f, gameFade = 1.2f;
        // 타이틀에서 누른 키가 영상까지 넘겨 버리지 않도록 잠깐 무시한다.
        [SerializeField] float skipDelay = .6f;
        RenderTexture frame;
        Sprite icon;
        bool holding, finished, failed;

        void OnEnable()
        {
            holding = true;
            Time.timeScale = 0;
            AudioListener.pause = true;
            video.loopPointReached += Ended;
            video.errorReceived += Failed;
        }

        void OnDisable()
        {
            Release();
            video.loopPointReached -= Ended;
            video.errorReceived -= Failed;
        }

        void OnDestroy()
        {
            if (frame) { frame.Release(); Destroy(frame); }
            if (icon) { Destroy(icon.texture); Destroy(icon); }
        }

        void Ended(VideoPlayer _) => finished = true;

        void Failed(VideoPlayer _, string message)
        {
            Debug.LogWarning("시작 영상을 재생하지 못해 바로 게임을 시작합니다: " + message);
            failed = true;
        }

        void Release()
        {
            if (!holding) return;
            holding = false;
            Time.timeScale = 1;
            AudioListener.pause = false;
        }

        static bool Pressed() =>
            (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame) ||
            (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null && (Gamepad.current.startButton.wasPressedThisFrame ||
                Gamepad.current.buttonSouth.wasPressedThisFrame));

        IEnumerator Start()
        {
            frame = new RenderTexture((int)video.clip.width,(int)video.clip.height,0);
            video.targetTexture = frame;
            movie.texture = frame;
            movie.enabled = false;
            video.GetTargetAudioSource(0).ignoreListenerPause = true;
            video.Prepare();
            icon = IconFactory.Create(IconFactory.Symbol.Spacebar);
            key.sprite = icon;
            key.color = Color.clear;

            // 타이틀: 밝아지는 중에 눌러도 시작한다.
            float start = Time.unscaledTime;
            yield return null;
            while (!Pressed())
            {
                float t = Time.unscaledTime - start;
                Cover(1 - t / titleFade);
                float beat = .55f + .35f * Mathf.Sin(t * 2.6f);
                key.color = new Color(.95f,.89f,.8f,beat * Mathf.Clamp01(t - titleFade));
                yield return null;
            }
            yield return Fade(black.color.a,1,cutFade);
            title.enabled = key.enabled = false;

            float wait = Time.unscaledTime + 5;
            while (!video.isPrepared && !failed && Time.unscaledTime < wait) yield return null;
            if (video.isPrepared && !failed)
            {
                movie.enabled = true;
                video.Play();
                start = Time.unscaledTime;
                float limit = (float)video.length + 3;
                while (!finished && !failed)
                {
                    float t = Time.unscaledTime - start;
                    Cover(1 - t / cutFade);
                    if (t > limit || (t > skipDelay && Pressed())) break;
                    yield return null;
                }
                // 소리도 화면과 함께 줄인다.
                var sound = video.GetTargetAudioSource(0);
                for (float t = black.color.a; t < 1; t += Time.unscaledDeltaTime / cutFade)
                {
                    Cover(t);
                    sound.volume = 1 - t;
                    yield return null;
                }
                Cover(1);
                video.Stop();
                movie.enabled = false;
            }

            // 넘기려고 누른 키가 게임 조작으로 이어지지 않도록 한 프레임 뒤에 시작한다.
            yield return null;
            Release();
            yield return Fade(1,0,gameFade);
            gameObject.SetActive(false);
        }

        void Cover(float alpha) => black.color = new Color(0,0,0,Mathf.Clamp01(alpha));

        IEnumerator Fade(float from, float to, float seconds)
        {
            for (float t = 0; t < 1; t += Time.unscaledDeltaTime / seconds)
            {
                Cover(Mathf.Lerp(from,to,t));
                yield return null;
            }
            Cover(to);
        }
    }
}
