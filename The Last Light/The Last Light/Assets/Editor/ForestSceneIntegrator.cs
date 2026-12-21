using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using System.Linq;

public static class ForestSceneIntegrator
{
    private const string SourcePath =
        "Assets/Scenes/SampleScene.unity";

    private const string TargetPath =
        "Assets/Scenes/ForestGame.unity";

    [MenuItem("The Last Light/Integrate Forest Scene")]
    public static void Integrate()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogError("Once Play Mode'dan cik.");
            return;
        }

        if (!EditorSceneManager
            .SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        Scene target = EditorSceneManager.OpenScene(
            TargetPath, OpenSceneMode.Single
        );

        GameObject[] oldRoots =
            target.GetRootGameObjects();

        if (oldRoots.Any(
            obj => obj.name == "WolfEncounterManager"))
        {
            Debug.LogWarning(
                "Bu sahne daha once entegre edilmis."
            );

            return;
        }

        Scene source = EditorSceneManager.OpenScene(
            SourcePath, OpenSceneMode.Additive
        );

        string[] gameplayNames =
        {
            "Player",
            "GameHUD",
            "EventSystem",
            "ForestSpirit",
            "ForestHeart",
            "DialogueManager",
            "WolfEncounterManager",
            "LightOrb",
            "LightOrb_Runes",
            "LightOrb_Blocks",
            "LightOrb_Memory",
            "LightOrb_Alchemy"
        };

        Dictionary<string, string> positionMap =
            new Dictionary<string, string>()
        {
            { "Player", "Player" },
            { "ForestSpirit", "ForestSpirit" },
            { "ForestHeart", "ForestHeart" },

            { "LightOrb", "LightOrb" },
            { "LightOrb_Runes", "LightOrb (1)" },
            { "LightOrb_Blocks", "LightOrb (2)" },
            { "LightOrb_Memory", "LightOrb (3)" },
            { "LightOrb_Alchemy", "LightOrb (4)" }
        };

        Dictionary<string, GameObject> gameplay =
            new Dictionary<string, GameObject>();

        // Kaynak sahnedeki oyun nesnelerini bul
        foreach (string objectName in gameplayNames)
        {
            GameObject obj = source
                .GetRootGameObjects()
                .FirstOrDefault(
                    item => item.name == objectName
                );

            if (obj == null)
            {
                Debug.LogError(
                    "Nesne bulunamadi: " + objectName
                );

                EditorSceneManager.CloseScene(source, true);
                return;
            }

            gameplay.Add(objectName, obj);
        }

        ForestAtmosphere atmosphere = oldRoots
            .Select(obj => obj.GetComponent<ForestAtmosphere>())
            .FirstOrDefault(component => component != null);

        ForestHeart heart =
            gameplay["ForestHeart"].GetComponent<ForestHeart>();

        Camera playerCamera = gameplay["Player"]
            .GetComponentInChildren<Camera>(true);

        if (atmosphere == null ||
            heart == null ||
            playerCamera == null)
        {
            Debug.LogError(
                "Entegrasyon icin gerekli bilesenler eksik."
            );

            EditorSceneManager.CloseScene(source, true);
            return;
        }

        // Semih'in yerlesim konumlarini sakla
        Dictionary<string, Vector3> positions =
            new Dictionary<string, Vector3>();

        foreach (var entry in positionMap)
        {
            GameObject oldObject = oldRoots
                .FirstOrDefault(
                    obj => obj.name == entry.Value
                );

            if (oldObject != null)
            {
                positions[entry.Key] =
                    oldObject.transform.position;
            }
        }

        // Sadece final sahnesindeki eski oyun nesnelerini kaldir
        foreach (GameObject obj in oldRoots)
        {
            bool isOldGameplay =
                gameplayNames.Contains(obj.name) ||
                obj.name.StartsWith("LightOrb");

            if (isOldGameplay)
            {
                Object.DestroyImmediate(obj);
            }
        }

        SceneManager.SetActiveScene(target);

        // Guncel oyun nesnelerini final sahnesine tasi
        foreach (var entry in gameplay)
        {
            GameObject obj = entry.Value;

            SceneManager.MoveGameObjectToScene(
                obj, target
            );

            if (positions.ContainsKey(entry.Key))
            {
                obj.transform.position =
                    positions[entry.Key];
            }
        }

        // Atmosfer sistemini guncel nesnelere bagla
        atmosphere.forestHeart = heart;
        atmosphere.playerCamera = playerCamera;

        EditorSceneManager.MarkSceneDirty(target);

        if (!EditorSceneManager.SaveScene(target))
        {
            Debug.LogError(
                "ForestGame sahnesi kaydedilemedi."
            );

            return;
        }

        // SampleScene'deki degisiklikleri kaydetmeden kapat
        EditorSceneManager.CloseScene(source, true);

        Debug.Log(
            "ORMAN ENTEGRASYONU BASARIYLA TAMAMLANDI!"
        );
    }
}