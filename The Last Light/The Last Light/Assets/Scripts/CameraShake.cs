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

        float elapsed = 0f;

        while (elapsed < duration)
        {
            float strength =
                1f - (elapsed / duration);

            Vector3 offset = new Vector3(
                Random.Range(-1f, 1f),
                Random.Range(-1f, 1f),
                0f
            ) * intensity * strength;

            cameraTransform.localPosition =
                originalPosition + offset;

            elapsed += Time.deltaTime;

            yield return null;
        }

        cameraTransform.localPosition =
            originalPosition;
    }
}