using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Inventory transactions and menu locks use a separate version-2 save fixture.</summary>
public static class InventoryShopVerification
{
    private static void Check(bool condition, string text) { GuildHubVerification.Check(condition, text); }
    private static void Place(Rigidbody2D body, Vector2 position) { GuildHubVerification.Place(body, position); }

    private static JourneySaveData ReadSave()
    {
        JourneySaveData saved;
        string message;
        Check(JourneySaveStore.TryLoad(JourneySession.Current.SavePath, out saved, out message), "Inventory save is readable");
        return saved;
    }

    private static void CheckSave(int potions, int coins, int health)
    {
        var saved = ReadSave();
        Check(saved.formatVersion == 3 && saved.healthPotions == potions && saved.coins == coins && saved.playerHealth == health &&
            saved.ledgerStage == 3 && saved.patrolStage == 3,
            "Disk save contains " + potions + " potions, " + coins + " coins, " + health + " HP and both completed quests");
    }

    private static void Restore(JourneySaveData saved)
    {
        var session = JourneySession.Current;
        string message;
        Check(JourneySaveStore.TrySave(session.SavePath, saved, out message) && session.LoadProgress(),
            "A saved inventory checkpoint loads successfully");
    }

    private static void CheckMenu(bool shop)
    {
        var hud = Object.FindObjectOfType<GuildQuestHUD>();
        var panel = hud.transform.Find("Guild Quest HUD/Journey items");
        var title = panel.Find("Items title").GetComponent<Text>();
        var details = panel.Find("Items details").GetComponent<Text>();
        var session = JourneySession.Current;
        Check(panel.gameObject.activeInHierarchy && title.text == (shop ? "GUILD POTION SHOP" : "INVENTORY"),
            "The visible " + (shop ? "shop" : "inventory") + " panel matches the open menu");
        Check(details.text.Contains(session.HealthPotions.ToString()) && details.text.Contains("Coins " + session.Coins),
            "The item panel displays current potion and coin totals");
    }

    public static IEnumerator Verify()
    {
        var session = JourneySession.Current;
        var player = session.Player;
        var body = player.GetComponent<Rigidbody2D>();
        var quest = Object.FindObjectOfType<GuildLedgerQuest>();
        Check(Application.unityVersion == "2019.4.41f2", "Inventory and shop run in Unity 2019.4.41f2");
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && session.PatrolStage == ForestPatrolQuest.Stage.Complete &&
            session.Coins == 25 && session.Health == 5 && session.HealthPotions == 0,
            "Version-2 saves retain quest rewards, coins and health while starting with zero potions");
        string migrationPath = Path.Combine(Path.GetDirectoryName(session.SavePath), "version-two-probe.json");
        File.WriteAllText(migrationPath, "{\"formatVersion\":2,\"ledgerStage\":3,\"patrolStage\":1,\"coins\":7,\"playerHealth\":2,\"sceneName\":\"VillageForest\",\"spawnId\":\"from-guild\",\"hasPosition\":true,\"playerX\":1.1,\"playerY\":-0.4}");
        JourneySaveData migrated;
        string migrationMessage;
        Check(JourneySaveStore.TryLoad(migrationPath, out migrated, out migrationMessage) && migrated.formatVersion == 3 &&
            migrated.ledgerStage == 3 && migrated.patrolStage == 1 && migrated.coins == 7 && migrated.playerHealth == 2 &&
            migrated.healthPotions == 0 && migrated.sceneName == "VillageForest" && Mathf.Abs(migrated.playerX - 1.1f) < 0.01f,
            "Migration preserves an injured player's older coins, active quest and forest position");
        Check(!session.BuyHealthPotion() && !session.OpenShop(), "Purchases and shop access are rejected away from the receptionist");
        body.velocity = Vector2.right;
        Check(session.ToggleInventory() && session.InventoryOpen && !player.enabled && body.velocity == Vector2.zero,
            "Opening inventory stops movement and clears player velocity");
        Check(!session.OpenShop() && !session.TravelTo("VillageForest", "from-guild"),
            "Inventory cannot overlap the shop or start scene travel");
        Check(!session.UseHealthPotion() && session.HealthPotions == 0 && session.Health == 5,
            "An empty bag cannot consume an item or alter health");
        yield return 0.2;
        CheckMenu(false);
        Check(session.ToggleInventory() && !session.InventoryOpen && player.enabled,
            "Toggling inventory closed restores movement");

