using UnityEngine;

/// <summary>The Guild Hub quest, backed by the journey's saved progress.</summary>
public sealed class GuildLedgerQuest : MonoBehaviour
{
    public enum QuestStage { NotStarted, FindLedger, ReturnLedger, Complete }

    [SerializeField] private PlayerMovement player;
    [SerializeField] private Transform receptionist;
    [SerializeField] private GameObject goldLedger;
    [SerializeField, Min(0.1f)] private float talkDistance = 1.9f;
    [SerializeField, Min(0.1f)] private float pickupDistance = 1.1f;

    private Rigidbody2D playerBody;
    private GuildQuestHUD hud;
    private bool movementWasEnabled;
    private enum DialogueTopic { Ledger, PatrolOffer, PatrolReminder, PatrolReturn, PatrolThanks, PatrolComplete }
    private DialogueTopic topic;

    public QuestStage Stage { get { return JourneySession.Current != null ? JourneySession.Current.LedgerStage : QuestStage.NotStarted; } }
    public bool DialogueOpen { get; private set; }
    public string DialogueText { get; private set; }
    public bool IsPlayerNearReceptionist { get { return NearReceptionist(); } }

    public string Objective { get { return ObjectiveFor(Stage); } }

    public static string ObjectiveFor(QuestStage stage)
    {
        switch (stage)
        {
            case QuestStage.FindLedger: return "Find the gold ledger in the Guild Hall.";
            case QuestStage.ReturnLedger: return "Return the gold ledger to the receptionist.";
            case QuestStage.Complete: return "Quest complete: the gold ledger is back at the guild.";
            default: return "Speak to the receptionist at the desk.";
        }
    }

    public string Prompt
    {
        get
        {
            if (DialogueOpen)
            {
                if (topic == DialogueTopic.PatrolOffer) return "[E] Accept Forest Patrol     [B] Shop     [Esc] Close";
                if (topic == DialogueTopic.PatrolReturn) return "[E] Claim 25 coins     [B] Shop     [Esc] Close";
                if (topic != DialogueTopic.Ledger) return "[E] Close     [B] Shop     [Esc] Close";
                if (Stage == QuestStage.NotStarted) return "[E] Accept quest     [B] Shop     [Esc] Close";
                if (Stage == QuestStage.ReturnLedger) return "[E] Return ledger     [B] Shop     [Esc] Close";
                return "[E] Close     [B] Shop     [Esc] Close";
            }
            if (NearReceptionist()) return "[E] Talk to receptionist     [B] Potion shop";
            if (NearLedger()) return Stage == QuestStage.FindLedger
                ? "[E] Pick up gold ledger" : "A gold ledger. Ask the receptionist about it.";
            return JourneySession.Current != null && JourneySession.Current.PortalPrompt != null
                ? JourneySession.Current.PortalPrompt : "WASD / Arrow keys: move     E: interact";
        }
    }

