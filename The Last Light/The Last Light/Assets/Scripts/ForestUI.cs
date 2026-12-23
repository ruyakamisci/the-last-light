using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class ForestUI
{
    internal static readonly Color Gold = new Color32(226, 202, 150, 255);
    internal static readonly Color Ink = new Color32(62, 46, 34, 255);
    internal static readonly Color Pine = new Color32(40, 56, 46, 255);
    internal static readonly Color Mint = new Color32(244, 236, 210, 255);

    internal static RectTransform Canvas(Transform parent)
    {
        var rect = Box(parent, "Forest UI", 0, 0);
        var canvas = rect.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var scaler = rect.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        rect.gameObject.AddComponent<GraphicRaycaster>();
        return rect;
    }

    internal static RectTransform Box(Transform parent, string name, float w, float h,
        float x = 0, float y = 0)
    {
        var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        return r;
    }

    internal static Image Panel(Transform parent, Color color, float w, float h,
        float x = 0, float y = 0)
    {
        var image = Box(parent, "Panel", w, h, x, y).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    internal static RectTransform Scroll(Transform canvas, int w, int h)
    {
        var shade = Shade(canvas);
        var paper = Panel(shade, new Color32(255, 243, 209, 255), w, h);
        paper.sprite = Resources.Load<Sprite>("UI/Parchment");
        return paper.rectTransform;
    }

    internal static Button Action(Transform parent, string label, float y,
        UnityEngine.Events.UnityAction onClick, float width = 406)
    {
        var edge = Panel(parent, Gold, width + 4, 72, 0, y);
        var face = Panel(edge.transform, Color.white, width, 68);
        face.raycastTarget = true;
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        var colors = button.colors;
        colors.normalColor = Pine;
        colors.highlightedColor = colors.selectedColor = new Color32(74, 94, 72, 255);
        colors.pressedColor = Ink;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        for (int side = -1; side <= 1; side += 2)
        {
            // Etiketin iki yanında küçük altın baklava ve ince çizgi.
            Panel(face.transform, Gold, 9, 9, side * (width / 2 - 26)).transform.localRotation = Quaternion.Euler(0, 0, 45);
            Panel(face.transform, Gold, 22, 1.5f, side * (width / 2 - 46));
        }
        Text(face.transform, label, 27, Gold, 0, 0, width, 60);
        return button;
    }

    internal static RectTransform Shade(Transform parent)
    {
        var shade = Panel(parent, new Color32(17, 22, 16, 195), 0, 0);
        shade.raycastTarget = true;
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        return shade.rectTransform;
    }

    internal static TMP_Text Text(Transform parent, string value, int size, Color color,
        float x, float y, float w = 700, float h = 60)
    {
        var t = Box(parent, "Label", w, h, x, y).gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.text = value;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        return t;
    }
}
