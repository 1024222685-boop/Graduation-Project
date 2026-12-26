#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace Silence.EditorTools
{
    /// <summary>
    /// Rockbox 免费写实角色（MIT）导入修正：
    /// 贴图按用途设为颜色 / 法线 / 透明，模型用 Legacy 骨骼动画导入，只保留 hipoly 网格。
    /// 只作用于 Assets/Resources/Characters 下的资源，不影响项目里其他模型。
    /// </summary>
    public class RocketboxImportFix : AssetPostprocessor
    {
        const string Root = "Assets/Resources/Characters/";

        const string CarRoot = "Assets/Resources/Cars/";

        static bool InCharacterFolder(string path)
        {
            return path != null && path.Replace("\\", "/").StartsWith(Root);
        }

        static bool InCarFolder(string path)
        {
            return path != null && path.Replace("\\", "/").StartsWith(CarRoot);
        }

        void OnPreprocessTexture()
        {
            if (InCarFolder(assetPath))
            {
                string cp = assetPath.ToLowerInvariant();
                TextureImporter cti = (TextureImporter)assetImporter;
                if (cp.Contains("normal"))
                {
                    cti.textureType = TextureImporterType.NormalMap;
                    cti.convertToNormalmap = false;
                    cti.sRGBTexture = false;
                }
                else if (cp.Contains("_metal") || cp.Contains("roughness"))
                {
                    cti.textureType = TextureImporterType.Default;
                    cti.sRGBTexture = false;
                    cti.alphaSource = TextureImporterAlphaSource.FromInput;
                    cti.alphaIsTransparency = false;
                }
                else
                {
                    cti.textureType = TextureImporterType.Default;
                    cti.sRGBTexture = true;
                }
                cti.maxTextureSize = 2048;
                cti.wrapMode = TextureWrapMode.Clamp;
                cti.mipmapEnabled = true;
                cti.textureCompression = TextureImporterCompression.CompressedHQ;
                return;
            }
            if (!InCharacterFolder(assetPath)) return;
            string p = assetPath.ToLowerInvariant();
            TextureImporter ti = (TextureImporter)assetImporter;
            if (p.Contains("normal"))
            {
                ti.textureType = TextureImporterType.NormalMap;
                ti.convertToNormalmap = false;
                ti.sRGBTexture = false;
            }
            else if (p.Contains("_metal"))
            {
                // Metallic(R) + Smoothness(A) 遮罩按线性数据导入
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = false;
            }
            else if (p.Contains("opacity"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
            }
            ti.maxTextureSize = 2048;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.mipmapEnabled = true;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }

        void OnPreprocessModel()
        {
            if (InCarFolder(assetPath))
            {
                ModelImporter cmi = (ModelImporter)assetImporter;
                cmi.importAnimation = false;
                cmi.importCameras = false;
                cmi.importLights = false;
                cmi.importBlendShapes = false;
                cmi.addCollider = false;
                cmi.meshCompression = ModelImporterMeshCompression.Off;
                return;
            }
            if (!InCharacterFolder(assetPath)) return;
            string p = assetPath.Replace("\\", "/");
            ModelImporter mi = (ModelImporter)assetImporter;
            mi.animationType = ModelImporterAnimationType.Legacy;
            bool isAnim = p.Contains("/Animations/");
            mi.importAnimation = isAnim;
            mi.animationCompression = isAnim ? ModelImporterAnimationCompression.Off : ModelImporterAnimationCompression.Optimal;
            mi.importBlendShapes = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.meshCompression = ModelImporterMeshCompression.Off;
        }

        void OnPostprocessMaterial(Material material)
        {
            if (!InCharacterFolder(assetPath)) return;
            material.color = Color.white;
            if (material.GetFloat("_Mode") == 3f) material.SetFloat("_Mode", 2f);
        }

        void OnPostprocessModel(GameObject g)
        {
            if (!InCharacterFolder(assetPath)) return;
            if (assetPath.Replace("\\", "/").Contains("/Animations/")) return;
            Transform[] trs = g.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < trs.Length; i++)
            {
                string n = trs[i].name.ToLowerInvariant();
                if (n.Contains("poly") && !n.Contains("hipoly"))
                    trs[i].gameObject.SetActive(false);
            }
        }
    }
}
#endif
