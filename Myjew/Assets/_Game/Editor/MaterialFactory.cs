using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LightEscape.Editor
{
    internal static class MaterialFactory
    {
        const string Folder = "Assets/_Game/Materials/";
        static readonly (string name, string hex)[] Palette =
        {
            ("Night","0F171E"), ("Snow","C9D3DC"), ("SnowShade","5E6B78"),
            ("Wall","2C3742"), ("Trunk","1E2228"), ("Pine","1B2A2A"),
            ("Prisoner","D3D5CF"), ("Head","C9B5A3"), ("Uniform","4B5366"),
            ("Stripe","31363A"), ("Hair","101112"), ("Scarf","C98F22"),
            ("Dog","3A3F47"), ("Light","FFE7A6"), ("Sea","0A2131"),
            ("Warning","E07A5F"), ("Icon","E6DCC0"), ("Flake","FFFFFF"),
            ("Ice","7096A9"), ("Meat","913D38"), ("TargetGold","CFA96B"), ("Glow","FFD58A"),
            ("Raft","4F5557"), ("Asphalt","262B31"), ("SirenRed","B8463E"), ("SirenBlue","4361B8")
        };

        internal static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            return color;
        }

        internal static Material Get(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>(Folder + name + ".mat");

        [MenuItem("Tools/Light Escape/Update Materials")]
        internal static void Build()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) throw new System.InvalidOperationException("URP Lit shader missing");
            foreach (var (name, hex) in Palette)
            {
                var mat = Get(name);
                if (!mat)
                {
                    mat = new Material(shader);
                    AssetDatabase.CreateAsset(mat, Folder + name + ".mat");
                }
                mat.shader = shader;
                var color = Tint(hex);
                bool sea = name == "Sea";
                if (sea) color.a = .6f;
                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", 0);
                mat.SetFloat("_Metallic", 0);
                mat.SetFloat("_SpecularHighlights", 0);
                mat.SetFloat("_EnvironmentReflections", 0);
                mat.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
                mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                mat.SetFloat("_Surface", sea ? 1 : 0);
                mat.SetFloat("_Blend", 0);
                mat.SetInt("_SrcBlend", (int)(sea ? BlendMode.SrcAlpha : BlendMode.One));
                mat.SetInt("_DstBlend", (int)(sea ? BlendMode.OneMinusSrcAlpha : BlendMode.Zero));
                mat.SetInt("_ZWrite", sea ? 0 : 1);
                mat.SetOverrideTag("RenderType", sea ? "Transparent" : "Opaque");
                mat.renderQueue = (int)(sea ? RenderQueue.Transparent : RenderQueue.Geometry);
                if (sea) mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                if (name == "Flake" || name == "TargetGold" || name == "Glow" || name.StartsWith("Siren"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", name == "Flake" ? Color.white :
                        name == "Glow" ? color * 1.4f : name.StartsWith("Siren") ? color * 2.2f : color * .32f);
                }
                EditorUtility.SetDirty(mat);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
