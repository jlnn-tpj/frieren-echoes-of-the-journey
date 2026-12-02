using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(PlayerMovement), typeof(Rigidbody2D))]
public sealed class PlayerCombat : MonoBehaviour
{
    public const int MaximumHealth = 5;
    public float attackRadius = 1.4f;
    public float attackCooldown = 0.45f;
    public float invulnerabilityDuration = 1f;

    private PlayerMovement movement;
    private SpriteRenderer sprite;
    private Color originalColor;
    private LineRenderer pulse;
    private Material pulseMaterial;
    private float nextAttack;
    private float invulnerableUntil;
    private float pulseUntil;

    private bool CanFight
    {
        get
        {
            var session = JourneySession.Current;
            return session != null && session.Health > 0 && !session.IsTravelling && !session.IsRespawning && !session.IsMenuOpen &&
                movement != null && movement.enabled && SceneManager.GetActiveScene().name == "VillageForest";
        }
    }

    private void Awake()
    {
        movement = GetComponent<PlayerMovement>();
        sprite = GetComponent<SpriteRenderer>();
        originalColor = sprite.color;
        pulse = new GameObject("Magic pulse").AddComponent<LineRenderer>();
        pulse.transform.SetParent(transform, false);
        pulse.useWorldSpace = true;
        pulse.loop = true;
        pulse.positionCount = 40;
        pulse.startWidth = pulse.endWidth = 0.055f;
        pulse.sortingOrder = 10;
        pulseMaterial = new Material(Shader.Find("Sprites/Default"));
        pulse.sharedMaterial = pulseMaterial;
        pulse.enabled = false;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space)) TryAttack();
        pulse.enabled = Time.time < pulseUntil;
        if (pulse.enabled)
        {
            var color = new Color(0.60f, 0.94f, 1f, Mathf.Clamp01((pulseUntil - Time.time) / 0.18f));
            pulse.startColor = pulse.endColor = color;
        }
        sprite.color = Time.time < invulnerableUntil && Mathf.FloorToInt(Time.time * 12) % 2 == 0
            ? Color.white : originalColor;
    }

    public bool TryAttack()
    {
        if (!CanFight || Time.time < nextAttack) return false;
        nextAttack = Time.time + attackCooldown;
        pulseUntil = Time.time + 0.18f;
        Vector2 origin = transform.position;
        for (int i = 0; i < pulse.positionCount; i++)
        {
            float angle = i * Mathf.PI * 2 / pulse.positionCount;
            pulse.SetPosition(i, origin + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * attackRadius);
        }
        var hitEnemies = new HashSet<ForestSlime>();
        foreach (var collider in Physics2D.OverlapCircleAll(origin, attackRadius))
        {
            var slime = collider.GetComponentInParent<ForestSlime>();
            if (slime != null && hitEnemies.Add(slime) && HasClearPath(transform, slime.transform))
                slime.ReceiveHit(1, origin);
        }
        return true;
    }

    public bool TakeDamage(int amount)
    {
        if (amount <= 0 || !CanFight || Time.time < invulnerableUntil) return false;
        invulnerableUntil = Time.time + invulnerabilityDuration;
        JourneySession.Current.ApplyPlayerDamage(amount);
        return true;
    }

    public void RestoreAfterArrival()
    {
        nextAttack = Time.time + 0.15f;
        invulnerableUntil = Time.time + 0.8f;
        pulseUntil = 0;
        if (sprite != null) sprite.color = originalColor;
    }

    public static bool HasClearPath(Transform attacker, Transform target)
    {
        foreach (var hit in Physics2D.LinecastAll(attacker.position, target.position))
        {
            if (hit.collider.isTrigger || !hit.collider.enabled) continue;
            var other = hit.collider.transform;
            if (other == attacker || other.IsChildOf(attacker) || other == target || other.IsChildOf(target)) continue;
            return false;
        }
        return true;
    }

    private void OnDestroy()
    {
        if (pulseMaterial != null) Destroy(pulseMaterial);
    }
}