    private void Awake()
    {
        if (player == null || receptionist == null || goldLedger == null)
        {
            Debug.LogError("Guild Ledger Quest is missing a scene reference.", this);
            enabled = false;
            return;
        }
        playerBody = player.GetComponent<Rigidbody2D>();
        RefreshFromProgress();
        hud = gameObject.AddComponent<GuildQuestHUD>();
        hud.Initialize(this);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) CloseDialogue();
        else if (Input.GetKeyDown(KeyCode.E)) Interact();
    }

    // The same entry point serves the keyboard and the repeatable Play Mode verification.
    public void Interact()
    {
        if (!enabled || player == null || JourneySession.Current == null || JourneySession.Current.IsTravelling ||
            JourneySession.Current.IsRespawning || JourneySession.Current.IsMenuOpen) return;
        if (DialogueOpen)
        {
            if (topic == DialogueTopic.PatrolOffer)
            {
                JourneySession.Current.AcceptPatrol();
                CloseDialogue();
                return;
            }
            if (topic == DialogueTopic.PatrolReturn)
            {
                if (JourneySession.Current.ClaimPatrolReward())
                {
                    topic = DialogueTopic.PatrolThanks;
                    DialogueText = "The forest path is safe again. Well done!\nHere are your 25 coins. Your reward and quest progress are saved.";
                }
                return;
            }
            if (topic != DialogueTopic.Ledger) { CloseDialogue(); return; }
            if (Stage == QuestStage.NotStarted)
            {
                JourneySession.Current.AdvanceLedgerStage(QuestStage.FindLedger);
                CloseDialogue();
            }
            else if (Stage == QuestStage.ReturnLedger)
            {
                JourneySession.Current.AdvanceLedgerStage(QuestStage.Complete);
                DialogueText = "Thank you! Our records are safe again.\nThe guild will remember your help on this journey.";
            }
            else CloseDialogue();
            return;
        }

        if (NearReceptionist())
        {
            OpenDialogue();
        }
        else if (Stage == QuestStage.FindLedger && NearLedger())
        {
            JourneySession.Current.AdvanceLedgerStage(QuestStage.ReturnLedger);
            goldLedger.SetActive(false);
        }
    }

    public void RefreshFromProgress()
    {
        if (goldLedger != null) goldLedger.SetActive(Stage < QuestStage.ReturnLedger);
    }

    public void CloseDialogue()
    {
        if (!DialogueOpen) return;
        DialogueOpen = false;
        if (player != null) player.enabled = movementWasEnabled;
    }

    private void OpenDialogue()
    {
        topic = DialogueTopic.Ledger;
        if (Stage == QuestStage.Complete)
        {
            switch (JourneySession.Current.PatrolStage)
            {
                case ForestPatrolQuest.Stage.NotStarted:
                    topic = DialogueTopic.PatrolOffer;
                    DialogueText = "A slime is blocking the eastern path in Village Forest.\nClear the path and return to me for a reward of 25 coins.";
                    break;
                case ForestPatrolQuest.Stage.HuntSlime:
                    topic = DialogueTopic.PatrolReminder;
                    DialogueText = "The slime is on the eastern forest path. Press Space to cast a magic pulse.\nWatch for its amber attack signal and move away before it strikes.";
                    break;
                case ForestPatrolQuest.Stage.ReturnToGuild:
                    topic = DialogueTopic.PatrolReturn;
                    DialogueText = "You cleared the path! Thank you for helping the guild.\nYour Forest Patrol reward of 25 coins is ready.";
                    break;
                default:
                    topic = DialogueTopic.PatrolComplete;
                    DialogueText = "Thanks again for keeping the forest path safe.\nYour Forest Patrol reward has already been claimed.";
                    break;
            }
            LockForDialogue();
            return;
        }
        switch (Stage)
        {
            case QuestStage.NotStarted:
                DialogueText = "Welcome to the guild, traveler. Our gold ledger has gone missing.\nCould you find it somewhere in this hall and bring it back?";
                break;
            case QuestStage.FindLedger:
                DialogueText = "The gold ledger should still be in this hall.\nLook for its golden cover, then bring it back to me.";
                break;
            case QuestStage.ReturnLedger:
                DialogueText = "You found our gold ledger!\nMay I have it back so we can put our records in order?";
                break;
            default:
                DialogueText = "Thanks again for returning the ledger.\nTake a moment to rest before the next part of your journey.";
                break;
        }
        LockForDialogue();
    }

    private void LockForDialogue()
    {
        DialogueOpen = true;
        movementWasEnabled = player.enabled;
        player.enabled = false;
        if (playerBody != null) playerBody.velocity = Vector2.zero;
    }

    private bool NearReceptionist()
    {
        return player != null && receptionist != null &&
            Vector2.Distance(player.transform.position, receptionist.position) <= talkDistance;
    }

    private bool NearLedger()
    {
        return player != null && goldLedger != null && goldLedger.activeInHierarchy &&
            Vector2.Distance(player.transform.position, goldLedger.transform.position) <= pickupDistance;
    }

    private void OnDisable() { CloseDialogue(); }

    private void OnDestroy()
    {
        if (hud != null) Destroy(hud);
    }
}
