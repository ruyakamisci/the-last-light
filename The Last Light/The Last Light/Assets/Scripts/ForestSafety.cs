using UnityEngine;

// ForestGame's upright player capsule is 2 m high, radius 0.5 m.
public sealed class ForestSafety : MonoBehaviour
{
    public static readonly Vector3[] ClearingOffsets =
    {
        new Vector3(-7, 0, 0), new Vector3(7, 0, 0),
        new Vector3(0, 0, -7), new Vector3(-5, 0, 5),
        new Vector3(5, 0, 5), new Vector3(-5, 0, -5), new Vector3(5, 0, -5)
    };

    Terrain terrain;
    Rigidbody body;
    PlayerController player;
    Vector3 start, beforeAttack;
    Quaternion rotation, cameraRotation;
    LightOrb[] orbs;

    void Awake()
    {
        terrain = Terrain.activeTerrain;
        body = GetComponent<Rigidbody>();
        player = GetComponent<PlayerController>();
        start = body.position;
        rotation = body.rotation;
        cameraRotation = player.playerCamera.localRotation;
        orbs = FindObjectsByType<LightOrb>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    }

    public static bool TryStandingPoint(Terrain terrain, Vector3 candidate, Transform ignore,
        out Vector3 point, float maxSlope = 32f)
    {
        point = candidate;
        Vector3 offset = candidate - terrain.transform.position;
        var data = terrain.terrainData;
        Vector3 size = data.size;
        if (offset.x < 1 || offset.z < 1 || offset.x > size.x - 1 || offset.z > size.z - 1)
            return false;
        float u = offset.x / size.x, v = offset.z / size.z;
        if (data.IsHole((int)(u * data.holesResolution), (int)(v * data.holesResolution)) ||
            data.GetSteepness(u, v) > maxSlope) return false;
        point.y = terrain.transform.position.y + terrain.SampleHeight(candidate) + 1.08f;
        foreach (var hit in Physics.OverlapCapsule(point - Vector3.up * .5f,
            point + Vector3.up * .5f, .52f, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit is TerrainCollider || hit.transform.IsChildOf(ignore)) continue;
            return false;
        }
        return true;
    }

    bool Clear(Vector3 candidate, out Vector3 point)
    {
        if (!TryStandingPoint(terrain, candidate, transform, out point)) return false;
        foreach (var orb in orbs)
            if (orb.isActiveAndEnabled && (orb.transform.position - point).sqrMagnitude < 9)
                return false;
        return true;
    }

    public bool TryRecovery(Transform[] custom, out Vector3 point)
    {
        point = default;
        int configured = custom == null ? 0 : custom.Length;
        int first = Random.Range(0, ClearingOffsets.Length);
        for (int i = 0; i < configured + ClearingOffsets.Length; i++)
        {
            if (i < configured && !custom[i]) continue;
            Vector3 candidate = i < configured ? custom[i].position :
                start + ClearingOffsets[(first + i - configured) % ClearingOffsets.Length];
            if (Clear(candidate, out point) && (body.position - point).sqrMagnitude >= 16)
                return true;
        }
        return false;
    }

    public void RememberPosition() => beforeAttack = body.position;

    public void CheckAfterAttack()
    {
        if (!UnsafePosition() && TryStandingPoint(terrain, body.position, transform, out _)) return;
        if (Clear(beforeAttack, out var point)) Move(point, false);
        else ResetPosition();
    }

    bool UnsafePosition()
    {
        Vector3 offset = body.position - terrain.transform.position;
        Vector3 size = terrain.terrainData.size;
        return offset.x < .6f || offset.z < .6f ||
            offset.x > size.x - .6f || offset.z > size.z - .6f ||
            offset.y < terrain.SampleHeight(body.position) - 1;
    }

    void FixedUpdate()
    {
        if (player.enabled && UnsafePosition()) ResetPosition();
    }

    public void ResetPosition()
    {
        if (Clear(start, out var point))
        {
            Move(point, true);
            return;
        }
        foreach (var offset in ClearingOffsets)
            if (Clear(start + offset, out point))
            {
                Move(point, true);
                return;
            }
        Debug.LogWarning("Başlangıç çevresinde güvenli konum bulunamadı.");
    }

    void Move(Vector3 point, bool resetView)
    {
        body.linearVelocity = body.angularVelocity = Vector3.zero;
        body.position = point;
        if (resetView)
        {
            body.rotation = rotation;
            player.playerCamera.localRotation = cameraRotation;
        }
        Physics.SyncTransforms();
    }
}
