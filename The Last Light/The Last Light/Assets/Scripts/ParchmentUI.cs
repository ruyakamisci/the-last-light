using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class ParchmentUI : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Initialize()
    {
        SceneManager.sceneLoaded -= ApplySkin;
        SceneManager.sceneLoaded += ApplySkin;
    }

    static void ApplySkin(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != "ForestGame")
            return;

        Sprite parchment =
            Resources.Load<Sprite>("UI/Parchment");

        if (parchment == null)
        {
            Debug.LogWarning("Parchment dokusu bulunamadi.");
            return;
        }

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            foreach (Image image in
                root.GetComponentsInChildren<Image>(true))
            {
                switch (image.gameObject.name)
                {
                    case "DialoguePanel":
                        SetParchment(image, parchment,
                            new Color32(255, 245, 223, 255));
                        break;

                    case "LightPuzzlePanel":
                    case "RunePuzzlePanel":
                    case "MemoryPuzzlePanel":
                    case "BlockPuzzlePanel":
                    case "QuizPuzzlePanel":
                    case "WolfPuzzlePnael":
                        SetParchment(image, parchment,
                            new Color32(104, 70, 40, 255));
                        break;

                    case "VictoryPanel":
                        SetParchment(image, parchment,
                            new Color32(92, 98, 73, 255));
                        break;
                }
            }
        }
    }

    static void SetParchment(
        Image image, Sprite sprite, Color color)
    {
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.preserveAspect = false;
        image.color = color;
    }
}