        Place(body, new Vector2(0, 0.7f));
        quest.Interact();
        Check(quest.DialogueOpen && !session.ToggleInventory(), "Conversations block opening a second inventory menu");
        Check(session.OpenShop() && !quest.DialogueOpen && session.ShopOpen && !player.enabled,
            "The receptionist's shop can open from dialogue without changing quest progress");
        quest.Interact();
        Check(!quest.DialogueOpen && session.ShopOpen, "Shop purchase input cannot also open a quest conversation");
        Check(!session.ToggleInventory() && !session.UseHealthPotion(), "Shop mode prevents overlapping inventory or potion use");
        Check(session.BuyHealthPotion() && session.Coins == 15 && session.HealthPotions == 1,
            "One purchase spends exactly 10 coins and grants exactly one potion");
        CheckSave(1, 15, 5);
        Check(session.BuyHealthPotion() && session.Coins == 5 && session.HealthPotions == 2,
            "The 25-coin quest reward buys two potions and leaves five coins");
        Check(!session.BuyHealthPotion() && session.Coins == 5 && session.HealthPotions == 2 && session.ShopMessage.Contains("Not enough"),
            "Insufficient funds cannot overspend coins or add an item");
        CheckSave(2, 5, 5);
        yield return 0.2;
        CheckMenu(true);
        GuildHubVerification.Capture("11-guild-potion-shop");
        yield return 0.3;
        session.CloseMenus();
        Check(player.enabled && !session.ShopOpen && !session.BuyHealthPotion(),
            "Closing the shop restores movement and prevents further purchases");
        Check(!session.UseHealthPotion() && session.HealthPotions == 2 && session.Health == 5,
            "Using a potion at full health keeps the item");

        var purchased = ReadSave();
        var fullBag = JsonUtility.FromJson<JourneySaveData>(JsonUtility.ToJson(purchased));
        fullBag.healthPotions = GuildItems.MaximumHealthPotions;
        fullBag.coins = 25;
        Restore(fullBag);
        Check(session.OpenShop() && !session.BuyHealthPotion() && session.HealthPotions == 99 && session.Coins == 25,
            "A full potion bag rejects purchases without spending coins");
        session.CloseMenus();
        Restore(purchased);
        Check(!JourneySaveStore.IsValid(new JourneySaveData { healthPotions = -1 }) &&
            !JourneySaveStore.IsValid(new JourneySaveData { healthPotions = 100 }), "Invalid potion quantities are rejected by save validation");
        Check(session.HealthPotions == 2 && session.Coins == 5, "Loading restores potion and coin counts together");

        var wounded = ReadSave();
        wounded.playerHealth = 2;
        Restore(wounded);
        quest.Interact();
        Check(!session.UseHealthPotion() && session.Health == 2 && session.HealthPotions == 2,
            "Potion use during a conversation cannot heal or consume inventory");
        quest.CloseDialogue();
        Check(session.ToggleInventory(), "Inventory opens while the player is injured");
        Check(session.UseHealthPotion() && session.Health == 5 && session.HealthPotions == 1 && session.Coins == 5,
            "A potion restores three HP and consumes one item without spending more coins");
        Check(!session.UseHealthPotion() && session.HealthPotions == 1, "Repeated use at full health does not waste the remaining potion");
        yield return 0.2;
        CheckMenu(false);
        GuildHubVerification.Capture("12-potion-inventory");
        yield return 0.3;
        CheckSave(1, 5, 5);
        var ownedCheckpoint = ReadSave();
        Check(session.SaveProgress() && session.InventoryOpen, "Saving from inventory keeps the menu open and its item state intact");
        session.CloseMenus();
        var nearlyFull = JsonUtility.FromJson<JourneySaveData>(JsonUtility.ToJson(ownedCheckpoint));
        nearlyFull.playerHealth = 4;
        Restore(nearlyFull);
        Check(session.UseHealthPotion() && session.Health == 5 && session.HealthPotions == 0,
            "Potion healing is capped at maximum health");
        Check(!session.UseHealthPotion() && session.HealthPotions == 0 && session.Coins == 5,
            "An exhausted inventory cannot underflow or spend coins");
        CheckSave(0, 5, 5);
        Restore(ownedCheckpoint);

