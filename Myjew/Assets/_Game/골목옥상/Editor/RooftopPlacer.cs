using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightEscape.Editor
{
    /// <summary>
    /// 팀원 옥상(앞쪽 건물 2개)과 옥탑방·위층을 헬기 옥상 B 바로 옆에 잇고, 위층 아래 통로 끝에 마지막 바깥 계단을 놓는다.
    /// 실제 배치는 LevelBuilder.PlaceTeamRooftops(CityFinale.cs). Build Full Level 마지막에도 호출된다.
    /// </summary>
    public static class RooftopPlacer
    {
        [MenuItem("Tools/Light Escape/Place Alley And Rooftop")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!GameObject.Find("Roof Building B"))
            {
                Debug.LogWarning("[Light Escape] 도시 옥상이 없어 팀원 옥상을 잇지 못함: Build Full Level을 먼저 실행");
                return;
            }
            LevelBuilder.PlaceTeamRooftops();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        }
    }
}
