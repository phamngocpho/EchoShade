using System.IO;
using UnityEditor;
using UnityEngine;

namespace EchoShade.EditorTools
{
    /// <summary>
    /// Automatically configures crisp 9-slice borders and Sprite import settings
    /// for procedural UI sprites placed under Assets/Resources/UI/.
    /// </summary>
    public class UISpriteImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/Resources/UI/") || !path.EndsWith(".png"))
                return;

            var imp = (TextureImporter)assetImporter;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.sRGBTexture = true;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 512;

            string name = Path.GetFileNameWithoutExtension(path);
            Vector4 border = Vector4.zero;
            switch (name)
            {
                case "ui_panel":
                case "ui_panel_border":
                    border = new Vector4(24, 24, 24, 24);
                    break;
                case "ui_pill":
                case "ui_pill_border":
                    border = new Vector4(30, 14, 30, 14);
                    break;
                case "ui_btn_fill":
                case "ui_btn_border":
                    border = new Vector4(20, 20, 20, 20);
                    break;
                case "ui_keycap":
                    border = new Vector4(14, 16, 14, 14);
                    break;
            }

            if (border != Vector4.zero)
            {
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.spriteBorder = border;
            }
            else if (name.StartsWith("ui_grad_"))
            {
                imp.wrapMode = TextureWrapMode.Clamp;
            }
        }
    }
}
