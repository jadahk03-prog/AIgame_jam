using LightEscape.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    /// <summary>감옥 끝(x 174)부터 해변 앞(x 338)까지 숲 땅과 하늘을 놓는다. 장면을 새로 만들 때도 호출된다.</summary>
    public static class ForestGroundPlacer
    {
        const string Folder = "Assets/_Game/숲/";
        const float Center = 256, SkyWidth = 214;

        [MenuItem("Tools/Light Escape/Place Forest Ground")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var snow = GameObject.Find("Forest Snow");
            var prison = GameObject.Find("Prison Snow");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "숲.prefab");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "숲_땅_2장.asset");
            if (!snow || !prison || !prefab || !mesh)
            {
                Debug.LogWarning("[Light Escape] 숲 땅을 놓지 못함: Main 장면이나 숲 폴더를 확인");
                return;
            }

            var old = GameObject.Find("숲");
            if (old) Object.DestroyImmediate(old);
            var forest = (GameObject)PrefabUtility.InstantiatePrefab(prefab,snow.scene);
            forest.transform.position = new Vector3(Center,0,0);
            var ground = forest.transform.Find("땅");
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // 밟는 판정과 발자국은 기존 눈 바닥 콜라이더가 맡는다.
            ground.GetComponent<MeshCollider>().enabled = false;
            var sky = forest.transform.Find("하늘 배경");
            sky.localScale = new Vector3(SkyWidth / 540,1,1);
            forest.AddComponent<ForestGroundFollow>().Configure(ground.GetComponent<MeshFilter>());

            // 눈 바닥은 겉모습만 줄여 양 끝에서 숲 땅과 이어지게 한다.
            Span(snow,326,338);
            Span(prison,30,186);
            var trees = GameObject.Find("Backdrop_Forest");
            if (trees) trees.SetActive(false);
            var fog = Object.FindFirstObjectByType<ForestAtmosphere>();
            if (fog) fog.SetForestDensity(.012f);
            EditorSceneManager.MarkSceneDirty(snow.scene);
        }

        static void Span(GameObject floor, float left, float right)
        {
            var visual = floor.transform.Find("Visual");
            float width = floor.GetComponent<BoxCollider>().size.x;
            visual.localPosition = new Vector3((left + right) / 2 - floor.transform.position.x,0,0);
            visual.localScale = new Vector3((right - left) / width,1,1);
        }
    }
}
