using System;
using System.Collections;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Repeatable checks against the real scene and Physics2D in Play Mode.</summary>
[InitializeOnLoad]
public static class GuildHubVerification
{
    private const string RunningKey = "Frieren.GuildHubVerification.Running";
    private const string BatchKey = "Frieren.GuildHubVerification.Batch";
    private const string FailedKey = "Frieren.GuildHubVerification.Failed";
    private const string PhaseKey = "Frieren.GuildHubVerification.Phase";
    private const string ReportKey = "Frieren.GuildHubVerification.Report";
    private const string PreviousEnvironmentKey = "Frieren.GuildHubVerification.PreviousEnvironment";
    private const string PatrolSuiteKey = "Frieren.GuildHubVerification.PatrolSuite";
    private const string InventorySuiteKey = "Frieren.GuildHubVerification.InventorySuite";
    private const string NewGameSuiteKey = "Frieren.GuildHubVerification.NewGameSuite";
    private static readonly StringBuilder report = new StringBuilder();
    private static IEnumerator sequence;
    private static double nextStep;
    private static double timeout;
    private static string OutputDirectory { get { return Path.GetFullPath("Validation"); } }

    static GuildHubVerification()
    {
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update += Tick;
    }

    [MenuItem("Frieren/Verify Connected Journey in Play Mode")]
    public static void RunFromMenu() { Start(false); }

    public static void RunBatch() { Start(true); }

    [MenuItem("Frieren/Verify Forest Patrol in Play Mode")]
    public static void RunPatrolFromMenu() { Start(false, true); }

    public static void RunPatrolBatch() { Start(true, true); }

    [MenuItem("Frieren/Verify Inventory and Shop in Play Mode")]
    public static void RunInventoryFromMenu() { Start(false, false, true); }

    public static void RunInventoryBatch() { Start(true, false, true); }

    [MenuItem("Frieren/Verify New Game in Play Mode")]
    public static void RunNewGameFromMenu() { Start(false, false, false, true); }

    public static void RunNewGameBatch() { Start(true, false, false, true); }

