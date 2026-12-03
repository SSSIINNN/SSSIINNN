using UnityEngine;

[DefaultExecutionOrder(10)]
public sealed class Monster : MonoBehaviour
{
    public enum Element { Water, Fire, Wood }

    [SerializeField] private Element element;
    [SerializeField] private MonsterTestPlayer player;

    [SerializeField, Range(0f, 10f)] private float attackDamage;
    [SerializeField, Range(0f, 10f)] private float damagePerSecond;
    [SerializeField, Range(0f, 10f)] private float attackSpeed;
    [SerializeField, Range(0f, 10f)] private float attackRange = 1f;
    [SerializeField, Range(0f, 10f)] private float moveSpeed;
    [SerializeField, Range(0f, 10f)] private float maxHealth;
    [SerializeField] private bool selfDestruct;
    [SerializeField, Range(0f, 10f)] private float playerDetectionRange = 5f;
    [SerializeField, Range(0f, 10f)] private float explosionDelay = 3f;
    [SerializeField, Range(0f, 10f)] private float explosionRange = 2f;

    private const float ContactTolerance = 0.0001f;
    private const float RangeOutlineWidth = 0.07f;
    private const float ExplosionFlashWidth = 0.35f;
    private const float ExplosionFlashDuration = 0.2f;
    private const int RangeSegments = 64;
    private readonly Vector3[] rangePoints = new Vector3[RangeSegments];
    private LineRenderer rangeOutline;
    private LineRenderer explosionOutline;
    private float attackProgress;
    private float nextDotTime;
    private bool wasInRange;
    private bool isArmed;
    private float fuseRemaining;

    public Element Attribute => element;
    public float CurrentHealth { get; private set; }

    private void Awake()
    {
        CurrentHealth = maxHealth;
        if (CurrentHealth <= 0f)
        {
            gameObject.SetActive(false);
            return;
        }

        var sprite = GetComponent<SpriteRenderer>();
        if (!sprite)
            return;

        rangeOutline = CreateRangeOutline(gameObject, sprite, new Color32(218, 25, 41, 255), -2);
        LateUpdate();
    }

    private void Update()
    {
        if (selfDestruct)
        {
            UpdateSelfDestruct();
            return;
        }

        isArmed = false;
        if (!player || player.CurrentHealth <= 0f)
            return;

        Vector2 position = transform.position;
        float deltaTime = Time.deltaTime;
        float distance = player.DistanceToBody(position);
        if (distance > attackRange + ContactTolerance)
        {
            MoveTowardsPlayer(deltaTime);
            distance = player.DistanceToBody(transform.position);
        }

        if (attackRange <= 0f || distance > attackRange + ContactTolerance)
        {
            wasInRange = false;
            attackProgress = 0f;
            return;
        }

        bool enteredRange = !wasInRange;
        wasInRange = true;
        attackProgress = enteredRange ? 1f : attackProgress + attackSpeed * deltaTime;
        int hits = Mathf.FloorToInt(attackProgress);
        attackProgress -= hits;
        float damage = attackSpeed > 0f ? attackDamage * hits : 0f;

        if (damagePerSecond > 0f && Time.time >= nextDotTime)
        {
            damage += damagePerSecond;
            nextDotTime = Time.time + 1f;
        }

        if (damage > 0f)
            player.TakeDamage(damage);
    }

    private void UpdateSelfDestruct()
    {
        bool hasTarget = player && player.isActiveAndEnabled && player.CurrentHealth > 0f;
        float distance = hasTarget ? player.DistanceToBody(transform.position) : float.PositiveInfinity;
        if (!isArmed)
        {
            if (attackSpeed <= 0f || playerDetectionRange <= 0f || distance > playerDetectionRange + ContactTolerance)
                return;

            isArmed = true;
            fuseRemaining = explosionDelay;
        }
        else
        {
            fuseRemaining -= attackSpeed * Time.deltaTime;
        }

        if (fuseRemaining <= 0f)
        {
            Explode();
            return;
        }

        if (hasTarget && distance > explosionRange + ContactTolerance)
            MoveTowardsPlayer(Time.deltaTime);
    }

