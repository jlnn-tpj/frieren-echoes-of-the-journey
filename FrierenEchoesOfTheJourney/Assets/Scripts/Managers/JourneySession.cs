using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

/// <summary>Survives scene changes; the disk save restores progress after a new app session.</summary>
public sealed class JourneySession : MonoBehaviour
{
    public static JourneySession Current { get; private set; }
    public GuildLedgerQuest.QuestStage LedgerStage { get { return (GuildLedgerQuest.QuestStage)data.ledgerStage; } }
    public ForestPatrolQuest.Stage PatrolStage { get { return (ForestPatrolQuest.Stage)data.patrolStage; } }
    public int Coins { get { return data.coins; } }
    public int Health { get { return data.playerHealth; } }
    public int HealthPotions { get { return data.healthPotions; } }
    public bool InventoryOpen { get; private set; }
    public bool ShopOpen { get; private set; }
    public bool NewGameConfirmationOpen { get; private set; }
    public bool IsMenuOpen { get { return InventoryOpen || ShopOpen || NewGameConfirmationOpen; } }
    public string NewGameMessage { get; private set; }
    public string InventoryMessage { get; private set; }
    public string ShopMessage { get; private set; }
    public string AreaName { get { return SceneManager.GetActiveScene().name == "VillageForest" ? "VILLAGE FOREST" : "GUILD HUB"; } }
    public string Objective { get { return LedgerStage == GuildLedgerQuest.QuestStage.Complete
        ? ForestPatrolQuest.ObjectiveFor(PatrolStage) : GuildLedgerQuest.ObjectiveFor(LedgerStage); } }
    public string Status { get; private set; }
    public string SavePath { get; private set; }
    public bool IsTravelling { get; private set; }
    public bool IsRespawning { get; private set; }
    public PlayerMovement Player { get { return area != null ? area.player : null; } }

    private JourneySaveData data;
    private JourneyArea area;
    private AreaPortal[] portals = new AreaPortal[0];
    private bool firstScene = true;
    private bool loadedSave;
    private bool useSavedPosition;
    private string pendingScene;
    private string pendingSpawn;
    private string pendingArrivalStatus;
    private PlayerMovement menuPlayer;
    private bool menuMovementWasEnabled;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { Current = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (Current == null) new GameObject("Journey Session").AddComponent<JourneySession>();
    }

    private void Awake()
    {
        if (Current != null && Current != this) { Destroy(gameObject); return; }
        Current = this;
        DontDestroyOnLoad(gameObject);
        if (FindObjectOfType<EventSystem>() == null)
        {
            var input = new GameObject("Journey UI input", typeof(EventSystem), typeof(StandaloneInputModule));
            input.transform.SetParent(transform, false);
        }
        SavePath = Path.Combine(Application.persistentDataPath, "journey-v1.json");
#if UNITY_EDITOR
        // Verification uses its own file and never reads or writes the player's real save.
        string verificationPath = Environment.GetEnvironmentVariable("FRIEREN_VERIFICATION_SAVE");
        if (!string.IsNullOrEmpty(verificationPath)) SavePath = verificationPath;
#endif
        string message;
        loadedSave = JourneySaveStore.TryLoad(SavePath, out data, out message);
        if (!loadedSave) data = new JourneySaveData();
        Status = message;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (firstScene)
        {
            firstScene = false;
            if (loadedSave && scene.name != data.sceneName)
            {
                StartCoroutine(ResumeNextFrame());
                return;
            }
            if (!loadedSave)
            {
                data.sceneName = scene.name;
                data.spawnId = scene.name == "VillageForest" ? "from-guild" : "start";
            }
            ApplyArea(data.spawnId, loadedSave && data.hasPosition);
            return;
        }
        bool arrived = pendingScene == scene.name;
        if (arrived)
        {
            data.sceneName = scene.name;
            data.spawnId = pendingSpawn;
            ApplyArea(pendingSpawn, useSavedPosition && data.hasPosition);
            pendingScene = null;
            IsTravelling = false;
            string arrivalStatus = pendingArrivalStatus ?? "Arrived in " + (scene.name == "VillageForest" ? "Village Forest." : "the Guild Hub.");
            pendingArrivalStatus = null;
            SaveProgress(arrivalStatus);
        }
    }

    private IEnumerator ResumeNextFrame()
    {
        var startingPlayer = FindObjectOfType<PlayerMovement>();
        if (startingPlayer != null)
        {
            startingPlayer.enabled = false;
            startingPlayer.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
        }
        yield return null;
        BeginLoad(data.sceneName, data.spawnId, true);
    }

