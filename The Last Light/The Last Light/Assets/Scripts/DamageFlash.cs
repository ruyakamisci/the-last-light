using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class DamageFlash : MonoBehaviour
{
    public static IEnumerator Play(
        float duration,
        float intensity)
    {
        GameObject canvasObject =
            new GameObject(
                "DamageFlashCanvas",
                typeof(RectTransform),
                typeof(Canvas)
            );

        Canvas canvas =
            canvasObject.GetComponent<Canvas>();

        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        GameObject imageObject =
            new GameObject(
                "DamageVignette",
                typeof(RectTransform),
                typeof(Image)
            );

        imageObject.transform.SetParent(
            canvasObject.transform, false
        );

        Image image = imageObject.GetComponent<Image>();
        image.raycastTarget = false;

        RectTransform rect = image.rectTransform;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        int size = 128;

        Texture2D texture = new Texture2D(
            size,
            size,
            TextureFormat.RGBA32,
            false
        );

        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx =
                    Mathf.Abs((x / (float)(size - 1)) * 2f - 1f);

                float ny =
                    Mathf.Abs((y / (float)(size - 1)) * 2f - 1f);

                float edge =
                    Mathf.Max(nx, ny);

                float alpha = Mathf.SmoothStep(
                    0f,
                    1f,
                    Mathf.InverseLerp(0.45f, 1f, edge)
                );

                texture.SetPixel(
                    x, y,
                    new Color(1f, 1f, 1f, alpha)
                );
            }
        }

        texture.Apply();

        Sprite sprite = Sprite.Create(
            texture,
            new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f)
        );

        image.sprite = sprite;

        float elapsed = 0f;

        while (elapsed < duration)
        {
            float alpha = Mathf.Lerp(
                intensity,
                0f,
                elapsed / duration
            );

            image.color = new Color(
                0.65f, 0.02f, 0.02f, alpha
            );

            elapsed += Time.unscaledDeltaTime;

            yield return null;
        }

        Destroy(canvasObject);
        Destroy(sprite);
        Destroy(texture);
    }
}