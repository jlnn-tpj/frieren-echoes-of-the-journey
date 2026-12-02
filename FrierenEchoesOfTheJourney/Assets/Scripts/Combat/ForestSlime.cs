using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public sealed class ForestSlime : MonoBehaviour
{
    public int maximumHealth = 3;
    public float chaseSpeed = 1.6f;
    public float noticeDistance = 4.5f;
    public float attackDistance = 1.05f;
    public float windupDuration = 0.45f;
    public float attackCooldown = 1.2f;
    public TextMesh healthLabel;

    public int Health { get; private set; }
    public bool IsWindingUp { get; private set; }

    private Rigidbody2D body;
    private SpriteRenderer sprite;
    private Color originalColor;
    private Vector2 home;
    private float attackAt;
    private float nextAttack;
    private float knockedBackUntil;
    private float flashUntil;

    private bool CanTargetPlayer
    {
        get
        {
            var session = JourneySession.Current;
            return Health > 0 && session != null && session.PatrolStage == ForestPatrolQuest.Stage.HuntSlime &&
                !session.IsTravelling && !session.IsRespawning && !session.IsMenuOpen && session.Health > 0 &&
                session.Player != null && session.Player.enabled;
        }
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        originalColor = sprite.color;
        home = transform.position;
        RefreshFromProgress();
    }

    public void RefreshFromProgress()
    {
        bool active = JourneySession.Current != null && JourneySession.Current.PatrolStage == ForestPatrolQuest.Stage.HuntSlime;
        Health = maximumHealth;
        IsWindingUp = false;
        nextAttack = Time.time + 0.6f;
        knockedBackUntil = flashUntil = 0;
        if (body != null)
        {
            body.velocity = Vector2.zero;
            body.position = home;
            transform.position = home;
        }
        var collider = GetComponent<Collider2D>();
        collider.enabled = active;
        if (sprite != null) sprite.color = originalColor;
        gameObject.SetActive(active);
        RefreshLabel();
    }

    private void Update()
    {
        if (!CanTargetPlayer)
        {
            IsWindingUp = false;
            body.velocity = Vector2.zero;
            RefreshLabel();
            return;
        }
        var player = JourneySession.Current.Player;
        float distance = Vector2.Distance(transform.position, player.transform.position);
        if (IsWindingUp && Time.time >= attackAt)
        {
            IsWindingUp = false;
            if (distance <= attackDistance + 0.15f && PlayerCombat.HasClearPath(transform, player.transform))
                player.GetComponent<PlayerCombat>().TakeDamage(1);
        }
        else if (!IsWindingUp && Time.time >= nextAttack && Time.time >= knockedBackUntil && distance <= attackDistance)
        {
            IsWindingUp = true;
            attackAt = Time.time + windupDuration;
            nextAttack = attackAt + attackCooldown;
        }
        sprite.color = Time.time < flashUntil ? Color.white : IsWindingUp ? new Color(1f, 0.74f, 0.22f) : originalColor;
        RefreshLabel();
    }

    private void FixedUpdate()
    {
        if (!CanTargetPlayer || IsWindingUp) { body.velocity = Vector2.zero; return; }
        if (Time.time < knockedBackUntil) return;
        Vector2 towardPlayer = (Vector2)JourneySession.Current.Player.transform.position - body.position;
        if (towardPlayer.magnitude <= noticeDistance)
            body.velocity = towardPlayer.magnitude > 0.75f ? towardPlayer.normalized * chaseSpeed : Vector2.zero;
        else
        {
            Vector2 towardHome = home - body.position;
            body.velocity = towardHome.magnitude > 0.1f ? towardHome.normalized * chaseSpeed : Vector2.zero;
        }
    }

    public bool ReceiveHit(int damage, Vector2 attackerPosition)
    {
        if (damage <= 0 || Health <= 0 || !gameObject.activeInHierarchy || JourneySession.Current == null ||
            JourneySession.Current.PatrolStage != ForestPatrolQuest.Stage.HuntSlime || JourneySession.Current.IsRespawning || JourneySession.Current.IsMenuOpen) return false;
        Health = Mathf.Max(0, Health - damage);
        IsWindingUp = false;
        if (Health == 0)
        {
            JourneySession.Current.RecordPatrolVictory();
            body.velocity = Vector2.zero;
            GetComponent<Collider2D>().enabled = false;
            gameObject.SetActive(false);
        }
        else
        {
            flashUntil = Time.time + 0.13f;
            knockedBackUntil = Time.time + 0.15f;
            nextAttack = Mathf.Max(nextAttack, Time.time + 0.4f);
            body.velocity = ((Vector2)transform.position - attackerPosition).normalized * 3f;
        }
        RefreshLabel();
        return true;
    }

    private void RefreshLabel()
    {
        if (healthLabel == null) return;
        healthLabel.text = IsWindingUp ? "SLIME - incoming!" : "SLIME  " + Health + "/" + maximumHealth;
        healthLabel.color = IsWindingUp ? new Color(1f, 0.82f, 0.35f) : new Color(0.98f, 0.96f, 0.83f);
    }
}
