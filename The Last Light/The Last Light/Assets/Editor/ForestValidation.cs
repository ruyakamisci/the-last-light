using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Read-only check. The sampled grid estimates access, it cannot simulate player input.
public static class ForestValidation
{
    [MenuItem("The Last Light/Validate ForestGame")]
    public static void Validate()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "ForestGame" || Application.isPlaying || SceneManager.sceneCount != 1)
        {
            Debug.LogError("Edit Mode'da yalnızca ForestGame sahnesini açın.");
            return;
        }
        var player = Object.FindFirstObjectByType<PlayerController>();
        var heart = Object.FindFirstObjectByType<ForestHeart>();
        var dialogue = Object.FindFirstObjectByType<DialogueManager>();
        var wolf = Object.FindFirstObjectByType<WolfEncounter>();
        var terrain = Terrain.activeTerrain;
        var orbs = Object.FindObjectsByType<LightOrb>(FindObjectsSortMode.None);
        bool valid = player && player.CompareTag("Player") && player.playerCamera &&
            player.GetComponent<CapsuleCollider>() && player.GetComponent<Rigidbody>() &&
            heart && heart.playerEnergy && heart.playerEnergy == player.GetComponent<PlayerEnergy>() &&
            heart.playerEnergy.lightEssenceText && heart.heartLight && heart.lanternCore &&
            heart.victoryScreen && heart.requiredEssence == 5 && terrain && terrain.GetComponent<TerrainCollider>() &&
            dialogue && dialogue.playerController == player && dialogue.dialoguePanel &&
            dialogue.playerInput && dialogue.npcMessageText && dialogue.llmClient &&
            dialogue.forestSpirit && (dialogue.voiceClient || dialogue.forestSpirit.GetComponent<VoiceClient>()) &&
            wolf && wolf.wolfQuiz && wolf.wolfVisual && wolf.wolfAudio && wolf.growlSound &&
            wolf.battleIdleSound && wolf.attackSound && Object.FindFirstObjectByType<EventSystem>() &&
            Resources.Load<Sprite>("UI/Parchment") && Resources.Load<AudioClip>("Audio/ForestMusic") &&
            Resources.Load<AudioClip>("Audio/ForestAmbience");
        int available = 0;
        foreach (var orb in orbs.OrderBy(o => o.requiredPreviousEssence))
        {
            var trigger = orb.GetComponent<SphereCollider>();
            valid &= trigger && trigger.enabled && trigger.isTrigger && orb.lightPuzzle &&
                (!(orb.lightPuzzle is LightPuzzle mirrors) || mirrors.puzzleGrid) &&
                orb.energyAmount == 1 && orb.requiredPreviousEssence <= available;
            bool isAlchemy = orb.lightPuzzle is QuizPuzzle;
            var glow = orb.GetComponent<AlchemyOrbGlow>();
            valid &= isAlchemy
                ? orb.requiredPreviousEssence == 4 && glow && glow.HasShader
                : orb.requiredPreviousEssence == 0 && !glow;
            available += orb.energyAmount;
        }
        if (!valid || orbs.Length != 5 || orbs.Select(o => o.lightPuzzle.GetType()).Distinct().Count() != 5)
        {
            Debug.LogError("ForestGame bağlantılarını, tetikleyicileri ve öz koşullarını kontrol edin.");
            return;
        }

        Physics.SyncTransforms();
        Vector3 start = player.transform.position;
        var reachable = SampleArea(terrain, player.transform, start);
        int safe = ForestSafety.ClearingOffsets.Count(offset =>
            reachable.Any(p => FlatDistance(p, start + offset) < .1f));
        Debug.Log($"ForestGame | Başlangıç {start} | Güvenli öz noktaları {safe}/{ForestSafety.ClearingOffsets.Length}");
        valid = safe > 0 && reachable.Count > 0;
        foreach (var orb in orbs)
        {
            var trigger = orb.GetComponent<SphereCollider>();
            var center = trigger.bounds.center;
            bool touch = reachable.Any(p =>
            {
                p.y += Mathf.Clamp(center.y - p.y, -.5f, .5f);
                return Vector3.Distance(p, center) < .5f + trigger.bounds.extents.x;
            });
            float distance = Vector3.Distance(center, heart.transform.position);
            bool clear = ForestSafety.TryStandingPoint(terrain, center, player.transform, out _);
            Debug.Log($"ForestGame | {orb.name} {center} | {orb.lightPuzzle.GetType().Name} | " +
                $"Erişim {touch} | Boş alan {clear} | Kadim Ağaç {distance:F1} m");
            valid &= touch && clear && distance >= 35f && distance <= 65f;
        }

        int spots = reachable.Count(p => Vector3.Distance(p, heart.transform.position) <= heart.interactionDistance);
        Debug.Log($"ForestGame | Kadim Ağaç etkileşim noktaları {spots}");
        if (!valid || spots == 0) Debug.LogError("ForestGame erişim kontrolü başarısız.");
        else Debug.Log("ForestGame bağlantı ve örneklenmiş erişim kontrolü geçti.");
    }

    static float FlatDistance(Vector3 a, Vector3 b) =>
        Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

    static List<Vector3> SampleArea(Terrain terrain, Transform player, Vector3 start)
    {
        // Sample at half-metre spacing from spawn, excluding holes, steep slopes and blocked capsules.
        const float step = .5f;
        Vector3[] directions = { Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
        // The painted climb to the rune stones is walkable with PlayerController,
        // but is too steep for respawning. Only the traversal estimate allows that climb.
        var data = terrain.terrainData;
        int path = System.Array.FindIndex(data.terrainLayers, layer => layer && layer.name == "SandPolygon_01");
        int width = data.alphamapWidth, height = data.alphamapHeight;
        var weights = path >= 0 ? data.GetAlphamaps(0, 0, width, height) : null;
        var visited = new HashSet<Vector2Int>();
        var queue = new Queue<Vector3>();
        var reachable = new List<Vector3>();
        queue.Enqueue(start);
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            var key = new Vector2Int(Mathf.RoundToInt(p.x / step), Mathf.RoundToInt(p.z / step));
            if (visited.Contains(key)) continue;
            Vector3 local = p - terrain.transform.position;
            int x = Mathf.Clamp((int)(local.x * width / data.size.x), 0, width - 1);
            int z = Mathf.Clamp((int)(local.z * height / data.size.z), 0, height - 1);
            bool onTrail = weights != null && weights[z, x, path] >= .35f;
            if (!ForestSafety.TryStandingPoint(terrain, p, player, out var ground, onTrail ? 50f : 32f))
                continue;
            if (Mathf.Abs(ground.y - p.y) > (onTrail ? .62f : .45f)) continue;
            visited.Add(key);
            reachable.Add(ground);
            foreach (var direction in directions) queue.Enqueue(ground + direction * step);
        }
        return reachable;
    }
}
