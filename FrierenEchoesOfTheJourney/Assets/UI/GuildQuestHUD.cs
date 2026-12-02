using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;

/// <summary>Uses the project's existing uGUI package and Unity's built-in font.</summary>
public sealed class GuildQuestHUD : MonoBehaviour
{
    private GuildLedgerQuest quest;
    private GameObject canvasObject;
    private GameObject dialoguePanel;
    private Text objective;
    private Text prompt;
    private Text dialogue;
    private Text title;
    private Text saveStatus;
    private Text playerStats;
    private Text combatHint;
    private GameObject itemsPanel;
    private Text itemsTitle;
    private Text itemsDetails;
    private Text itemsFeedback;
    private Text itemsControls;
    private GameObject newGameOverlay;
    private Text newGameFeedback;
    private Button newGameButton;
    private Font font;
    private readonly Color ink = new Color(0.96f, 0.93f, 0.84f);
    private readonly Color gold = new Color(1f, 0.81f, 0.38f);

    public void Initialize(GuildLedgerQuest source)
    {
        quest = source;
        font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        canvasObject = new GameObject("Guild Quest HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        RectTransform header = Panel("Objective", canvasObject.transform,
            new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(24, -24), new Vector2(480, 122));
        title = Label("Title", header, "FRIEREN  /  GUILD HUB", 21, gold, new Vector2(18, -14), new Vector2(444, 28));
        objective = Label("Objective text", header, "", 20, ink, new Vector2(18, -49), new Vector2(444, 62));

        RectTransform stats = Panel("Player status", canvasObject.transform,
            new Vector2(0.55f, 1), new Vector2(0.55f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(320, 96));
        playerStats = Label("Health and coins", stats, "", 20, ink, new Vector2(16, -14), new Vector2(288, 30));
        combatHint = Label("Combat controls", stats, "", 17, gold, new Vector2(16, -49), new Vector2(288, 30));

        RectTransform save = Panel("Journey save", canvasObject.transform,
            new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-24, -24), new Vector2(370, 124));
        Label("Save controls", save, "F5: Save     F9: Load     Autosave on", 17, gold, new Vector2(16, -12), new Vector2(338, 26));
        saveStatus = Label("Save status", save, "", 17, ink, new Vector2(16, -42), new Vector2(338, 48));
        newGameButton = ActionButton("New game", save, "New Game [N]", new Vector2(16, -94), new Vector2(150, 24),
            () => { JourneySession.Current.RequestNewGame(); }, false);

        RectTransform footer = Panel("Interaction", canvasObject.transform,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 20), new Vector2(800, 48));
        prompt = Label("Prompt", footer, "", 20, gold, new Vector2(14, -8), new Vector2(772, 32));
        prompt.alignment = TextAnchor.MiddleCenter;

