#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace NANDEEE_753.Editor.LutImporter
{
    public static class LutExporter
    {
        public static bool ExportToPng(string cubePath, string pngPath, int size)
        {
            LutData lut = LutParsers.Parse(cubePath);
            if (lut == null || lut.data == null || lut.size == 0)
            {
                Debug.LogError($"Не удалось распарсить LUT: {cubePath}");
                return false;
            }

            Texture2D tex = LutData.Generate2DTexture(lut, size);
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);

            string dir = Path.GetDirectoryName(pngPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            File.WriteAllBytes(pngPath, png);

            if (pngPath.StartsWith(Application.dataPath))
            {
                string assetPath = "Assets" + pngPath.Substring(Application.dataPath.Length)
                                              .Replace('\\', '/');
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);

                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType        = TextureImporterType.Default;
                    importer.sRGBTexture        = false;
                    importer.alphaSource        = TextureImporterAlphaSource.None;
                    importer.mipmapEnabled      = false;
                    importer.wrapMode           = TextureWrapMode.Clamp;
                    importer.filterMode         = FilterMode.Bilinear;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.isReadable         = false;
                    importer.SaveAndReimport();
                }
            }
            else
            {
                AssetDatabase.Refresh();
            }

            Debug.Log($"LUT экспортирован в PNG: {pngPath}");
            return true;
        }
    }
}
#endif