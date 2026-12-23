using UnityEngine;
using UnityEngine.UI;
using static ForestUI;

// Both views share a north-up projection. No world camera or RenderTexture.
internal sealed class ForestMap
{
    readonly RectTransform root, surface, arrow, heartMarker;
    readonly RectTransform[] markers;
    readonly PlayerController player;
    readonly Vector3 origin;
    readonly float unitsToPixels;
    readonly LightOrb[] orbs;
    readonly float width, height;

    internal ForestMap(RectTransform canvas, PlayerController player, Terrain terrain,
        ForestHeart heart, LightOrb[] orbs, bool large, Texture2D texture)
    {
        this.player = player;
        origin = terrain.transform.position;
        this.orbs = orbs;
        var size = terrain.terrainData.size;
        float scale = (large ? 790 : 252) / Mathf.Max(size.x, size.z);
        unitsToPixels = scale;
        width = size.x * scale;
        height = size.z * scale;
        root = large ? Shade(canvas) : Box(canvas, "Mini map", 0, 0);
        if (!large)
        {
            root.anchorMin = root.anchorMax = Vector2.one;
            root.anchoredPosition = new Vector2(-174, -174);
        }

        var frame = Panel(root, Gold, width + 10, height + 10);
        Panel(frame.transform, Pine, width + 6, height + 6);
        surface = Box(frame.transform, "Forest XZ", width, height);
        var background = surface.gameObject.AddComponent<RawImage>();
        background.texture = texture;
        background.raycastTarget = false;

        markers = new RectTransform[orbs.Length];
        for (int i = 0; i < orbs.Length; i++)
        {
            if (orbs[i].TryGetComponent<AlchemyOrbGlow>(out _))
            {
                markers[i] = AlchemyMarker(surface, large ? 1f : .64f);
                continue;
            }
            float d = large ? 19 : 11;
            var marker = Panel(surface, Ink, d + 4, d + 4).rectTransform;
            Panel(marker, Gold, d, d);
            marker.localRotation = Quaternion.Euler(0, 0, 45);
            markers[i] = marker;
        }

        float s = large ? 1 : .65f;
        heartMarker = Box(surface, "Kadim Ağaç", 0, 0);
        heartMarker.anchoredPosition = Project(heart.transform);
        Panel(heartMarker, Pine, 9*s, 22*s, 0, -6*s);
        Panel(heartMarker, new Color32(150, 176, 118, 255), 23*s, 23*s, 0, 5*s)
            .rectTransform.localRotation = Quaternion.Euler(0, 0, 45);

        arrow = Box(surface, "Player", 0, 0);
        for (int i = -1; i <= 1; i += 2)
        {
            var wing = Panel(arrow, Pine, 12*s, 34*s, i*6*s).rectTransform;
            wing.localRotation = Quaternion.Euler(0, 0, i*26);
            Panel(wing, Mint, 7*s, 29*s);
        }

        if (large)
        {
            Text(root, "ORMAN HARİTASI", 38, Gold, 0, 490).characterSpacing = 8;
            Text(root, "Kuzey", 24, Color.white, 0, 432);
            Text(root, "Yolcu", 26, Mint, -305, -445, 140);
            Text(root, "Işık özü", 26, Gold, -135, -445, 145);
            AlchemyMarker(root, .76f).anchoredPosition = new Vector2(-6, -445);
            Text(root, "Simya özü", 26, new Color32(214, 194, 226, 255), 83, -445, 155);
            Text(root, "Kadim Ağaç", 26, new Color32(176, 196, 148, 255), 292, -445, 175);
            Text(root, "M  /  ESC     Kapat", 23, Color.white, 0, -502);
        }
        else
        {
            Panel(root, Pine, width + 10, 38, 0, -height / 2 - 24);
            Text(root, "M    Harita", 22, Gold, 0, -height / 2 - 24, width, 36);
        }
        Show(false);
    }

    static RectTransform AlchemyMarker(Transform parent, float scale)
    {
        var star = Box(parent, "Simya özü", 0, 0);
        star.localScale = Vector3.one * scale;
        var violet = new Color32(122, 90, 152, 255);
        var rim = new Color32(226, 212, 234, 255);
        Panel(star, rim, 28, 28);
        Panel(star, rim, 28, 28).transform.localRotation = Quaternion.Euler(0, 0, 45);
        Panel(star, violet, 23, 23);
        Panel(star, violet, 23, 23).transform.localRotation = Quaternion.Euler(0, 0, 45);
        Panel(star, Gold, 13, 13).transform.localRotation = Quaternion.Euler(0, 0, 45);
        Panel(star, Color.white, 6, 6);
        return star;
    }

    internal static Texture2D Background(TerrainData data, out bool generated)
    {
        var art = Resources.Load<Texture2D>("UI/ForestMap");
        generated = art == null;
        if (art != null) return art;

        // Small, one-time elevation preview until the illustrated map is supplied.
        const int n = 192;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var pixels = new Color32[n*n];
        for (int z = 0; z < n; z++)
        for (int x = 0; x < n; x++)
        {
            float h = data.GetInterpolatedHeight(x / (n-1f), z / (n-1f));
            var tint = Color.Lerp(Pine, new Color32(115, 118, 82, 255), h / 42f);
            pixels[z*n+x] = x % 24 == 0 || z % 24 == 0 ? Color.Lerp(tint, Gold, .14f) : tint;
        }
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return texture;
    }

    Vector2 Project(Transform target)
    {
        Vector3 p = (target.position - origin) * unitsToPixels;
        return new Vector2(Mathf.Clamp(p.x, 0, width) - width * .5f,
            Mathf.Clamp(p.z, 0, height) - height * .5f);
    }

    internal void Show(bool visible)
    {
        bool changed = root.gameObject.activeSelf != visible;
        if (changed) root.gameObject.SetActive(visible);
        if (!visible) return;
        var position = Project(player.transform);
        var direction = Quaternion.Euler(0, 0, -player.transform.eulerAngles.y);
        if (arrow.anchoredPosition != position) arrow.anchoredPosition = position;
        if (arrow.localRotation != direction) arrow.localRotation = direction;
        for (int i = 0; i < markers.Length; i++)
        {
            bool active = orbs[i] && orbs[i].isActiveAndEnabled;
            // Recovery moves an orb while inactive, sometimes while the map is closed.
            if (!changed && markers[i].gameObject.activeSelf == active) continue;
            markers[i].gameObject.SetActive(active);
            if (active) markers[i].anchoredPosition = Project(orbs[i].transform);
        }
    }
}