        RectTransform box = Panel("Receptionist dialogue", canvasObject.transform,
            new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 82), new Vector2(920, 158));
        dialoguePanel = box.gameObject;
        Label("Speaker", box, "GUILD RECEPTIONIST", 20, gold, new Vector2(22, -14), new Vector2(876, 30));
        dialogue = Label("Dialogue", box, "", 21, ink, new Vector2(22, -52), new Vector2(876, 94));
        dialoguePanel.SetActive(false);

        RectTransform items = Panel("Journey items", canvasObject.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(660, 320));
        itemsPanel = items.gameObject;
        itemsTitle = Label("Items title", items, "", 26, gold, new Vector2(24, -20), new Vector2(612, 38));
        itemsDetails = Label("Items details", items, "", 22, ink, new Vector2(24, -75), new Vector2(612, 110));
        itemsFeedback = Label("Items feedback", items, "", 19, gold, new Vector2(24, -190), new Vector2(612, 60));
        itemsControls = Label("Items controls", items, "", 20, ink, new Vector2(24, -270), new Vector2(612, 30));
        itemsPanel.SetActive(false);

        newGameOverlay = new GameObject("New game confirmation", typeof(RectTransform), typeof(Image));
        var overlayRect = newGameOverlay.GetComponent<RectTransform>();
        overlayRect.SetParent(canvasObject.transform, false);
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = overlayRect.offsetMax = Vector2.zero;
        newGameOverlay.GetComponent<Image>().color = new Color(0, 0, 0, 0.62f);
        newGameOverlay.GetComponent<Image>().raycastTarget = true;
        RectTransform confirmation = Panel("Confirmation panel", newGameOverlay.transform,
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(720, 340));
        Label("Confirmation title", confirmation, "START A NEW GAME?", 28, gold, new Vector2(24, -22), new Vector2(672, 40));
        Label("Confirmation details", confirmation,
            "Begin again at the Guild Hub.\nQuest progress, coins and potions will reset.\nHealth will be restored. This replaces the current save.",
            21, ink, new Vector2(24, -84), new Vector2(672, 100));
        newGameFeedback = Label("Confirmation feedback", confirmation, "", 19, gold, new Vector2(24, -196), new Vector2(672, 54));
        ActionButton("Confirm new game", confirmation, "Start New Game [E]", new Vector2(24, -272), new Vector2(310, 42),
            () => { JourneySession.Current.ConfirmNewGame(); }, true);
        ActionButton("Cancel new game", confirmation, "Cancel [Esc]", new Vector2(386, -272), new Vector2(310, 42),
            () => { JourneySession.Current.CancelNewGame(); }, false);
        newGameOverlay.SetActive(false);
        Refresh();
    }

    private Button ActionButton(string name, Transform parent, string caption, Vector2 position, Vector2 size, UnityAction action, bool primary)
    {
        var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = buttonObject.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var background = buttonObject.GetComponent<Image>();
        background.color = primary ? new Color(0.47f, 0.32f, 0.15f) : new Color(0.24f, 0.28f, 0.29f);
        var button = buttonObject.GetComponent<Button>();
        button.targetGraphic = background;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var label = Label("Caption", rect, caption, size.y < 30 ? 17 : 20, ink, new Vector2(4, 0), new Vector2(size.x - 8, size.y));
        label.alignment = TextAnchor.MiddleCenter;
        button.onClick.AddListener(() =>
        {
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            action();
        });
        return button;
    }

    private RectTransform Panel(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax,
        Vector2 pivot, Vector2 position, Vector2 size)
    {
        var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
        var rect = panel.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = panel.GetComponent<Image>();
        image.color = new Color(0.10f, 0.12f, 0.13f, 0.96f);
        image.raycastTarget = false;
        return rect;
    }

    private Text Label(string name, Transform parent, string content, int size, Color color, Vector2 position, Vector2 area)
    {
        var label = new GameObject(name, typeof(RectTransform), typeof(Text));
        var rect = label.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = position;
        rect.sizeDelta = area;
        var text = label.GetComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = color;
        text.text = content;
        text.raycastTarget = false;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        return text;
    }

    private void LateUpdate() { Refresh(); }

    private void Refresh()
    {
        var session = JourneySession.Current;
        if (session == null || canvasObject == null) return;
        title.text = "FRIEREN  /  " + session.AreaName;
        objective.text = session.Objective;
        saveStatus.text = session.Status;
        playerStats.text = "HP " + session.Health + "/" + PlayerCombat.MaximumHealth + "     Coins " + session.Coins;
        playerStats.color = session.Health <= 2 ? new Color(1f, 0.66f, 0.48f) : ink;
        combatHint.text = "Q: Potion (" + session.HealthPotions + ")     I: Inventory";
        prompt.text = session.NewGameConfirmationOpen ? "[E] Start a new game     [Esc / N] Cancel" :
            session.InventoryOpen ? "Inventory open - movement and combat paused" :
            session.ShopOpen ? "Guild shop - movement and combat paused" :
            session.IsRespawning ? "Recovering at the entrance..." : quest != null ? quest.Prompt :
            session.PortalPrompt ?? "WASD / Arrows: move     Space: attack     North: Guild Hall";
        dialogue.text = quest != null ? quest.DialogueText : "";
        dialoguePanel.SetActive(quest != null && quest.DialogueOpen);
        newGameButton.interactable = !session.IsTravelling && !session.IsRespawning && !session.NewGameConfirmationOpen && session.Player != null;
        newGameOverlay.SetActive(session.NewGameConfirmationOpen);
        newGameFeedback.text = session.NewGameMessage;
        itemsPanel.SetActive(session.InventoryOpen || session.ShopOpen);
        if (session.InventoryOpen || session.ShopOpen)
        {
            itemsTitle.text = session.ShopOpen ? "GUILD POTION SHOP" : "INVENTORY";
            itemsDetails.text = session.ShopOpen
                ? "Health potion - 10 coins\nRestores up to 3 HP.\nCoins " + session.Coins + "     Owned " + session.HealthPotions + "/99"
                : "Health potions: " + session.HealthPotions + "\nEach potion restores up to 3 HP.\nHP " + session.Health + "/5     Coins " + session.Coins;
            itemsFeedback.text = session.ShopOpen ? session.ShopMessage : session.InventoryMessage;
            itemsControls.text = session.ShopOpen ? "[E] Buy one potion     [B / Esc] Close" : "[Q] Use potion     [I / Esc] Close";
        }
    }

    private void OnDestroy()
    {
        if (canvasObject != null) Destroy(canvasObject);
    }
}
