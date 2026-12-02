using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Combat, progression and reward checks against the actual saved scenes.</summary>
public static class ForestPatrolVerification
{
    private static void Check(bool condition, string message) { GuildHubVerification.Check(condition, message); }
    private static void Place(Rigidbody2D body, Vector2 position) { GuildHubVerification.Place(body, position); }

    private static void CheckSave(ForestPatrolQuest.Stage expectedStage, int coins)
    {
        JourneySaveData saved;
        string message;
        var session = JourneySession.Current;
        Check(JourneySaveStore.TryLoad(session.SavePath, out saved, out message) && saved.formatVersion == 3 &&
            saved.ledgerStage == 3 && saved.patrolStage == (int)expectedStage && saved.coins == coins && saved.playerHealth == session.Health,
            "Disk save preserves ledger completion, " + expectedStage + ", " + coins + " coins and current health");
    }

    private static void CheckHUD()
    {
        GuildHubVerification.CheckHUD(null);
        var hud = Object.FindObjectOfType<GuildQuestHUD>();
        var stats = hud.transform.Find("Guild Quest HUD/Player status/Health and coins").GetComponent<Text>();
        var session = JourneySession.Current;
        Check(stats.text == "HP " + session.Health + "/5     Coins " + session.Coins, "Visible health and coin totals match saved journey state");
    }

    public static IEnumerator Verify()
    {
        Check(Application.unityVersion == "2019.4.41f2", "Combat runs in Unity 2019.4.41f2");
        var session = JourneySession.Current;
        var quest = Object.FindObjectOfType<GuildLedgerQuest>();
        var player = session.Player;
        var body = player.GetComponent<Rigidbody2D>();
        var combat = player.GetComponent<PlayerCombat>();
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && session.PatrolStage == ForestPatrolQuest.Stage.NotStarted,
            "A version-1 save migrates its completed ledger quest without auto-accepting Forest Patrol");
        Check(session.Health == 5 && session.Coins == 0 && combat != null, "Migrated saves start combat with full health and zero coins");
        Check(!combat.TryAttack() && !combat.TakeDamage(1), "Guild Hub remains a safe area without combat damage");
        Check(!session.ClaimPatrolReward() && !session.RecordPatrolVictory(), "Rewards and victories cannot be recorded before the patrol");
        CheckHUD();
        Place(body, new Vector2(0, 0.7f));
        quest.Interact();
        Check(quest.DialogueOpen && quest.Prompt.Contains("Accept Forest Patrol") && !player.enabled,
            "Receptionist offers Forest Patrol after the ledger quest and pauses movement");
        Check(!combat.TryAttack(), "Magic attacks are blocked during conversations");
        quest.CloseDialogue();
        Check(session.PatrolStage == ForestPatrolQuest.Stage.NotStarted && session.Coins == 0 && player.enabled,
            "Closing the offer leaves the patrol unaccepted");
        quest.Interact();
        quest.Interact();
        Check(session.PatrolStage == ForestPatrolQuest.Stage.HuntSlime && !quest.DialogueOpen && player.enabled,
            "Accepting Forest Patrol starts the hunt and restores movement");
        Check(!session.AcceptPatrol() && session.Coins == 0, "The patrol cannot be accepted twice or pay a reward early");
        CheckSave(ForestPatrolQuest.Stage.HuntSlime, 0);
        quest.Interact();
        Check(quest.DialogueOpen && quest.DialogueText.Contains("Space"), "Receptionist explains the attack control during the active hunt");
        quest.CloseDialogue();

        var travel = GuildHubVerification.CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        player = session.Player;
        body = player.GetComponent<Rigidbody2D>();
        combat = player.GetComponent<PlayerCombat>();
        var area = Object.FindObjectOfType<JourneyArea>();
        var slime = area.patrolSlime;
        var slimeBody = slime.GetComponent<Rigidbody2D>();
        Check(slime != null && slime.gameObject.activeInHierarchy && slime.Health == 3,
            "The accepted patrol spawns one three-health slime on the forest path");
        Check(Object.FindObjectsOfType<ForestSlime>().Length == 1 && session.Health == 5, "Area travel preserves health without duplicating the slime");
        Check(!session.ClaimPatrolReward(), "Rewards cannot be claimed from the forest");
        CheckHUD();
        GuildHubVerification.Capture("07-forest-patrol");
        yield return 0.3;
        Check(combat.TryAttack(), "Space's attack method casts a magic pulse in the forest");
        Check(!combat.TryAttack() && slime.Health == 3, "Attack cooldown prevents instant repeats and distant enemies are unharmed");
        yield return 0.5;