    private void ApplyArea(string spawnId, bool restorePosition)
    {
        area = FindObjectOfType<JourneyArea>();
        portals = FindObjectsOfType<AreaPortal>();
        if (area == null || area.player == null)
        {
            Status = "This area has no player or arrival point.";
            Debug.LogError(Status);
            return;
        }
        var point = area.FindSpawn(spawnId);
        if (point == null) { Debug.LogError("The area is missing its default arrival point."); return; }
        var quest = FindObjectOfType<GuildLedgerQuest>();
        if (quest != null) { quest.CloseDialogue(); quest.RefreshFromProgress(); }
        if (area.patrolSlime != null) area.patrolSlime.RefreshFromProgress();
        Vector2 position = restorePosition ? new Vector2(data.playerX, data.playerY) : (Vector2)point.transform.position;
        PlacePlayer(position);
        if (restorePosition && !PositionIsSafe()) PlacePlayer(point.transform.position);
        area.player.enabled = true;
        var combat = area.player.GetComponent<PlayerCombat>();
        if (combat != null) combat.RestoreAfterArrival();
    }

    private void PlacePlayer(Vector2 position)
    {
        var body = Player.GetComponent<Rigidbody2D>();
        body.velocity = Vector2.zero;
        body.position = position;
        Player.transform.position = position;
        Physics2D.SyncTransforms();
    }

    private bool PositionIsSafe()
    {
        Vector2 position = Player.transform.position;
        bool forest = SceneManager.GetActiveScene().name == "VillageForest";
        if (Mathf.Abs(position.x) > (forest ? 8.4f : 6.4f) || Mathf.Abs(position.y) > (forest ? 4.3f : 3.3f)) return false;
        var collider = Player.GetComponent<BoxCollider2D>();
        foreach (var other in Physics2D.OverlapBoxAll(collider.bounds.center, collider.bounds.size * 0.95f, 0))
            if (other != collider && !other.isTrigger && other.enabled) return false;
        return true;
    }

    public string PortalPrompt
    {
        get
        {
            if (IsTravelling) return "Travelling...";
            foreach (var portal in portals)
                if (portal != null && portal.IsInRange(Player)) return "[E] " + portal.destinationLabel;
            return null;
        }
    }

    public bool TravelTo(string sceneName, string spawnId)
    {
        if (IsTravelling || IsRespawning || IsMenuOpen || sceneName == SceneManager.GetActiveScene().name ||
            (sceneName != "GuildHub" && sceneName != "VillageForest") || !Application.CanStreamedLevelBeLoaded(sceneName)) return false;
        BeginLoad(sceneName, spawnId, false);
        return true;
    }

    private void BeginLoad(string sceneName, string spawnId, bool restorePosition, string arrivalStatus = null)
    {
        IsTravelling = true;
        pendingScene = sceneName;
        pendingSpawn = spawnId;
        useSavedPosition = restorePosition;
        pendingArrivalStatus = arrivalStatus;
        if (Player != null)
        {
            Player.enabled = false;
            Player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
        }
        SceneManager.LoadSceneAsync(sceneName);
    }

    public void AdvanceLedgerStage(GuildLedgerQuest.QuestStage stage)
    {
        if ((int)stage != data.ledgerStage + 1) return;
        data.ledgerStage = (int)stage;
        SaveProgress("Quest progress saved.");
    }

    public bool AcceptPatrol()
    {
        if (LedgerStage != GuildLedgerQuest.QuestStage.Complete || PatrolStage != ForestPatrolQuest.Stage.NotStarted ||
            SceneManager.GetActiveScene().name != "GuildHub" || IsTravelling || IsRespawning || IsMenuOpen) return false;
        data.patrolStage = (int)ForestPatrolQuest.Stage.HuntSlime;
        SaveProgress("Forest Patrol accepted and saved.");
        return true;
    }

    public bool RecordPatrolVictory()
    {
        if (PatrolStage != ForestPatrolQuest.Stage.HuntSlime || SceneManager.GetActiveScene().name != "VillageForest" ||
            IsTravelling || IsRespawning || IsMenuOpen || Health <= 0) return false;
        data.patrolStage = (int)ForestPatrolQuest.Stage.ReturnToGuild;
        SaveProgress("Slime defeated. Return to the guild.");
        return true;
    }

