using UnityEngine;
using System.Collections;

public class CameraShake : MonoBehaviour
{
    public static IEnumerator Shake(
        Transform cameraTransform,
        float duration,
        float intensity)
    {
        if (cameraTransform == null)
            yield break;

        Vector3 originalPosition =
            cameraTransform.localPosition;

        float phase = Random.Range(0f, Mathf.PI * 2f);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            float strength =
                1f - (elapsed / duration);

            // Rastgele yonde tam gucle baslar, akici salinarak soner.
            Vector3 offset = new Vector3(
                Mathf.Cos(phase + elapsed * 42f),
                Mathf.Sin(phase + elapsed * 55f),
                0f
            ) * intensity * strength * strength;

            cameraTransform.localPosition =
                originalPosition + offset;

            elapsed += Time.deltaTime;

            yield return null;
        }

        cameraTransform.localPosition =
            originalPosition;
    }
}