        Place(body, new Vector2(2.5f, 0.3f));
        yield return 0.5;
        Check(slimeBody.position.x < 4.3f, "The slime approaches a nearby player using Physics2D");
        Place(body, slimeBody.position + Vector2.left * 0.9f);
        int healthBefore = session.Health;
        while (!slime.IsWindingUp) yield return 0.05;
        Check(session.Health == healthBefore && slime.healthLabel.text.Contains("incoming"),
            "The slime shows an amber warning before its attack deals damage");
        while (session.Health == healthBefore) yield return 0.05;
        Check(session.Health == healthBefore - 1, "A landed slime attack removes one player health");
        Check(!combat.TakeDamage(1) && session.Health == healthBefore - 1,
            "Temporary invulnerability prevents repeated contact damage in one hit window");
        slime.enabled = false;
        slimeBody.velocity = Vector2.zero;
        Place(body, new Vector2(0, 2.8f));
        Check(session.SaveProgress(), "Manual save stores damage taken during the hunt");
        Place(body, new Vector2(0, 1.5f));
        Check(session.LoadProgress(), "Manual load restores an active combat quest");
        yield return 0.9;
        Check(session.Health == 4 && Vector2.Distance(player.transform.position, new Vector2(0, 2.8f)) < 0.05f,
            "Loading restores saved health and position");

        while (session.Health > 1)
        {
            Check(combat.TakeDamage(1), "A later hit can damage the player after invulnerability expires");
            yield return 1.05;
        }
        Check(combat.TakeDamage(1), "The final hit triggers player defeat");
        Check(session.Health == 0 && session.IsRespawning && !player.enabled && !combat.TryAttack(),
            "Defeat pauses movement and attacks while recovery is in progress");
        Check(!session.SaveProgress() && !session.LoadProgress() && !Object.FindObjectOfType<AreaPortal>().TryTravel(),
            "Save, load and travel cannot interrupt defeat recovery");
        while (session.IsRespawning) yield return 0.1;
        Check(session.Health == 5 && player.enabled && Vector2.Distance(player.transform.position, new Vector2(0, 2.8f)) < 0.05f,
            "Defeat restores full health at the safe forest entrance");
        Check(session.PatrolStage == ForestPatrolQuest.Stage.HuntSlime && session.Coins == 0 && slime.Health == 3,
            "Recovery keeps quest progress and gives no unearned coins");
        CheckSave(ForestPatrolQuest.Stage.HuntSlime, 0);
        yield return 0.9;

        // Pause AI while checking attack geometry and cooldown independently of enemy movement.
        Place(body, new Vector2(-3.85f, 1));
        Place(slimeBody, new Vector2(-2.1f, 1));
        Check(!PlayerCombat.HasClearPath(player.transform, slime.transform) && combat.TryAttack() && slime.Health == 3,
            "Magic pulses cannot hit a slime through a solid tree trunk");
        yield return 0.5;
        Place(body, new Vector2(3.5f, 0.3f));
        Place(slimeBody, new Vector2(4.6f, 0.3f));
        Check(combat.TryAttack() && slime.Health == 2, "A clear pulse in range removes one slime health");
        Check(slimeBody.velocity.x > 0, "A landed pulse knocks the slime away from the player");
        slimeBody.velocity = Vector2.zero;
        Check(!combat.TryAttack() && slime.Health == 2, "Repeated input during cooldown cannot deal extra damage");
        yield return 0.05;
        GuildHubVerification.Capture("08-magic-pulse");
        yield return 0.5;
        Place(body, new Vector2(3.5f, 0.3f));
        Place(slimeBody, new Vector2(4.6f, 0.3f));
        Check(combat.TryAttack() && slime.Health == 1, "The slime requires another timed hit");
        slimeBody.velocity = Vector2.zero;
        yield return 0.5;
        Place(body, new Vector2(3.5f, 0.3f));
        Place(slimeBody, new Vector2(4.6f, 0.3f));
        Check(combat.TryAttack() && !slime.gameObject.activeSelf && session.PatrolStage == ForestPatrolQuest.Stage.ReturnToGuild,
            "The third pulse defeats the slime and advances Forest Patrol");
        Check(!slime.ReceiveHit(1, player.transform.position) && !session.RecordPatrolVictory() && session.Coins == 0,
            "Defeated enemies cannot award duplicate victories or coins");
        CheckSave(ForestPatrolQuest.Stage.ReturnToGuild, 0);
        Check(!session.ClaimPatrolReward(), "The defeated slime's reward still requires returning to the guild");
        yield return 0.2;
        CheckHUD();