    public bool ClaimPatrolReward()
    {
        if (PatrolStage != ForestPatrolQuest.Stage.ReturnToGuild || SceneManager.GetActiveScene().name != "GuildHub" ||
            IsTravelling || IsRespawning || IsMenuOpen) return false;
        data.patrolStage = (int)ForestPatrolQuest.Stage.Complete;
        data.coins += ForestPatrolQuest.RewardCoins;
        SaveProgress("Forest Patrol complete. +25 coins saved.");
        return true;
    }

    public void ApplyPlayerDamage(int amount)
    {
        if (amount <= 0 || IsTravelling || IsRespawning || IsMenuOpen || Health <= 0) return;
        data.playerHealth = Mathf.Max(0, Health - amount);
        if (Health == 0) StartCoroutine(RespawnAtEntrance());
        else SaveProgress("You took a hit. Keep moving!");
    }

    private IEnumerator RespawnAtEntrance()
    {
        IsRespawning = true;
        Player.enabled = false;
        Player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
        Status = "Defeated. Returning to the entrance...";
        yield return new WaitForSeconds(0.9f);
        data.playerHealth = PlayerCombat.MaximumHealth;
        if (area.patrolSlime != null) area.patrolSlime.RefreshFromProgress();
        PlacePlayer(area.FindSpawn(area.defaultSpawnId).transform.position);
        Player.enabled = true;
        Player.GetComponent<PlayerCombat>().RestoreAfterArrival();
        IsRespawning = false;
        SaveProgress("Recovered at the entrance. Quest progress kept.");
    }

    public bool SaveProgress(string successMessage = "Journey saved.")
    {
        if (IsTravelling || IsRespawning || Player == null) return false;
        data.sceneName = SceneManager.GetActiveScene().name;
        data.hasPosition = true;
        data.playerX = Player.transform.position.x;
        data.playerY = Player.transform.position.y;
        string message;
        bool saved = JourneySaveStore.TrySave(SavePath, data, out message);
        Status = saved ? successMessage : message;
        return saved;
    }

    public bool ToggleInventory()
    {
        if (InventoryOpen) { CloseMenus(); return true; }
        var quest = FindObjectOfType<GuildLedgerQuest>();
        if (ShopOpen || NewGameConfirmationOpen || IsTravelling || IsRespawning || Player == null || !Player.enabled ||
            (quest != null && quest.DialogueOpen)) return false;
        InventoryOpen = true;
        InventoryMessage = "Q: use a health potion. Full health keeps the potion.";
        LockPlayerForMenu();
        return true;
    }

    public bool OpenShop()
    {
        var quest = FindObjectOfType<GuildLedgerQuest>();
        if (IsMenuOpen || IsTravelling || IsRespawning || Player == null || quest == null ||
            !quest.IsPlayerNearReceptionist || SceneManager.GetActiveScene().name != "GuildHub") return false;
        quest.CloseDialogue();
        if (!Player.enabled) return false;
        ShopOpen = true;
        ShopMessage = "Health potion: 10 coins. Restores up to 3 HP.";
        LockPlayerForMenu();
        return true;
    }

    private void LockPlayerForMenu()
    {
        menuPlayer = Player;
        menuMovementWasEnabled = Player.enabled;
        Player.enabled = false;
        Player.GetComponent<Rigidbody2D>().velocity = Vector2.zero;
    }

    public void CloseMenus()
    {
        InventoryOpen = ShopOpen = NewGameConfirmationOpen = false;
        if (menuPlayer != null)
        {
            menuPlayer.enabled = menuMovementWasEnabled;
            var body = menuPlayer.GetComponent<Rigidbody2D>();
            if (body != null) body.velocity = Vector2.zero;
        }
        menuPlayer = null;
    }

    public bool RequestNewGame()
    {
        if (NewGameConfirmationOpen || IsTravelling || IsRespawning || Player == null) return false;
        CloseMenus();
        var quest = FindObjectOfType<GuildLedgerQuest>();
        if (quest != null) quest.CloseDialogue();
        if (!Player.enabled) return false;
        NewGameConfirmationOpen = true;
        NewGameMessage = "Your current journey stays unchanged until you confirm.";
        LockPlayerForMenu();
        return true;
    }

    public void CancelNewGame()
    {
        if (!NewGameConfirmationOpen) return;
        CloseMenus();
        Status = "New game cancelled. Current journey kept.";
    }

