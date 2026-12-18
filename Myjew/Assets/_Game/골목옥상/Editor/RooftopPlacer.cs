using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightEscape.Editor
{
    /// <summary>본토 나무 맵에 마을 입구를 놓고, 그 끝에 골목·옥상 구간을 잇는다. 장면을 새로 만들 때도 호출된다.</summary>
    public static class RooftopPlacer
    {
        const string Folder = "Assets/_Game/골목옥상/";
        const float EndX = 814.5f, EndY = 13.5f;

        [MenuItem("Tools/Light Escape/Place Village And Rooftop")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var wall = GameObject.Find("Harbor End");
            var mainland = GameObject.Find("본토 맵");
            var village = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "마을 입구.prefab");
            var roof = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "골목 옥상.prefab");
            if (!wall || !mainland || !village || !roof)
            {
                Debug.LogWarning("[Light Escape] 골목 옥상을 놓지 못함: 본토 맵을 먼저 놓고 골목옥상 폴더를 확인");
                return;
            }
            foreach (var name in new[] { "마을 입구", "골목 옥상" })
            {
                var old = GameObject.Find(name);
                if (old) Object.DestroyImmediate(old);
            }
            // 마을은 본토 맵과 함께 꺼지도록 그 아래에 둔다.
            var placed = (GameObject)PrefabUtility.InstantiatePrefab(village,wall.scene);
            placed.transform.SetParent(mainland.transform,true);
            PrefabUtility.InstantiatePrefab(roof,wall.scene);
            wall.transform.position = new Vector3(EndX,EndY,0);
            EditorSceneManager.MarkSceneDirty(wall.scene);
        }
    }
}
