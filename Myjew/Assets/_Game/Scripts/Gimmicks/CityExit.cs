using System.Collections;
using LightEscape.Detection;
using LightEscape.Enemies;
using LightEscape.Player;
using LightEscape.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LightEscape.Gimmicks
{
    // 도시 끝 골목: 닿으면 천천히 어두워지고 처음(감방)부터 다시 시작한다. 그 뒤 내용은 없다.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CityExit : MonoBehaviour
    {
        [SerializeField] float fadeSeconds = 3.2f, holdSeconds = 1;
        bool ending;

        void OnTriggerEnter(Collider other)
        {
            if (ending || !other.TryGetComponent<PlayerController>(out var player)) return;
            if (player.State == PlayerState.Dead) return;
            ending = true;
            StartCoroutine(End(player));
        }

        IEnumerator End(PlayerController player)
        {
            // 입력과 감지를 멈춘다(잡힘 판정도 Dead 상태에서는 무시된다).
            player.SetDead(true);
            return FadeAndRestart(fadeSeconds,holdSeconds);
        }

        // 천천히 검게 어두워진 뒤 처음(감방)부터 다시 시작한다. 버스 엔딩 컷신도 이걸 쓴다.
        public static IEnumerator FadeAndRestart(float fadeSeconds, float holdSeconds)
        {
            var fade = FindFirstObjectByType<ScreenFade>();
            if (fade) fade.SetColor(Color.black);
            for (float t = 0; t < fadeSeconds; t += Time.unscaledDeltaTime)
            {
                if (fade) fade.SetOpacity(Mathf.SmoothStep(0, 1, t / fadeSeconds));
                yield return null;
            }
            if (fade) fade.SetOpacity(1);
            yield return new WaitForSecondsRealtime(holdSeconds);
            NoiseSystem.WindScale = 1;
            CityAlarm.Clear();
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
                yield break;
            }
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }
    }
}
