using LightEscape.Audio;
using UnityEditor;
using UnityEngine;

namespace LightEscape.Editor
{
    // 소리 표(Assets/_Game/Resources/AudioCatalog.asset)가 없으면 만들고, 모든 소리 칸을 채워 둔다.
    // 메뉴 Tools/Light Escape/Audio Catalog 로 표를 바로 연다.
    [InitializeOnLoad]
    static class AudioCatalogSetup
    {
        const string Path = "Assets/_Game/Resources/AudioCatalog.asset";

        static AudioCatalogSetup() => EditorApplication.delayCall += () => Ensure();

        static AudioCatalog Ensure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
            var catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(Path);
            if (!catalog)
            {
                if (!AssetDatabase.IsValidFolder("Assets/_Game/Resources"))
                    AssetDatabase.CreateFolder("Assets/_Game","Resources");
                catalog = ScriptableObject.CreateInstance<AudioCatalog>();
                catalog.EnsureAllCues();
                AssetDatabase.CreateAsset(catalog,Path);
                AssetDatabase.SaveAssets();
                return catalog;
            }
            if (catalog.EnsureAllCues())
            {
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }
            return catalog;
        }

        [MenuItem("Tools/Light Escape/Audio Catalog")]
        static void Open()
        {
            var catalog = Ensure();
            if (!catalog) return;
            Selection.activeObject = catalog;
            EditorGUIUtility.PingObject(catalog);
        }
    }
}
