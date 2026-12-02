using UnityEngine;

public sealed class AreaPortal : MonoBehaviour
{
    public string targetScene;
    public string targetSpawnId;
    public string destinationLabel;
    [Min(0.1f)] public float interactionDistance = 0.9f;

    public bool IsInRange(PlayerMovement player)
    {
        return player != null && Vector2.Distance(player.transform.position, transform.position) <= interactionDistance;
    }

    public bool TryTravel()
    {
        var session = JourneySession.Current;
        var quest = FindObjectOfType<GuildLedgerQuest>();
        return session != null && !session.IsTravelling && !session.IsRespawning && !session.IsMenuOpen && IsInRange(session.Player) &&
            (quest == null || !quest.DialogueOpen) && session.TravelTo(targetScene, targetSpawnId);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.E)) TryTravel();
    }
}
