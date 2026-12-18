using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightEscape.Editor
{
    /// <summary>보트에서 내린 본토 부두(x 540) 다음에 이어지는 맵을 놓는다. 장면을 새로 만들 때도 호출된다.</summary>
    public static class MainlandPlacer
    {
        const string Prefab = "Assets/_Game/본토/본토 맵.prefab";
        const float EndX = 656;

        [MenuItem("Tools/Light Escape/Place Mainland Map")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var wall = GameObject.Find("Harbor End");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
            if (!wall || !prefab)
            {
                Debug.LogWarning("[Light Escape] 본토 맵을 놓지 못함: Main 장면이나 본토 폴더를 확인");
                return;
            }
            var old = GameObject.Find("본토 맵");
            if (old) Object.DestroyImmediate(old);
            PrefabUtility.InstantiatePrefab(prefab,wall.scene);
            // 부두 끝을 막던 벽을 새 맵의 끝으로 옮긴다.
            var position = wall.transform.position;
            position.x = EndX;
            wall.transform.position = position;
            EditorSceneManager.MarkSceneDirty(wall.scene);
        }
    }
}
