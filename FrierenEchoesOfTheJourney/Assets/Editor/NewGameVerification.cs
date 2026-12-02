using System.Collections;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Confirmation, failure recovery and a complete fresh journey use isolated saves.</summary>
public static class NewGameVerification
{
    private static void Check(bool condition, string text) { GuildHubVerification.Check(condition, text); }
    private static void Place(Vector2 position) { GuildHubVerification.Place(JourneySession.Current.Player.GetComponent<Rigidbody2D>(), position); }

    private static Button FindButton(string path)
    {
        return Object.FindObjectOfType<GuildQuestHUD>().transform.Find("Guild Quest HUD/" + path).GetComponent<Button>();
    }

    private static JourneySaveData ReadSave(string path = null)
    {
        JourneySaveData saved;
        string message;
        Check(JourneySaveStore.TryLoad(path ?? JourneySession.Current.SavePath, out saved, out message), "The journey save is readable");
        return saved;
    }

    private static void CheckAdvanced()
    {
        var session = JourneySession.Current;
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && session.PatrolStage == ForestPatrolQuest.Stage.Complete &&
            session.Coins == 5 && session.HealthPotions == 2 && session.Health == 2,
            "The existing journey retains both completed quests, coins, potions and injured health");
    }

    private static void CheckFresh()
    {
        var session = JourneySession.Current;
        Check(SceneManager.GetActiveScene().name == "GuildHub" && !session.IsTravelling,
            "New Game arrives in the Guild Hub");
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.NotStarted && session.PatrolStage == ForestPatrolQuest.Stage.NotStarted &&
            session.Coins == 0 && session.HealthPotions == 0 && session.Health == PlayerCombat.MaximumHealth,
            "New Game clears both quests, coins and potions and restores full health");
        Check(Vector2.Distance(session.Player.transform.position, Vector2.zero) < 0.05f && session.Player.enabled &&
            session.Player.GetComponent<Rigidbody2D>().velocity == Vector2.zero && !session.IsMenuOpen,
            "The player starts at the original arrival point with movement usable and all menus closed");
        Check(GameObject.Find("GoldLedger") != null && !Object.FindObjectOfType<GuildLedgerQuest>().DialogueOpen,
            "The gold ledger and receptionist are ready for a new playthrough");
        Check(Object.FindObjectsOfType<JourneySession>().Length == 1 && Object.FindObjectsOfType<PlayerMovement>().Length == 1 &&
            Object.FindObjectsOfType<GuildQuestHUD>().Length == 1 && Object.FindObjectsOfType<Canvas>().Length == 1 &&
            Object.FindObjectsOfType<EventSystem>().Length == 1,
            "Restarting leaves one journey session, player, HUD, canvas and UI event system");
        GuildHubVerification.CheckHUD(null);
        var saved = ReadSave();
        Check(saved.ledgerStage == 0 && saved.patrolStage == 0 && saved.coins == 0 && saved.healthPotions == 0 &&
            saved.playerHealth == 5 && saved.sceneName == "GuildHub" && saved.spawnId == "start",
            "The fresh journey is persisted in the save file");
    }

    public static IEnumerator Verify()
    {
        while (JourneySession.Current == null || JourneySession.Current.IsTravelling || SceneManager.GetActiveScene().name != "VillageForest")
            yield return 0.1;
        yield return 0.3;
        var session = JourneySession.Current;
        Check(Application.unityVersion == "2019.4.41f2", "New Game runs in Unity 2019.4.41f2");
        CheckAdvanced();
        var advanced = ReadSave();
        Check(!session.ConfirmNewGame(), "A new game cannot start without first opening its confirmation");
        Check(Object.FindObjectOfType<GraphicRaycaster>() != null && EventSystem.current != null,
            "The HUD has mouse input support for the New Game and confirmation buttons");
        string before = File.ReadAllText(session.SavePath);
        var body = session.Player.GetComponent<Rigidbody2D>();
        body.velocity = Vector2.right;
        FindButton("Journey save/New game").onClick.Invoke();
        Check(session.NewGameConfirmationOpen && !session.Player.enabled && body.velocity == Vector2.zero,
            "The visible New Game button opens confirmation and stops movement");
        var combat = session.Player.GetComponent<PlayerCombat>();
        Check(!session.RequestNewGame() && !combat.TryAttack() && !combat.TakeDamage(1) && !session.UseHealthPotion() &&
            !session.LoadProgress() && !session.ToggleInventory() && !session.TravelTo("GuildHub", "from-forest"),
            "Confirmation blocks duplicate prompts, combat, items, loading, inventory and travel");
        yield return 0.2;
        var overlay = Object.FindObjectOfType<GuildQuestHUD>().transform.Find("Guild Quest HUD/New game confirmation");
        Check(overlay.gameObject.activeInHierarchy && overlay.GetComponent<Image>().raycastTarget,
            "Confirmation is visible and blocks clicks on the underlying game");
        GuildHubVerification.Capture("14-new-game-confirmation");
        yield return 0.3;
        FindButton("New game confirmation/Confirmation panel/Cancel new game").onClick.Invoke();
        Check(!session.IsMenuOpen && session.Player.enabled && before == File.ReadAllText(session.SavePath),
            "Cancel closes confirmation, restores movement and leaves the save byte-for-byte unchanged");
        CheckAdvanced();
        Check(session.ToggleInventory() && session.RequestNewGame() && !session.InventoryOpen,
            "New Game can be requested from inventory without overlapping menus");
        session.CancelNewGame();
        Check(session.Player.enabled && !session.IsMenuOpen, "Cancelling from inventory restores normal play");
        CheckAdvanced();

        yield return 1;
        Check(combat.TakeDamage(session.Health) && session.IsRespawning && !session.RequestNewGame(),
            "The brief defeat-recovery transition cannot be interrupted by a reset prompt");
        yield return 0.1;
        Check(!FindButton("Journey save/New game").interactable, "The New Game button is disabled during defeat recovery");
        while (session.IsRespawning) yield return 0.1;
        string message;
        Check(JourneySaveStore.TrySave(session.SavePath, advanced, out message) && session.LoadProgress(),
            "The advanced test checkpoint can be restored after the recovery check");
        CheckAdvanced();

        var portal = Object.FindObjectOfType<AreaPortal>();
        Place((Vector2)portal.transform.position + Vector2.down * 0.85f);
        Check(portal.TryTravel() && !session.RequestNewGame(), "A reset prompt cannot interrupt an active scene transition");
        while (session.IsTravelling || SceneManager.GetActiveScene().name != "GuildHub") yield return 0.1;
        yield return 0.2;
        Place(new Vector2(0, 0.7f));
        var quest = Object.FindObjectOfType<GuildLedgerQuest>();
        quest.Interact();
        Check(quest.DialogueOpen && session.RequestNewGame() && !quest.DialogueOpen,
            "New Game safely closes an existing conversation before confirmation");
        session.CancelNewGame();
        CheckAdvanced();
        Check(session.OpenShop() && session.RequestNewGame() && !session.ShopOpen,
            "New Game safely replaces an open shop with its confirmation");
        session.CancelNewGame();
        Check(session.Player.enabled && session.SaveProgress(), "Cancelling from the shop keeps normal play and saving usable");
        CheckAdvanced();

        Check(session.RequestNewGame(), "Confirmation can be opened again before starting over");
        before = File.ReadAllText(session.SavePath);
        using (var locked = new FileStream(session.SavePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Check(!session.ConfirmNewGame() && session.NewGameConfirmationOpen && !session.IsTravelling,
                "A locked save prevents reset and keeps confirmation open for retry or cancellation");
        }
        Check(before == File.ReadAllText(session.SavePath), "A failed reset preserves the existing primary save");
        CheckAdvanced();
        Check(session.NewGameMessage.Contains("unchanged"), "A failed reset clearly reports that the current journey was kept");
        var oldPlayer = session.Player;
        var confirm = FindButton("New game confirmation/Confirmation panel/Confirm new game");
        confirm.onClick.Invoke();
        Check(session.IsTravelling && !session.NewGameConfirmationOpen && !session.ConfirmNewGame(),
            "The confirmation button starts one reset and rejects repeated confirmation");
        while (session.IsTravelling || SceneManager.GetActiveScene().name != "GuildHub") yield return 0.1;
        yield return 0.3;
        Check(oldPlayer == null, "New Game reloads the Guild Hub even when the player was already in that area");
        CheckFresh();
        var archived = ReadSave(session.SavePath + ".before-new-game");
        Check(archived.ledgerStage == 3 && archived.patrolStage == 3 && archived.coins == 5 && archived.healthPotions == 2 && archived.playerHealth == 2,
            "The previous journey is retained in a separate local checkpoint");
        Check(session.LoadProgress(), "Manual load remains available after starting a new game");
        CheckFresh();
        GuildHubVerification.Capture("15-new-game-start");
        yield return 0.3;

        // Replay enough of the game to prove both quest objects and encounter unlocks reset.
        quest = Object.FindObjectOfType<GuildLedgerQuest>();
        Place(new Vector2(0, 0.7f));
        quest.Interact();
        Check(quest.DialogueOpen && quest.Prompt.Contains("Accept quest"), "The receptionist offers the ledger quest again");
        quest.Interact();
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.FindLedger, "The ledger quest can be accepted in the new game");
        Place(new Vector2(4, -2));
        quest.Interact();
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.ReturnLedger && GameObject.Find("GoldLedger") == null,
            "The reset ledger can be collected again");
        Place(new Vector2(0, 0.7f));
        quest.Interact();
        quest.Interact();
        quest.Interact();
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && !quest.DialogueOpen,
            "The ledger can be handed in again after a reset");
        quest.Interact();
        quest.Interact();
        Check(session.PatrolStage == ForestPatrolQuest.Stage.HuntSlime && session.Coins == 0,
            "Forest Patrol can be unlocked again without restoring an old reward");
        var travel = GuildHubVerification.CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        var oldSlime = Object.FindObjectOfType<JourneyArea>().patrolSlime;
        Check(oldSlime.gameObject.activeInHierarchy && oldSlime.Health == 3, "The new patrol spawns a fresh slime encounter");
        Check(session.RequestNewGame() && session.ConfirmNewGame(), "A second New Game can start from Village Forest");
        Check(!session.ConfirmNewGame() && !session.RequestNewGame(), "Repeated reset requests cannot interrupt the pending reset");
        while (session.IsTravelling || SceneManager.GetActiveScene().name != "GuildHub") yield return 0.1;
        yield return 0.3;
        Check(oldSlime == null, "Resetting from the forest unloads the previous encounter");
        CheckFresh();
        string freshJson = File.ReadAllText(session.SavePath);
        File.WriteAllText(session.SavePath, "damaged-primary-save");
        var recovered = ReadSave();
        Check(recovered.ledgerStage == 0 && recovered.patrolStage == 0 && recovered.coins == 0 && recovered.healthPotions == 0 && recovered.playerHealth == 5,
            "Backup recovery after New Game cannot resurrect the previous journey");
        File.WriteAllText(session.SavePath, freshJson);
        Check(session.SaveProgress(), "The fresh journey remains saved before restarting Play Mode");
    }

    public static IEnumerator VerifyRestart()
    {
        while (JourneySession.Current == null || JourneySession.Current.IsTravelling) yield return 0.1;
        yield return 0.3;
        CheckFresh();
        Check(FindButton("Journey save/New game").interactable, "New Game remains available in the restarted session");
        GuildHubVerification.Capture("16-restored-new-game");
        yield return 0.3;
        var travel = GuildHubVerification.CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        Check(!Object.FindObjectOfType<JourneyArea>().patrolSlime.gameObject.activeSelf,
            "The old defeated or active slime is not restored before the patrol is accepted again");
        Check(Object.FindObjectsOfType<EventSystem>().Length == 1, "UI mouse input remains available after post-reset travel");
        travel = GuildHubVerification.CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        Check(JourneySession.Current.LedgerStage == GuildLedgerQuest.QuestStage.NotStarted && GameObject.Find("GoldLedger") != null,
            "The new quest state remains fresh after another area round trip");
    }
}

