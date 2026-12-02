using UnityEngine;

/// <summary>Each area owns its own player, entrances and editable scene geometry.</summary>
public sealed class JourneyArea : MonoBehaviour
{
    public PlayerMovement player;
    public string defaultSpawnId = "start";
    public ForestSlime patrolSlime;

    private void Start()
    {
        if (FindObjectOfType<GuildLedgerQuest>() == null)
            gameObject.AddComponent<GuildQuestHUD>().Initialize(null);
    }

    public JourneySpawnPoint FindSpawn(string id)
    {
        JourneySpawnPoint fallback = null;
        foreach (var point in FindObjectsOfType<JourneySpawnPoint>())
        {
            if (point.id == id) return point;
            if (point.id == defaultSpawnId) fallback = point;
        }
        return fallback;
    }
}