    private static void Start(bool batch, bool patrol = false, bool inventory = false, bool newGame = false)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before starting verification.");
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
        SessionState.SetInt(PhaseKey, 0);
        SessionState.SetString(PreviousEnvironmentKey, Environment.GetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE") ?? "");
        string isolatedSave = Path.Combine(OutputDirectory, "VerificationSaves", Guid.NewGuid().ToString("N"), "journey-v1.json");
        SessionState.SetBool(PatrolSuiteKey, patrol);
        SessionState.SetBool(InventorySuiteKey, inventory);
        SessionState.SetBool(NewGameSuiteKey, newGame);
        if (newGame)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedSave));
            var advanced = new JourneySaveData { ledgerStage = 3, patrolStage = 3, coins = 5, healthPotions = 2,
                playerHealth = 2, sceneName = "VillageForest", spawnId = "from-guild", hasPosition = true, playerX = 0, playerY = 2.8f };
            File.WriteAllText(isolatedSave, JsonUtility.ToJson(advanced, true));
        }
        else if (inventory)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedSave));
            File.WriteAllText(isolatedSave, "{\"formatVersion\":2,\"ledgerStage\":3,\"patrolStage\":3,\"coins\":25,\"playerHealth\":5,\"sceneName\":\"GuildHub\",\"spawnId\":\"start\",\"hasPosition\":true,\"playerX\":0,\"playerY\":0}");
        }
        else if (patrol)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedSave));
            File.WriteAllText(isolatedSave, "{\"formatVersion\":1,\"ledgerStage\":3,\"sceneName\":\"GuildHub\",\"spawnId\":\"start\",\"hasPosition\":true,\"playerX\":0,\"playerY\":0}");
        }
        Environment.SetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE", isolatedSave);
        SessionState.SetBool(RunningKey, true);
        SessionState.SetBool(BatchKey, batch);
        SessionState.SetBool(FailedKey, false);
        EditorApplication.isPlaying = true;
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (!SessionState.GetBool(RunningKey, false)) return;
        if (state == PlayModeStateChange.EnteredPlayMode)
        {
            Directory.CreateDirectory(OutputDirectory);
            report.Length = 0;
            bool reloading = SessionState.GetInt(PhaseKey, 0) == 1;
            bool patrol = SessionState.GetBool(PatrolSuiteKey, false);
            bool inventory = SessionState.GetBool(InventorySuiteKey, false);
            bool newGame = SessionState.GetBool(NewGameSuiteKey, false);
            if (reloading) report.Append(SessionState.GetString(ReportKey, ""));
            else
            {
                report.AppendLine(newGame ? "New Game reset Play Mode verification" :
                    inventory ? "Inventory and guild shop Play Mode verification" :
                    patrol ? "Forest Patrol combat Play Mode verification" : "Connected journey Play Mode verification");
                report.AppendLine("Unity: " + Application.unityVersion);
                report.AppendLine("Scenes: GuildHub and VillageForest");
                report.AppendLine("Interaction and combat use the same methods as the keyboard handlers; saves are isolated fixtures.");
            }
            sequence = newGame ? (reloading ? NewGameVerification.VerifyRestart() : NewGameVerification.Verify()) :
                inventory ? (reloading ? InventoryShopVerification.VerifyRestart() : InventoryShopVerification.Verify()) :
                patrol ? (reloading ? ForestPatrolVerification.VerifyRestart() : ForestPatrolVerification.Verify()) :
                (reloading ? VerifyRestart() : Verify());
            nextStep = EditorApplication.timeSinceStartup + 0.5;
            timeout = EditorApplication.timeSinceStartup + 120;
        }
        else if (state == PlayModeStateChange.EnteredEditMode)
        {
            if (SessionState.GetInt(PhaseKey, 0) == 1 && !SessionState.GetBool(FailedKey, false))
            {
                EditorApplication.delayCall += () =>
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
                    EditorApplication.isPlaying = true;
                };
                return;
            }
            SessionState.SetBool(RunningKey, false);
            string previous = SessionState.GetString(PreviousEnvironmentKey, "");
            Environment.SetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE", string.IsNullOrEmpty(previous) ? null : previous);
            EditorSceneManager.OpenScene("Assets/Scenes/GuildHub/GuildHub.unity");
            if (SessionState.GetBool(BatchKey, false))
                EditorApplication.Exit(SessionState.GetBool(FailedKey, false) ? 1 : 0);
        }
    }

    private static void Tick()
    {
        if (sequence == null || !EditorApplication.isPlaying) return;
        try
        {
            if (EditorApplication.timeSinceStartup > timeout) throw new TimeoutException("Play Mode verification timed out.");
            if (EditorApplication.timeSinceStartup < nextStep) return;
            if (sequence.MoveNext())
            {
                nextStep = EditorApplication.timeSinceStartup + Convert.ToDouble(sequence.Current);
                return;
            }
            if (SessionState.GetInt(PhaseKey, 0) == 0)
            {
                sequence = null;
                SessionState.SetInt(PhaseKey, 1);
                SessionState.SetString(ReportKey, report.ToString());
                EditorApplication.isPlaying = false;
            }
            else Finish(null);
        }
        catch (Exception error) { Finish(error); }
    }

    internal static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
        report.AppendLine("PASS: " + description);
    }

    private static void Finish(Exception error)
    {
        sequence = null;
        SessionState.SetBool(FailedKey, error != null);
        SessionState.SetInt(PhaseKey, 2);
        report.AppendLine(error == null ? "RESULT: PASSED" : "RESULT: FAILED\n" + error);
        Directory.CreateDirectory(OutputDirectory);
        string reportName = SessionState.GetBool(NewGameSuiteKey, false) ? "NewGame-playmode-report.txt" :
            SessionState.GetBool(InventorySuiteKey, false) ? "InventoryShop-playmode-report.txt" :
            SessionState.GetBool(PatrolSuiteKey, false) ? "ForestPatrol-playmode-report.txt" : "ConnectedAreas-playmode-report.txt";
        File.WriteAllText(Path.Combine(OutputDirectory, reportName), report.ToString());
        if (error != null) Debug.LogError(error);
        else Debug.Log("Play Mode verification PASSED. See Validation/" + reportName);
        EditorApplication.isPlaying = false;
    }

    internal static void Place(Rigidbody2D body, Vector2 position)
    {
        body.velocity = Vector2.zero;
        body.position = position;
        body.transform.position = position;
        Physics2D.SyncTransforms();
    }

    internal static void Capture(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(OutputDirectory, name + ".png"));
    }

    internal static void CheckHUD(GuildLedgerQuest quest)
    {
        var hud = UnityEngine.Object.FindObjectOfType<GuildQuestHUD>();
        var objective = hud != null ? hud.transform.Find("Guild Quest HUD/Objective/Objective text") : null;
        Check(objective != null && objective.GetComponent<Text>().text == JourneySession.Current.Objective,
            "Visible objective matches " + JourneySession.Current.LedgerStage + " in " + SceneManager.GetActiveScene().name);
    }

    private static IEnumerator Verify()
    {
        Check(Application.unityVersion == "2019.4.41f2", "Runs in the requested Unity 2019.4.41f2 editor");
        var quest = UnityEngine.Object.FindObjectOfType<GuildLedgerQuest>();
        var player = UnityEngine.Object.FindObjectOfType<PlayerMovement>();
        var ledger = GameObject.Find("GoldLedger");
        Check(quest != null && player != null && ledger != null, "Quest, player and gold ledger load from the existing Guild Hub scene");
        var body = player.GetComponent<Rigidbody2D>();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.NotStarted, "A fresh session starts before quest acceptance");
        CheckHUD(quest);
        Capture("01-before-quest");
        yield return 0.3;
        player.enabled = false;

        string[] obstacles = { "ReceptionistDesk", "WallTop", "WallBottom", "WallLeft", "WallRight" };
        foreach (string obstacle in obstacles)
        {
            var collider = GameObject.Find(obstacle).GetComponent<BoxCollider2D>();
            Check(collider != null && collider.enabled && !collider.isTrigger, obstacle + " has an enabled solid collider");
        }
        Check(player.GetComponent<BoxCollider2D>().enabled && body.gravityScale == 0,
            "Player has an enabled collider and top-down gravity settings");

        Place(body, new Vector2(0, 0));
        body.velocity = new Vector2(0, 4);
        yield return 0.7;
        Check(body.position.y > 0.6f && body.position.y < 0.78f, "Player cannot walk through the desk (y=" + body.position.y.ToString("F3") + ")");
        Place(body, new Vector2(4, 2.5f));
        body.velocity = new Vector2(0, 4);
        yield return 0.7;
        Check(body.position.y > 3.2f && body.position.y < 3.4f, "Top wall blocks movement");
        Place(body, new Vector2(4, -2.5f));
        body.velocity = new Vector2(0, -4);
        yield return 0.7;
        Check(body.position.y < -3.2f && body.position.y > -3.4f, "Bottom wall blocks movement");
        Place(body, new Vector2(-5.5f, 0));
        body.velocity = new Vector2(-4, 0);
        yield return 0.7;
        Check(body.position.x < -6.3f && body.position.x > -6.5f, "Left wall blocks movement");
        Place(body, new Vector2(5.5f, 0));
        body.velocity = new Vector2(4, 0);
        yield return 0.7;
        Check(body.position.x > 6.3f && body.position.x < 6.5f, "Right wall blocks movement");

        Place(body, new Vector2(4, -2));
        quest.Interact();
        Check(ledger.activeSelf && quest.Stage == GuildLedgerQuest.QuestStage.NotStarted,
            "Ledger cannot be taken before accepting the quest");
        Place(body, Vector2.zero);
        quest.Interact();
        Check(!quest.DialogueOpen, "Talking is limited to receptionist range");

        Place(body, new Vector2(0, 0.7f));
        player.enabled = true;
        body.velocity = Vector2.up;
        quest.Interact();
        Check(quest.DialogueOpen && !player.enabled && body.velocity == Vector2.zero,
            "Receptionist can be reached across the solid desk; dialogue stops movement");
        quest.CloseDialogue();
        Check(player.enabled && quest.Stage == GuildLedgerQuest.QuestStage.NotStarted,
            "Closing the offer restores movement without accepting");
        quest.Interact();
        quest.Interact();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.FindLedger && !quest.DialogueOpen && player.enabled,
            "Accepting the offer starts the search and restores movement");
        yield return 0.2;
        CheckHUD(quest);
        Capture("02-find-ledger");
        yield return 0.3;

        CheckSavedStage(GuildLedgerQuest.QuestStage.FindLedger);
        var travel = CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        Check(JourneySession.Current.LedgerStage == GuildLedgerQuest.QuestStage.FindLedger, "Accepted quest persists into the forest");
        CheckHUD(null);
        Capture("05-village-forest");
        yield return 0.3;
        var physics = VerifyForestPhysics();
        while (physics.MoveNext()) yield return physics.Current;
        travel = CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        quest = UnityEngine.Object.FindObjectOfType<GuildLedgerQuest>();
        player = JourneySession.Current.Player;
        body = player.GetComponent<Rigidbody2D>();
        ledger = GameObject.Find("GoldLedger");
        Check(ledger != null && ledger.activeSelf && quest.Stage == GuildLedgerQuest.QuestStage.FindLedger,
            "Returning to the guild restores the active search and uncollected ledger");
        Place(body, new Vector2(0, 0.7f));

        quest.Interact();
        Check(quest.DialogueOpen && quest.Stage == GuildLedgerQuest.QuestStage.FindLedger,
            "Receptionist gives a reminder while the ledger is missing");
        quest.CloseDialogue();
        Place(body, Vector2.zero);
        quest.Interact();
        Check(ledger.activeSelf && quest.Stage == GuildLedgerQuest.QuestStage.FindLedger,
            "The ledger cannot be collected remotely");
        Place(body, new Vector2(4, -2));
        quest.Interact();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.ReturnLedger && !ledger.activeSelf,
            "Picking up the ledger hides it and changes the objective to return");
        yield return 0.2;
        CheckHUD(quest);
        Capture("03-return-ledger");
        yield return 0.3;
        CheckSavedStage(GuildLedgerQuest.QuestStage.ReturnLedger);
        travel = CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        Check(JourneySession.Current.LedgerStage == GuildLedgerQuest.QuestStage.ReturnLedger, "The carried ledger persists into the forest");
        travel = CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        quest = UnityEngine.Object.FindObjectOfType<GuildLedgerQuest>();
        player = JourneySession.Current.Player;
        body = player.GetComponent<Rigidbody2D>();
        Check(GameObject.Find("GoldLedger") == null, "Collected ledger stays hidden after an area round trip");
        Place(body, new Vector2(4, -2));
        quest.Interact();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.ReturnLedger && !quest.DialogueOpen,
            "The quest cannot be completed away from the receptionist");

        Place(body, new Vector2(0, 0.7f));
        quest.Interact();
        Check(quest.DialogueOpen && quest.Stage == GuildLedgerQuest.QuestStage.ReturnLedger,
            "Receptionist recognizes the carried ledger");
        quest.CloseDialogue();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.ReturnLedger,
            "Closing the return dialogue keeps the ledger until hand-in");
        quest.Interact();
        quest.Interact();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.Complete && quest.DialogueOpen && GameObject.Find("GoldLedger") == null,
            "Handing in the ledger completes the quest exactly once");
        yield return 0.2;
        CheckHUD(quest);
        Capture("04-quest-complete");
        yield return 0.3;
        quest.Interact();
        Check(!quest.DialogueOpen && player.enabled, "Closing the completion dialogue restores movement");
        quest.Interact();
        quest.CloseDialogue();
        Check(quest.Stage == GuildLedgerQuest.QuestStage.Complete && !quest.DialogueOpen && GameObject.Find("GoldLedger") == null,
            "Repeated conversations preserve completion and do not respawn the ledger");
        quest.enabled = false;
        quest.enabled = true;
        Check(player.enabled, "Disabling and re-enabling the controller leaves movement usable");
        CheckSavedStage(GuildLedgerQuest.QuestStage.Complete);
        VerifySaveFormat();
        travel = CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        Check(JourneySession.Current.SaveProgress(), "Explicit save succeeds in Village Forest");
        CheckSavedStage(GuildLedgerQuest.QuestStage.Complete);
        report.AppendLine("Restarting Play Mode to verify disk persistence with a new runtime session.");
        yield return 0.2;
    }

    private static void CheckSavedStage(GuildLedgerQuest.QuestStage expected)
    {
        JourneySaveData saved;
        string message;
        Check(JourneySaveStore.TryLoad(JourneySession.Current.SavePath, out saved, out message) && saved.ledgerStage == (int)expected,
            "Disk save records quest stage " + expected);
    }

    internal static IEnumerator CrossPortal(string destination)
    {
        var session = JourneySession.Current;
        var portal = UnityEngine.Object.FindObjectOfType<AreaPortal>();
        Check(portal != null && portal.targetScene == destination, "Area entrance targets " + destination);
        var body = session.Player.GetComponent<Rigidbody2D>();
        Place(body, Vector2.zero);
        Check(!portal.TryTravel(), "Entrance rejects interaction from outside its range");
        Vector2 offset = destination == "VillageForest" ? Vector2.up * 0.9f : Vector2.down * 0.85f;
        Place(body, (Vector2)portal.transform.position + offset);
        Check(portal.TryTravel(), "Entrance starts travel to " + destination);
        Check(!portal.TryTravel(), "Repeated interaction cannot start a second scene load");
        while (session.IsTravelling || SceneManager.GetActiveScene().name != destination) yield return 0.1;
        yield return 0.2;
        var area = UnityEngine.Object.FindObjectOfType<JourneyArea>();
        var arrival = area.FindSpawn(destination == "VillageForest" ? "from-guild" : "from-forest");
        Check(Vector2.Distance(session.Player.transform.position, arrival.transform.position) < 0.05f,
            "Travel arrives at the correct safe entrance in " + destination);
        Check(session.Player.enabled && session.Player.GetComponent<Rigidbody2D>().velocity == Vector2.zero,
            "Movement is restored with zero arrival velocity");
        Check(UnityEngine.Object.FindObjectsOfType<PlayerMovement>().Length == 1 &&
            UnityEngine.Object.FindObjectsOfType<JourneySession>().Length == 1 &&
            UnityEngine.Object.FindObjectsOfType<Canvas>().Length == 1,
            "Scene travel leaves one player, one journey session and one HUD");
    }

    private static IEnumerator VerifyForestPhysics()
    {
        var player = JourneySession.Current.Player;
        var body = player.GetComponent<Rigidbody2D>();
        player.enabled = false;
        Place(body, new Vector2(1, -1));
        body.velocity = Vector2.right * 4;
        yield return 0.7;
        Check(body.position.x > 1.8f && body.position.x < 2.1f, "Forest rock blocks the player");
        Place(body, new Vector2(-2, -2));
        body.velocity = Vector2.left * 4;
        yield return 0.7;
        Check(body.position.x > -3.1f && body.position.x < -2.8f, "Forest pond blocks the player");
        Place(body, new Vector2(-1, 1));
        body.velocity = Vector2.left * 4;
        yield return 0.7;
        Check(body.position.x > -2.4f && body.position.x < -2.1f, "Forest tree trunk blocks the player");
        Place(body, new Vector2(0, -3.8f));
        body.velocity = Vector2.down * 4;
        yield return 0.7;
        Check(body.position.y > -4.4f && body.position.y < -4.2f, "Forest boundary keeps the player in the area");
        Place(body, new Vector2(0, 0));
        body.velocity = Vector2.up * 4;
        yield return 0.5;
        Check(body.position.y > 1.5f, "Forest path remains open for exploration");
        body.velocity = Vector2.zero;
        player.enabled = true;
    }

    private static void VerifySaveFormat()
    {
        string path = Path.Combine(Path.GetDirectoryName(JourneySession.Current.SavePath), "format-probe.json");
        string message;
        JourneySaveData loaded;
        var saved = new JourneySaveData { ledgerStage = 1 };
        Check(JourneySaveStore.TrySave(path, saved, out message), "Save format writes a new file");
        saved.ledgerStage = 2;
        Check(JourneySaveStore.TrySave(path, saved, out message) && File.Exists(path + ".bak"),
            "Replacing a save retains a backup of the preceding save");
        File.WriteAllText(path, "invalid-json");
        Check(JourneySaveStore.TryLoad(path, out loaded, out message) && loaded.ledgerStage == 1,
            "A damaged primary save recovers the valid backup");
        File.WriteAllText(path + ".bak", "{}");
        Check(!JourneySaveStore.TryLoad(path, out loaded, out message), "Unreadable saves are handled without an exception");
        Check(!JourneySaveStore.IsValid(new JourneySaveData { ledgerStage = 99 }) &&
            !JourneySaveStore.IsValid(new JourneySaveData { sceneName = "UnknownArea" }) &&
            !JourneySaveStore.IsValid(new JourneySaveData { formatVersion = 99 }),
            "Unknown quest states, scenes and save versions are rejected");
        string rapidPath = Path.Combine(Path.GetDirectoryName(path), "rapid-save.json");
        var rapidSave = new JourneySaveData { ledgerStage = 3 };
        for (int i = 0; i < 32; i++)
        {
            rapidSave.sceneName = i % 2 == 0 ? "GuildHub" : "VillageForest";
            if (!JourneySaveStore.TrySave(rapidPath, rapidSave, out message))
                throw new InvalidOperationException("Rapid save " + i + " failed: " + message + "; " + JsonUtility.ToJson(rapidSave));
        }
        Check(JourneySaveStore.TryLoad(rapidPath, out loaded, out message) && loaded.sceneName == "VillageForest",
            "Rapid consecutive saves remain readable across area changes");
        using (var locked = new FileStream(rapidPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        using (var release = new System.Threading.Timer(_ => locked.Dispose(), null, 35, System.Threading.Timeout.Infinite))
        {
            Check(JourneySaveStore.TryLoad(rapidPath, out loaded, out message) && loaded.sceneName == "VillageForest",
                "Loading retries a briefly locked save instead of losing progress");
        }
        rapidSave.playerHealth = 4;
        using (var locked = new FileStream(rapidPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        using (var release = new System.Threading.Timer(_ => locked.Dispose(), null, 35, System.Threading.Timeout.Infinite))
        {
            Check(JourneySaveStore.TrySave(rapidPath, rapidSave, out message), "Saving retries a briefly locked file");
        }
        Check(JourneySaveStore.TryLoad(rapidPath, out loaded, out message) && loaded.playerHealth == 4,
            "Retried saves contain the latest player state");
    }

    private static IEnumerator VerifyRestart()
    {
        while (JourneySession.Current == null || JourneySession.Current.IsTravelling ||
            SceneManager.GetActiveScene().name != "VillageForest") yield return 0.1;
        yield return 0.3;
        var session = JourneySession.Current;
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete,
            "A fresh Play Mode session reloads completed quest progress from disk");
        Check(SceneManager.GetActiveScene().name == "VillageForest", "Startup resumes the saved area even when Guild Hub was opened first");
        CheckHUD(null);
        var travel = CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && GameObject.Find("GoldLedger") == null,
            "Completed quest and hidden ledger survive restart and return travel");
        var body = session.Player.GetComponent<Rigidbody2D>();
        Place(body, new Vector2(3, 0));
        Check(session.SaveProgress(), "Manual save records the current player position");
        Place(body, new Vector2(4, 0));
        Check(session.LoadProgress(), "Manual load succeeds in the current area");
        yield return 0.2;
        Check(Vector2.Distance(session.Player.transform.position, new Vector2(3, 0)) < 0.05f,
            "Manual load restores the saved player position");
        var unsafeSave = new JourneySaveData { ledgerStage = 3, sceneName = "GuildHub", spawnId = "from-forest",
            hasPosition = true, playerX = 0, playerY = 1.5f };
        string message;
        Check(JourneySaveStore.TrySave(session.SavePath, unsafeSave, out message) && session.LoadProgress(),
            "A save inside an obstacle can be loaded safely");
        yield return 0.2;
        Check(Vector2.Distance(session.Player.transform.position, new Vector2(0, -2.4f)) < 0.05f,
            "Blocked saved positions fall back to a clear arrival point");
        var forestSave = new JourneySaveData { ledgerStage = 3, sceneName = "VillageForest", spawnId = "from-guild",
            hasPosition = true, playerX = 0, playerY = 2.8f };
        bool written = JourneySaveStore.TrySave(session.SavePath, forestSave, out message);
        Check(written, "Different-area save writes successfully: " + message + (written ? "" : "; " + JsonUtility.ToJson(forestSave)));
        Check(session.LoadProgress(),
            "Manual load can resume a different saved area");
        while (session.IsTravelling || SceneManager.GetActiveScene().name != "VillageForest") yield return 0.1;
        yield return 0.2;
        CheckHUD(null);
        Capture("06-restored-forest-journey");
        yield return 0.3;
        travel = CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        Check(UnityEngine.Object.FindObjectsOfType<AudioListener>().Length == 1 &&
            UnityEngine.Object.FindObjectsOfType<Camera>().Length == 1, "Repeated travel leaves one camera and one audio listener");
    }
}