        var travel = GuildHubVerification.CrossPortal("VillageForest");
        while (travel.MoveNext()) yield return travel.Current;
        Check(session.HealthPotions == 1 && session.Coins == 5, "Purchased items and coins persist when entering the forest");
        Check(!session.OpenShop() && !session.BuyHealthPotion(), "The guild shop cannot be opened or used remotely in the forest");
        var safeForest = ReadSave();
        var activeFight = JsonUtility.FromJson<JourneySaveData>(JsonUtility.ToJson(safeForest));
        activeFight.patrolStage = 1;
        activeFight.playerX = 3.7f;
        activeFight.playerY = 0.3f;
        Restore(activeFight);
        var slime = Object.FindObjectOfType<JourneyArea>().patrolSlime;
        while (!slime.IsWindingUp) yield return 0.05;
        Check(session.ToggleInventory(), "Inventory can open during an incoming slime attack");
        yield return 0.7;
        Check(!slime.IsWindingUp && session.Health == 5 && slime.GetComponent<Rigidbody2D>().velocity == Vector2.zero,
            "Inventory cancels the incoming attack and stops the enemy without damaging the player");
        Check(!slime.ReceiveHit(1, session.Player.transform.position) && slime.Health == 3,
            "Paused enemies cannot be damaged while inventory is open");
        Restore(safeForest);
        player = session.Player;
        body = player.GetComponent<Rigidbody2D>();
        var combat = player.GetComponent<PlayerCombat>();
        Place(body, new Vector2(0, 3.4f));
        Check(session.ToggleInventory(), "Inventory also opens in Village Forest");
        Check(!combat.TryAttack() && !combat.TakeDamage(1) && !Object.FindObjectOfType<AreaPortal>().TryTravel(),
            "Inventory blocks combat damage, attacks and nearby entrance interaction");
        session.CloseMenus();
        Check(player.enabled, "Leaving the forest inventory restores player movement");
        yield return 0.2;
        Check(combat.TryAttack(), "Normal combat actions resume after inventory closes");
        Check(session.SaveProgress(), "Forest inventory state saves successfully");
        var forestCheckpoint = ReadSave();
        forestCheckpoint.playerHealth = 2;
        Restore(forestCheckpoint);
        Check(session.ToggleInventory(), "Inventory can reopen after loading a saved health state");
        Check(session.UseHealthPotion() && session.Health == 5 && session.HealthPotions == 0,
            "Potion use also heals and consumes the item in the forest");
        CheckSave(0, 5, 5);
        Restore(forestCheckpoint);
        Check(!session.IsMenuOpen && session.Player.enabled && session.HealthPotions == 1 && session.Health == 2,
            "Loading from an open inventory closes it and restores the saved item and health values");
        Check(session.SaveProgress(), "A nonempty inventory is saved before restarting Play Mode");
        CheckSave(1, 5, 2);
    }

    public static IEnumerator VerifyRestart()
    {
        while (JourneySession.Current == null || JourneySession.Current.IsTravelling ||
            SceneManager.GetActiveScene().name != "VillageForest") yield return 0.1;
        yield return 0.3;
        var session = JourneySession.Current;
        Check(session.HealthPotions == 1 && session.Coins == 5 && session.Health == 2,
            "A new runtime restores the purchased potion, spent coins and saved health from disk");
        Check(session.LedgerStage == GuildLedgerQuest.QuestStage.Complete && session.PatrolStage == ForestPatrolQuest.Stage.Complete,
            "Inventory persistence preserves both completed quests");
        Check(!session.IsMenuOpen && session.Player.enabled, "A new session starts with menus closed and movement usable");
        Check(session.ToggleInventory(), "The restored inventory can be opened");
        yield return 0.2;
        CheckMenu(false);
        GuildHubVerification.Capture("13-restored-inventory");
        yield return 0.3;
        Check(session.UseHealthPotion() && session.Health == 5 && session.HealthPotions == 0 && session.Coins == 5,
            "The restored potion is usable once after a restart");
        Check(!session.UseHealthPotion() && session.HealthPotions == 0, "A used restored potion cannot be consumed twice");
        CheckSave(0, 5, 5);
        session.CloseMenus();
        var travel = GuildHubVerification.CrossPortal("GuildHub");
        while (travel.MoveNext()) yield return travel.Current;
        Check(session.HealthPotions == 0 && session.Coins == 5 && !session.ClaimPatrolReward(),
            "Spent items remain spent and the claimed quest reward cannot be farmed for shop coins");
    }
}