/// <summary>Lets the keyboard and mouse be checked without using the player's save.</summary>
[InitializeOnLoad]
public static class NewGameInputPreview
{
    private const string RunningKey = "Frieren.NewGameInputPreview.Running";
    private const string EnvironmentKey = "Frieren.NewGameInputPreview.PreviousEnvironment";

    static NewGameInputPreview() { EditorApplication.playModeStateChanged += OnPlayModeChanged; }

    [MenuItem("Frieren/Preview New Game Controls (Isolated Save)")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
        string path = Path.GetFullPath(Path.Combine("Validation", "VerificationSaves", "manual-new-game", "journey-v1.json"));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var advanced = new JourneySaveData { ledgerStage = 3, patrolStage = 3, coins = 5, healthPotions = 2,
            playerHealth = 2, sceneName = "VillageForest", spawnId = "from-guild" };
        File.WriteAllText(path, JsonUtility.ToJson(advanced, true));
        SessionState.SetString(EnvironmentKey, System.Environment.GetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE") ?? "");
        SessionState.SetBool(RunningKey, true);
        System.Environment.SetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE", path);
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(RunningKey, false)) return;
        SessionState.SetBool(RunningKey, false);
        string previous = SessionState.GetString(EnvironmentKey, "");
        System.Environment.SetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE", string.IsNullOrEmpty(previous) ? null : previous);
        EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
    }
}
