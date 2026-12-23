using System.IO;
using UnityEditor;
using UnityEngine;

// Final harita çizimi için: içe aktarma ayarlarını otomatik yapar ve üzerine çizilecek ölçekli şablonu üretir.
public sealed class ForestMapTools : AssetPostprocessor
{
    const string MapPath = "Assets/Resources/UI/ForestMap.png";

    void OnPreprocessTexture()
    {
        if (assetPath != MapPath && !assetPath.StartsWith("Assets/Resources/UI/Story/")) return;
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = true; // Mini harita aynı görseli küçültür.
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Trilinear;
        importer.maxTextureSize = 2048;
        importer.textureCompression = TextureImporterCompression.CompressedHQ;
    }

    void OnPostprocessTexture(Texture2D texture)
    {
        if (assetPath == MapPath && texture.width != texture.height)
            Debug.LogWarning($"ForestMap.png kare olmalı, şu an {texture.width}×{texture.height}. İşaretçiler kayık görünür.");
    }

    [MenuItem("The Last Light/Harita Şablonunu Dışa Aktar")]
    static void ExportWithDialog()
    {
        string path = EditorUtility.SaveFilePanel("Harita şablonu", "", "HaritaSablonu", "png");
        if (!string.IsNullOrEmpty(path)) Export(path);
    }

    public static void Export(string path)
    {
        var terrain = Terrain.activeTerrain;
        if (!terrain)
        {
            Debug.LogError("Önce ForestGame sahnesini açın.");
            return;
        }
        const int n = 2048;
        var data = terrain.terrainData;
        int aw = data.alphamapWidth, ah = data.alphamapHeight;
        var splat = data.GetAlphamaps(0, 0, aw, ah);
        int sand = System.Array.FindIndex(data.terrainLayers, l => l && l.name == "SandPolygon_01");
        Color paper = new Color32(221, 208, 174, 255), ink = new Color32(85, 68, 55, 255),
            sage = new Color32(120, 134, 107, 255), gold = new Color32(172, 146, 92, 255);
        var pixels = new Color[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (x + .5f) / n, v = (y + .5f) / n, h = data.GetInterpolatedHeight(u, v);
            var c = Color.Lerp(paper, sage, Mathf.Clamp01(h / 45f) * .6f);
            if (h > 2 && Mathf.Repeat(h, 6f) < .35f) c = Color.Lerp(c, ink, .35f); // Eş yükselti çizgileri
            pixels[y * n + x] = Color.Lerp(c, gold, splat[(int)(v * ah), (int)(u * aw), sand] * .75f);
        }
        void Dot(Vector3 world, float radius, Color color)
        {
            var p = world - terrain.transform.position;
            int cx = (int)(p.x / data.size.x * n), cy = (int)(p.z / data.size.z * n), r = (int)radius;
            for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
                if (x * x + y * y <= r * r && cx + x >= 0 && cy + y >= 0 && cx + x < n && cy + y < n)
                    pixels[(cy + y) * n + cx + x] = color;
        }
        for (int i = 0; i < data.treeInstanceCount; i += 6)
            Dot(Vector3.Scale(data.GetTreeInstance(i).position, data.size) + terrain.transform.position, 4, sage * .75f + Color.black);
        foreach (var orb in Object.FindObjectsByType<LightOrb>(FindObjectsSortMode.None))
        {
            Dot(orb.transform.position, 26, ink);
            Dot(orb.transform.position, 19, orb.GetComponent<AlchemyOrbGlow>() ? new Color(.5f, .35f, .62f) : gold);
        }
        Dot(Object.FindFirstObjectByType<ForestHeart>().transform.position, 34, new Color32(52, 72, 59, 255));

        var texture = new Texture2D(n, n, TextureFormat.RGB24, false);
        texture.SetPixels(pixels);
        File.WriteAllBytes(path, texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        Debug.Log("Harita şablonu yazıldı: " + path);
    }
}