        travel = GuildHubVerification.CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        quest = Object.FindObjectOfType<GuildLedgerQuest>();
        body = session.Player.GetComponent<Rigidbody2D>();
        Place(body, new Vector2(0, 0.7f));
        quest.Interact();
        Check(quest.Prompt.Contains("Claim 25 coins"), "Receptionist recognizes the completed patrol and offers its reward");
        quest.CloseDialogue();
        Check(session.Coins == 0 && session.PatrolStage == ForestPatrolQuest.Stage.ReturnToGuild,
            "Closing the reward dialogue keeps the reward unclaimed");
        quest.Interact();
        quest.Interact();
        Check(session.Coins == 25 && session.PatrolStage == ForestPatrolQuest.Stage.Complete && quest.DialogueOpen,
            "Hand-in completes Forest Patrol and adds exactly 25 coins");
        CheckSave(ForestPatrolQuest.Stage.Complete, 25);
        yield return 0.2;
        CheckHUD();
        GuildHubVerification.Capture("09-forest-patrol-reward");
        yield return 0.3;
        quest.Interact();
        quest.Interact();
        Check(quest.DialogueText.Contains("already been claimed"), "Later conversations acknowledge the claimed reward");
        quest.Interact();
        Check(session.Coins == 25 && !session.ClaimPatrolReward() && !session.AcceptPatrol(),
            "Repeat conversations and reward calls cannot farm coins or restart the patrol");
        Check(!JourneySaveStore.IsValid(new JourneySaveData { playerHealth = 0 }) &&
            !JourneySaveStore.IsValid(new JourneySaveData { coins = -1 }) &&
            !JourneySaveStore.IsValid(new JourneySaveData { patrolStage = 1, ledgerStage = 0 }),
            "Invalid health, negative coins and patrol progress without the ledger prerequisite are rejected");
        travel = GuildHubVerification.CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        Check(!Object.FindObjectOfType<JourneyArea>().patrolSlime.gameObject.activeSelf,
            "Returning to the forest does not respawn the defeated quest slime");
        Check(session.SaveProgress(), "Completed patrol and reward save before restarting Play Mode");
        CheckSave(ForestPatrolQuest.Stage.Complete, 25);
    }

    public static IEnumerator VerifyRestart()
    {
        while (JourneySession.Current == null || JourneySession.Current.IsTravelling ||
            SceneManager.GetActiveScene().name != "VillageForest") yield return 0.1;
        yield return 0.3;
        var session = JourneySession.Current;
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && session.PatrolStage == ForestPatrolQuest.Stage.Complete,
            "A fresh runtime restores both completed quests from disk");
        Check(session.Coins == 25 && session.Health == 5, "The coin reward and player health survive restarting Play Mode");
        Check(!Object.FindObjectOfType<JourneyArea>().patrolSlime.gameObject.activeSelf,
            "The quest slime stays defeated after restarting the game session");
        CheckHUD();
        GuildHubVerification.Capture("10-restored-forest-patrol");
        yield return 0.3;
        var travel = GuildHubVerification.CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        var quest = Object.FindObjectOfType<GuildLedgerQuest>();
        Place(session.Player.GetComponent<Rigidbody2D>(), new Vector2(0, 0.7f));
        quest.Interact();
        Check(quest.DialogueText.Contains("already been claimed"), "Receptionist remembers the claimed reward after a restart");
        quest.Interact();
        Check(session.Coins == 25 && !session.ClaimPatrolReward(), "Reward duplication remains blocked after a restart");
        CheckSave(ForestPatrolQuest.Stage.Complete, 25);
    }
}
