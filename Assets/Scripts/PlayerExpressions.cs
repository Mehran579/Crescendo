using UnityEngine;

// Swaps the player's face texture at runtime to show an expression for each game moment.
// Put on each player (next to DancePlayer). Leave a texture empty to skip that expression.
// Uses a MaterialPropertyBlock, so the shared material asset is never modified.
public class PlayerExpressions : MonoBehaviour
{
    public enum Expression { Idle, Damage, AfterDamage, Healed, Enjoyed, Psycho, Angry, Dash, Overjoyed, Sad }

    [Header("Textures (leave empty to skip that expression)")]
    [Tooltip("Normal face. Empty = the material's own texture.")]
    public Texture idle;
    [Tooltip("The moment they take damage.")]
    public Texture damage;
    [Tooltip("Shown for a while after the damage face.")]
    public Texture afterDamage;
    [Tooltip("The moment they heal.")]
    public Texture healed;
    [Tooltip("Shown for a while after the healed face.")]
    public Texture enjoyed;
    [Tooltip("Just before HYPED UP starts.")]
    public Texture psycho;
    [Tooltip("While HYPED UP.")]
    public Texture angry;
    [Tooltip("While dashing.")]
    public Texture dash;
    [Tooltip("Random happy moments (never during or just before HYPED UP).")]
    public Texture overjoyed;
    [Tooltip("When health hits 0.")]
    public Texture sad;

    [Header("Timing (seconds)")]
    public float damageTime = 0.6f;
    public float afterDamageTime = 1.5f;
    public float healedTime = 0.6f;
    public float enjoyedTime = 1.5f;
    [Tooltip("Show the psycho face this many seconds before HYPED UP starts.")]
    public float psychoLeadTime = 2f;
    [Tooltip("Keep the dash face this long after a dash ends, so quick dashes are visible.")]
    public float dashHoldTime = 0.15f;

    [Header("Random overjoyed")]
    public float overjoyedMinGap = 8f;
    public float overjoyedMaxGap = 20f;
    public float overjoyedTime = 1.5f;

    [Header("Where the face texture goes")]
    [Tooltip("Renderers that get the texture. Empty = every skinned mesh on this player.")]
    public Renderer[] renderers;
    [Tooltip("Shader texture slot (URP Lit = _BaseMap).")]
    public string textureProperty = "_BaseMap";

    public Expression Current { get; private set; } = Expression.Idle;

    DancePlayer player;
    DanceStats stats;
    HypedUpManager hyped;
    MaterialPropertyBlock block;
    int texId;

    bool wasHit, wasHealed;
    float damageT, afterDamageT, healedT, enjoyedT, dashT, overjoyedT, nextOverjoyed;
    Texture applied;
    bool appliedAny;

    void Awake()
    {
        player = GetComponent<DancePlayer>();
        if (renderers == null || renderers.Length == 0)
            renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        block = new MaterialPropertyBlock();
        texId = Shader.PropertyToID(textureProperty);
    }

    void Start()
    {
        stats = player != null && player.stats != null ? player.stats : FindAnyObjectByType<DanceStats>();
        hyped = FindAnyObjectByType<HypedUpManager>();
        ScheduleOverjoyed();
        Apply(Expression.Idle, true);
    }

    void ScheduleOverjoyed() => nextOverjoyed = Time.time + Random.Range(overjoyedMinGap, Mathf.Max(overjoyedMinGap, overjoyedMaxGap));

    void Update()
    {
        float dt = Time.deltaTime;

        // Damage / heal: DancePlayer flips these flags to true when it happens.
        if (player != null)
        {
            if (player.hitThisPattern && !wasHit) { damageT = damageTime; afterDamageT = 0f; healedT = enjoyedT = overjoyedT = 0f; }
            if (player.healedThisPattern && !wasHealed) { healedT = healedTime; enjoyedT = 0f; overjoyedT = 0f; }
            wasHit = player.hitThisPattern;
            wasHealed = player.healedThisPattern;
            if (player.isDashing) dashT = dashHoldTime;
        }

        // Follow-up faces start when the first one ends.
        if (damageT > 0f && (damageT -= dt) <= 0f) afterDamageT = afterDamageTime;
        else if (afterDamageT > 0f) afterDamageT -= dt;
        if (healedT > 0f && (healedT -= dt) <= 0f) enjoyedT = enjoyedTime;
        else if (enjoyedT > 0f) enjoyedT -= dt;
        if (dashT > 0f) dashT -= dt;
        if (overjoyedT > 0f) overjoyedT -= dt;

        bool isHyped = hyped != null && hyped.IsHyped;
        bool preHype = hyped != null && hyped.Phase == HypedUpManager.HypePhase.Normal && hyped.PhaseTimeLeft <= psychoLeadTime;
        bool dead = stats != null && (stats.IsDead || stats.health <= 0);

        // Random overjoyed, only in calm moments.
        if (!isHyped && !preHype && !dead && Time.time >= nextOverjoyed)
        {
            if (overjoyed != null && damageT <= 0f && afterDamageT <= 0f && healedT <= 0f) overjoyedT = overjoyedTime;
            ScheduleOverjoyed();
        }
        if (isHyped || preHype) overjoyedT = 0f;

        // Highest priority first; an expression without a texture falls through to the next.
        Expression e = Expression.Idle;
        if (dead && sad != null) e = Expression.Sad;
        else if (damageT > 0f && damage != null) e = Expression.Damage;
        else if (healedT > 0f && healed != null) e = Expression.Healed;
        else if (dashT > 0f && dash != null) e = Expression.Dash;
        else if (isHyped && angry != null) e = Expression.Angry;
        else if (preHype && psycho != null) e = Expression.Psycho;
        else if (afterDamageT > 0f && afterDamage != null) e = Expression.AfterDamage;
        else if (enjoyedT > 0f && enjoyed != null) e = Expression.Enjoyed;
        else if (overjoyedT > 0f && overjoyed != null) e = Expression.Overjoyed;

        Apply(e, false);
    }

    Texture TextureFor(Expression e) => e switch
    {
        Expression.Damage => damage,
        Expression.AfterDamage => afterDamage,
        Expression.Healed => healed,
        Expression.Enjoyed => enjoyed,
        Expression.Psycho => psycho,
        Expression.Angry => angry,
        Expression.Dash => dash,
        Expression.Overjoyed => overjoyed,
        Expression.Sad => sad,
        _ => idle
    };

    void Apply(Expression e, bool force)
    {
        Current = e;
        Texture tex = TextureFor(e);
        if (!force && appliedAny && tex == applied) return;
        applied = tex;
        appliedAny = true;
        foreach (Renderer r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            if (tex != null) block.SetTexture(texId, tex);
            else block.Clear();   // back to the material's own texture
            r.SetPropertyBlock(block);
        }
    }

    // Show an expression on demand (e.g. from another script); it lasts 'seconds'.
    public void Trigger(Expression e, float seconds)
    {
        switch (e)
        {
            case Expression.Damage: damageT = seconds; break;
            case Expression.AfterDamage: afterDamageT = seconds; break;
            case Expression.Healed: healedT = seconds; break;
            case Expression.Enjoyed: enjoyedT = seconds; break;
            case Expression.Dash: dashT = seconds; break;
            case Expression.Overjoyed: overjoyedT = seconds; break;
        }
    }
}
