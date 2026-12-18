using LightEscape.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    /// <summary>
    /// 팀원의 숲 땅·하늘 에셋(Assets/_Game/숲)을 지금 레이아웃에 맞춰 놓는다.
    /// 숲 땅은 담장 밖(174)부터 해안 비탈 시작(288)까지만 덮고, 비탈·해변·바다는 기존 바닥을 그대로 쓴다.
    /// 판정(바닥 콜라이더, 발자국)은 기존 눈 바닥이 맡고, 숲 땅은 겉모습만이다.
    /// </summary>
    public static class ForestGroundFit
    {
        const string Folder = "Assets/_Game/숲/";
        const float GroundLeft = 174, GroundRight = 289;   // 숲 땅이 덮는 구간
        const float SkyLeft = 149, SkyRight = 331;         // 하늘 배경(바다의 섬·등대 배경을 가리지 않게 해변에서 끝냄)
        const float ForestFog = .012f;

        [MenuItem("Tools/Light Escape/Fit Forest Ground")]
        public static void Place()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var snow = GameObject.Find("Forest Snow");
            var prison = GameObject.Find("Prison Snow");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "숲.prefab");
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Folder + "숲_땅_2장.asset");
            if (!snow || !prison || !prefab || !mesh)
            {
                Debug.LogWarning("[Light Escape] 숲 땅을 놓지 못함: 숲 구간을 먼저 만들고 Assets/_Game/숲 폴더를 확인");
                return;
            }

            var old = GameObject.Find("숲");
            if (old) Object.DestroyImmediate(old);
            float center = (GroundLeft + GroundRight) / 2;
            var forest = (GameObject)PrefabUtility.InstantiatePrefab(prefab,snow.scene);
            forest.transform.position = new Vector3(center,0,0);

            // 땅: 가로로만 줄여 숲 구간에 딱 맞춘다(세로·깊이는 그대로).
            var ground = forest.transform.Find("땅");
            ground.GetComponent<MeshFilter>().sharedMesh = mesh;
            ground.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // 색은 기존 눈 바닥과 같은 눈 재질로(굴곡만 팀원 땅을 쓴다).
            ground.GetComponent<MeshRenderer>().sharedMaterial = MaterialFactory.Get("Snow");
            ground.GetComponent<MeshCollider>().enabled = false;
            var bounds = mesh.bounds;
            float scale = (GroundRight - GroundLeft) / bounds.size.x;
            ground.localScale = new Vector3(scale,1,1);
            ground.localPosition = new Vector3(-bounds.center.x * scale,0,0);

            // 하늘: z 40에 선 벽. 숲 위로만 펼친다.
            var sky = forest.transform.Find("하늘 배경");
            var skyMesh = sky.GetComponent<MeshFilter>().sharedMesh;
            float skyWidth = skyMesh ? skyMesh.bounds.size.x : 540;
            sky.localScale = new Vector3((SkyRight - SkyLeft) / skyWidth,1,1);
            sky.localPosition = new Vector3((SkyLeft + SkyRight) / 2 - center,0,0);

            forest.AddComponent<ForestGroundFollow>().Configure(ground.GetComponent<MeshFilter>());

            // 숲 땅 아래 눈 바닥은 겉모습만 감춘다(콜라이더·발자국은 그대로).
            var snowVisual = snow.transform.Find("Visual");
            if (snowVisual) snowVisual.gameObject.SetActive(false);
            Span(prison,PrisonLeft(prison),GroundLeft + 2);

            // 먼 숲 실루엣(z 40, 53)은 하늘 벽 뒤에 가려지므로 끄고, 가까운 나무 줄(z 5, 15)은 남긴다.
            var trees = GameObject.Find("Backdrop_Forest");
            if (trees)
                foreach (var name in new[] { "Pines 40", "Mountains" })
                {
                    var layer = FindDeep(trees.transform,name);
                    if (layer) layer.gameObject.SetActive(false);
                }

            var fog = Object.FindFirstObjectByType<ForestAtmosphere>();
            if (fog)
            {
                fog.SetForestDensity(ForestFog);
                EditorUtility.SetDirty(fog);
            }
            EditorSceneManager.MarkSceneDirty(snow.scene);
        }

        static float PrisonLeft(GameObject floor) =>
            floor.transform.position.x - floor.GetComponent<BoxCollider>().size.x / 2;

        static void Span(GameObject floor, float left, float right)
        {
            var visual = floor.transform.Find("Visual");
            if (!visual) return;
            float width = floor.GetComponent<BoxCollider>().size.x;
            visual.localPosition = new Vector3((left + right) / 2 - floor.transform.position.x,0,0);
            visual.localScale = new Vector3((right - left) / width,1,1);
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform child in root)
            {
                var found = FindDeep(child,name);
                if (found) return found;
            }
            return null;
        }
    }
}
