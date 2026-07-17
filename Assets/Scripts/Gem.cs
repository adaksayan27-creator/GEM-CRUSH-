using UnityEngine;
using UnityEngine.VFX;

public enum GemType
{
    Blue,
    Green,
    Purple,
    Red,
    White,
    Yellow
}

public enum SpecialType
{
    None,
    HorizontalBonus,
    VerticalBonus,
    Mine
}

public class GlowRotator : MonoBehaviour
{
    public float speed = 360f;
    public float radius = 0.5f;
    private float angle;

    void Update()
    {
        angle += speed * Time.deltaTime;
        float x = Mathf.Cos(angle * Mathf.Deg2Rad) * radius;
        float y = Mathf.Sin(angle * Mathf.Deg2Rad) * radius;
        transform.localPosition = new Vector3(x, y, 0);
    }
}

public class Gem : MonoBehaviour
{
    public int row;
    public int col;
    public GemType gemType;
    public SpecialType specialType = SpecialType.None;

    private GridManager gridManager;
    private Vector3 originalScale;

    private bool isHintGlowing = false;
    private float glowTime = 0f;

    void Start()
    {
        gridManager = FindObjectOfType<GridManager>();
        originalScale = transform.localScale;

        if (specialType != SpecialType.None)
        {
            CreateSpecialGlow();
        }
    }

    void CreateSpecialGlow()
    {
        GameObject glow = new GameObject("SpecialGlow");
        glow.transform.SetParent(transform);
        glow.transform.localPosition = Vector3.zero;
        
        TrailRenderer tr = glow.AddComponent<TrailRenderer>();
        tr.time = 0.3f;
        tr.startWidth = 0.4f;
        tr.endWidth = 0f;
        tr.material = new Material(Shader.Find("Sprites/Default"));
        tr.startColor = new Color(1f, 0.8f, 0.2f, 0.8f);
        tr.endColor = new Color(1f, 0.5f, 0f, 0f);
        
        glow.AddComponent<GlowRotator>();
    }

    void Update()
    {
        if (isHintGlowing)
        {
            glowTime += Time.deltaTime * 5f;
            float scaleMultiplier = 1f + Mathf.Sin(glowTime) * 0.15f;
            transform.localScale = originalScale * scaleMultiplier;
        }
    }

    public void SetHintGlow(bool glow)
    {
        isHintGlowing = glow;
        if (!glow)
        {
            glowTime = 0f;
            transform.localScale = originalScale;
        }
    }

    void OnMouseDown()
    {
        gridManager.GemClicked(this);
    }

    public void Select()
    {
        transform.localScale = originalScale * 1.3f;
    }

    public void Deselect()
    {
        transform.localScale = originalScale;
    }

    // Returns true if this gem has a VFX that needs a moment to play before destroying
    public bool PlayDestroyEffect()
    {
        VisualEffect vfx = GetComponent<VisualEffect>();
        if (vfx == null) return false;

        // Hide the sprite so only the effect shows
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.enabled = false;

        // Disable the collider so it can't be clicked while the effect plays
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        // Force stop and play to ensure it restarts properly
        vfx.Stop();
        vfx.Play();
        return true;
    }
}