    public bool ConfirmNewGame()
    {
        if (!NewGameConfirmationOpen || IsTravelling || IsRespawning || Player == null) return false;
        if (!Application.CanStreamedLevelBeLoaded("GuildHub"))
        {
            NewGameMessage = "The Guild Hub could not be loaded. Current progress is unchanged.";
            return false;
        }
        var previous = JsonUtility.FromJson<JourneySaveData>(JsonUtility.ToJson(data));
        previous.sceneName = SceneManager.GetActiveScene().name;
        previous.hasPosition = true;
        previous.playerX = Player.transform.position.x;
        previous.playerY = Player.transform.position.y;
        JourneySaveData fresh;
        string message;
        if (!JourneySaveStore.TryBeginNewGame(SavePath, previous, out fresh, out message))
        {
            NewGameMessage = Status = message;
            return false;
        }
        CloseMenus();
        data = fresh;
        loadedSave = true;
        InventoryMessage = ShopMessage = NewGameMessage = "";
        BeginLoad("GuildHub", "start", false, "New game started. Progress saved.");
        return true;
    }

    public bool BuyHealthPotion()
    {
        var quest = FindObjectOfType<GuildLedgerQuest>();
        if (!ShopOpen || IsTravelling || IsRespawning || quest == null || !quest.IsPlayerNearReceptionist ||
            SceneManager.GetActiveScene().name != "GuildHub") return false;
        if (HealthPotions >= GuildItems.MaximumHealthPotions)
        {
            ShopMessage = "Your potion bag is full (99 maximum).";
            return false;
        }
        if (Coins < GuildItems.HealthPotionPrice)
        {
            ShopMessage = "Not enough coins. A health potion costs 10 coins.";
            return false;
        }
        data.coins -= GuildItems.HealthPotionPrice;
        data.healthPotions++;
        ShopMessage = "Bought one health potion for 10 coins.";
        SaveProgress("Potion purchase saved.");
        return true;
    }

    public bool UseHealthPotion()
    {
        var quest = FindObjectOfType<GuildLedgerQuest>();
        if (IsTravelling || IsRespawning || ShopOpen || Player == null || Health <= 0 ||
            (!Player.enabled && !InventoryOpen) || (quest != null && quest.DialogueOpen)) return false;
        if (HealthPotions == 0)
        {
            InventoryMessage = Status = "No health potions. Visit the guild shop.";
            return false;
        }
        if (Health >= PlayerCombat.MaximumHealth)
        {
            InventoryMessage = Status = "Health is already full. Potion kept.";
            return false;
        }
        int before = Health;
        data.playerHealth = Mathf.Min(PlayerCombat.MaximumHealth, Health + GuildItems.HealthPotionHealing);
        data.healthPotions--;
        InventoryMessage = "Restored " + (Health - before) + " HP. One potion used.";
        SaveProgress("Health and potion count saved.");
        return true;
    }

    public bool LoadProgress()
    {
        if (IsTravelling || IsRespawning || NewGameConfirmationOpen) return false;
        JourneySaveData saved;
        string message;
        if (!JourneySaveStore.TryLoad(SavePath, out saved, out message))
        {
            Status = "No readable save to load. Your current progress is unchanged.";
            return false;
        }
        CloseMenus();
        data = saved;
        Status = message;
        if (SceneManager.GetActiveScene().name == data.sceneName) ApplyArea(data.spawnId, data.hasPosition);
        else BeginLoad(data.sceneName, data.spawnId, true);
        return true;
    }

    private void Update()
    {
        if (NewGameConfirmationOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.N)) CancelNewGame();
            else if (Input.GetKeyDown(KeyCode.E)) ConfirmNewGame();
            return;
        }
        if (Input.GetKeyDown(KeyCode.N)) { RequestNewGame(); return; }
        if (Input.GetKeyDown(KeyCode.F5)) SaveProgress();
        else if (Input.GetKeyDown(KeyCode.F9)) LoadProgress();
        if (ShopOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.B)) CloseMenus();
            else if (Input.GetKeyDown(KeyCode.E)) BuyHealthPotion();
            return;
        }
        if (InventoryOpen)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.I)) CloseMenus();
            else if (Input.GetKeyDown(KeyCode.Q)) UseHealthPotion();
            return;
        }
        if (Input.GetKeyDown(KeyCode.I)) ToggleInventory();
        else if (Input.GetKeyDown(KeyCode.B)) OpenShop();
        else if (Input.GetKeyDown(KeyCode.Q)) UseHealthPotion();
    }

    private void OnApplicationPause(bool paused) { if (paused) SaveProgress(); }
    private void OnApplicationQuit() { SaveProgress(); }
    private void OnDestroy()
    {
        CloseMenus();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (Current == this) Current = null;
    }
}
