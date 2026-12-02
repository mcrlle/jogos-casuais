using UnityEditor;

/// Tudo que entrar em Assets/Parallax/ e importado em resolucao cheia e sem compressao
/// (o padrao do Unity encolheria a faixa de nuvens de 4800px pra 2048px e borraria o gradiente).
public class ParallaxImport : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.Replace('\\', '/').Contains("/Parallax/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.maxTextureSize = 8192;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.wrapMode = UnityEngine.TextureWrapMode.Clamp;
        ti.alphaIsTransparency = true;
    }
}
