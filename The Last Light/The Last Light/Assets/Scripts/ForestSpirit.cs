
using UnityEngine;

public class ForestSpirit : MonoBehaviour
{
    public Transform player;

    public float followSpeed = 3f;
    public float floatHeight = 0.15f;
    public float floatSpeed = 2f;

    public Vector3 offset =
        new Vector3(1.5f, 0.7f, 2f);

    public bool isFollowing = true;

    public float emissionIntensity = 4f;

    private Vector3 startPosition;
    private Material spiritMaterial;

    void Start()
    {
        startPosition = transform.position;

        spiritMaterial = GetComponent<Renderer>().material;
        spiritMaterial.EnableKeyword("_EMISSION");

        SetEmotion("neutral");
    }

    void Update()
    {
        Vector3 targetPosition = startPosition;

        if (isFollowing)
        {
            targetPosition = player.TransformPoint(offset);
        }

        targetPosition.y +=
            Mathf.Sin(Time.time * floatSpeed) * floatHeight;

        transform.position = Vector3.Lerp(
            transform.position,
            targetPosition,
            followSpeed * Time.deltaTime
        );
    }

    public void SetEmotion(string emotion)
    {
        if (spiritMaterial == null)
        {
            spiritMaterial = GetComponent<Renderer>().material;
            spiritMaterial.EnableKeyword("_EMISSION");
        }

        string hexColor;

        switch (emotion)
        {
            case "curious":
                hexColor = "#79C9FF";
                break;

            case "happy":
                hexColor = "#FFD26C";
                break;

            case "sad":
                hexColor = "#8290DF";
                break;

            case "suspicious":
                hexColor = "#BA94DC";
                break;

            case "angry":
                hexColor = "#FF493D";
                break;

            default:
                hexColor = "#75DBBD";
                break;
        }

        if (ColorUtility.TryParseHtmlString(
            hexColor, out Color emotionColor))
        {
            spiritMaterial.SetColor(
                "_BaseColor", emotionColor
            );

            spiritMaterial.SetColor(
                "_EmissionColor",
                emotionColor * emissionIntensity
            );
        }
    }
}