    private void MoveTowardsPlayer(float deltaTime)
    {
        Vector2 position = Vector2.MoveTowards(transform.position, player.transform.position, moveSpeed * deltaTime);
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private void LateUpdate()
    {
        if (!rangeOutline)
            return;

        DrawRange(rangeOutline, selfDestruct ? 0f : attackRange, RangeOutlineWidth);
        if (selfDestruct)
            EnsureExplosionOutline();

        if (explosionOutline)
            DrawRange(explosionOutline, selfDestruct ? explosionRange : 0f, isArmed ? 0.14f : RangeOutlineWidth);
    }

    private void EnsureExplosionOutline()
    {
        if (explosionOutline || !rangeOutline)
            return;

        var indicator = new GameObject("Explosion Range");
        indicator.transform.SetParent(transform, false);
        explosionOutline = CreateRangeOutline(indicator, GetComponent<SpriteRenderer>(), Color.yellow, -1);
    }

    private static LineRenderer CreateRangeOutline(GameObject target, SpriteRenderer sprite, Color color, int orderOffset)
    {
        var outline = target.AddComponent<LineRenderer>();
        outline.sharedMaterial = sprite.sharedMaterial;
        outline.sortingLayerID = sprite.sortingLayerID;
        outline.sortingOrder = sprite.sortingOrder + orderOffset;
        outline.useWorldSpace = true;
        outline.loop = true;
        outline.positionCount = RangeSegments;
        outline.startColor = outline.endColor = color;
        return outline;
    }

    private void DrawRange(LineRenderer outline, float radius, float width)
    {
        outline.enabled = radius > 0f;
        if (!outline.enabled)
            return;

        Vector3 center = transform.position;
        outline.widthMultiplier = Mathf.Min(width, radius);
        float outlineRadius = radius - outline.widthMultiplier * 0.5f;
        for (int i = 0; i < rangePoints.Length; i++)
        {
            float angle = i * (2f * Mathf.PI / RangeSegments);
            rangePoints[i] = center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * outlineRadius;
        }

        outline.SetPositions(rangePoints);
    }

    private void Explode()
    {
        if (explosionRange > 0f && attackDamage > 0f)
            DamageTargetsInExplosion();

        EnsureExplosionOutline();
        if (explosionOutline)
        {
            explosionOutline.gameObject.name = "Explosion Flash";
            explosionOutline.transform.SetParent(null);
            explosionOutline.sortingOrder += 2;
            explosionOutline.startColor = explosionOutline.endColor = new Color32(255, 244, 128, 255);
            DrawRange(explosionOutline, Mathf.Max(explosionRange, ExplosionFlashWidth), ExplosionFlashWidth);
            Destroy(explosionOutline.gameObject, ExplosionFlashDuration);
        }

        CurrentHealth = 0f;
        enabled = false;
        Destroy(gameObject);
    }

    private void DamageTargetsInExplosion()
    {
        Vector2 center = transform.position;
        float radius = explosionRange + ContactTolerance;
        foreach (var target in FindObjectsByType<MonsterTestPlayer>())
        {
            if (target.isActiveAndEnabled && target.DistanceToBody(center) <= radius)
                target.TakeDamage(attackDamage);
        }

        foreach (var target in FindObjectsByType<Monster>())
        {
            if (target == this || !target.isActiveAndEnabled)
                continue;

            var sprite = target.GetComponent<SpriteRenderer>();
            Vector2 closestPoint = sprite ? sprite.bounds.ClosestPoint(center) : target.transform.position;
            if ((closestPoint - center).sqrMagnitude <= radius * radius)
                target.TakeDamage(attackDamage);
        }
    }

    public void TakeDamage(float damage)
    {
        CurrentHealth = Mathf.Max(0f, CurrentHealth - Mathf.Max(0f, damage));
        if (CurrentHealth <= 0f)
            gameObject.SetActive(false);
    }
}
