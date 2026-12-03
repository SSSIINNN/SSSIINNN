using UnityEngine;
using UnityEngine.InputSystem;

public sealed class MonsterTestPlayer : MonoBehaviour
{
    [SerializeField] private float maxHealth = 10f;
    [SerializeField] private float moveSpeed = 4f;
    [SerializeField] private float currentHealth;

    private const float DamageNoticeDuration = 1.5f;
    private float damageNoticeUntil;
    private float totalDamage;
    private Font damageNoticeFont;
    private GUIStyle damageNoticeStyle;
    private SpriteRenderer bodySprite;

    public float CurrentHealth => currentHealth;

    private void Awake()
    {
        currentHealth = maxHealth;
        bodySprite = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || currentHealth <= 0f)
            return;

        var direction = new Vector2(
            Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed),
            Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed));
        transform.position += (Vector3)(direction.normalized * (moveSpeed * Time.deltaTime));
    }

    public float DistanceToBody(Vector2 point)
    {
        if (!bodySprite || !bodySprite.sprite)
            return Vector2.Distance(point, transform.position);

        Bounds bounds = bodySprite.bounds;
        float radius = Mathf.Min(bounds.extents.x, bounds.extents.y);
        float halfSpine = bounds.extents.y - radius;
        var closest = new Vector2(bounds.center.x,
            Mathf.Clamp(point.y, bounds.center.y - halfSpine, bounds.center.y + halfSpine));
        return Mathf.Max(0f, Vector2.Distance(point, closest) - radius);
    }

    public void TakeDamage(float damage)
    {
        float remainingHealth = Mathf.Max(0f, currentHealth - Mathf.Max(0f, damage));
        if (remainingHealth >= currentHealth)
            return;

        if (Time.time >= damageNoticeUntil)
            totalDamage = 0f;
        totalDamage += currentHealth - remainingHealth;
        currentHealth = remainingHealth;
        damageNoticeUntil = Time.time + DamageNoticeDuration;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Time.time >= damageNoticeUntil)
            return;

        if (damageNoticeStyle == null)
        {
            const int fontSize = 22;
            damageNoticeFont = Font.CreateDynamicFontFromOSFont(
                new[] { "Malgun Gothic", "Apple SD Gothic Neo", "Noto Sans CJK KR" }, fontSize);
            damageNoticeStyle = new GUIStyle(GUI.skin.label)
            {
                font = damageNoticeFont,
                fontSize = fontSize,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(14, 14, 0, 0)
            };
            damageNoticeStyle.normal.textColor = new Color32(255, 238, 238, 255);
        }

        string label = damageNoticeFont ? "피해량" : "Damage";
        var message = new GUIContent($"{label} : {totalDamage:0.##}");
        var banner = new Rect(16, 16, damageNoticeStyle.CalcSize(message).x, 44);
        Color previousColor = GUI.color;
        GUI.color = new Color32(58, 15, 23, 240);
        GUI.DrawTexture(banner, Texture2D.whiteTexture);
        GUI.color = previousColor;
        GUI.Label(banner, message, damageNoticeStyle);
    }

    private void OnDestroy()
    {
        if (damageNoticeFont)
            Destroy(damageNoticeFont);
    }

    private static int Axis(bool positive, bool negative)
    {
        return (positive ? 1 : 0) - (negative ? 1 : 0);
    }
}
