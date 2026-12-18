using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightEscape.Editor
{
    /// <summary>도시 끝 계단 아래에 창고를 세우고, 그 문에서 골목·옥상과 건물 위층으로 잇는다. 장면을 새로 만들 때도 호출된다.</summary>
    public static class RooftopPlacer
    {
        const string Folder = "Assets/_Game/골목옥상/";
        const string Upper = "Assets/_Game/위층/위층.prefab";
        const float WallX = 601.5f;

        [MenuItem("Tools/Light Escape/Place Alley And Rooftop")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var wall = GameObject.Find("City End Wall");
            var door = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "도시 끝 창고.prefab");
            var roof = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "골목 옥상.prefab");
            var hint = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Ladder Hint.prefab");
            if (!wall || !door || !roof)
            {
                Debug.LogWarning("[Light Escape] 골목 옥상을 놓지 못함: 도시를 먼저 만들고 골목옥상 폴더를 확인");
                return;
            }
            foreach (var name in new[] { "도시 끝 창고", "골목 옥상", "위층", "배관 안내" })
            {
                var old = GameObject.Find(name);
                if (old) Object.DestroyImmediate(old);
            }
            // 도시가 끝나는 자리에서 게임이 끝나지 않고 창고로 이어진다.
            var exit = GameObject.Find("City Exit");
            if (exit) exit.SetActive(false);
            wall.transform.position = new Vector3(WallX,wall.transform.position.y,0);
            PrefabUtility.InstantiatePrefab(door,wall.scene);
            PrefabUtility.InstantiatePrefab(roof,wall.scene);
            if (hint)
            {
                var sign = (GameObject)PrefabUtility.InstantiatePrefab(hint,wall.scene);
                sign.name = "배관 안내";
                sign.transform.position = new Vector3(676.9f,-4,0);
            }
            var floor = AssetDatabase.LoadAssetAtPath<GameObject>(Upper);
            if (floor) PrefabUtility.InstantiatePrefab(floor,wall.scene);
            EditorSceneManager.MarkSceneDirty(wall.scene);
        }
    }
}
