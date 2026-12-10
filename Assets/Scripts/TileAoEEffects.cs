using System.Collections.Generic;
using UnityEngine;

// Plays an AoE effect on red (damage) and green (heal) tiles.
// Put this on the DanceFloor. One copy of each effect is made per tile and reused.
public class TileAoEEffects : MonoBehaviour
{
    public DanceFloor floor;

    [Header("Effects")]
    public GameObject damageAoEPrefab;
    public GameObject healAoEPrefab;
    [Tooltip("Height above the tile's centre where the effects sit.")]
    public float heightOffset = 0.06f;
    public float effectScale = 1f;

    [Header("Mode")]
    [Tooltip("On: an effect only plays while a player is standing (not dashing) on that tile.\n" +
             "Off: it plays on every red / green tile.")]
    public bool playOnlyWhenContact = false;
    [Tooltip("Restart the effect when it finishes while the tile is still red / green.")]
    public bool repeatWhileActive = true;

    class Slot
    {
        public Tile tile;
        public ParticleSystem[] damage, heal;
        public bool damageOn, healOn;
    }

    readonly List<Slot> slots = new List<Slot>();
    DancePlayer[] players;
    Transform container;

    void Start()
    {
        if (floor == null) floor = GetComponent<DanceFloor>();
        if (floor == null) floor = FindAnyObjectByType<DanceFloor>();
        players = FindObjectsByType<DancePlayer>(FindObjectsSortMode.None);

        // Effects live in their own container so the tiles' flat scale doesn't squash them.
        container = new GameObject("Tile AoE Effects").transform;
        container.SetParent(transform, true);

        foreach (Tile t in floor.GetComponentsInChildren<Tile>())
        {
            slots.Add(new Slot
            {
                tile = t,
                damage = Spawn(damageAoEPrefab, t, "Damage AoE"),
                heal = Spawn(healAoEPrefab, t, "Heal AoE")
            });
        }
    }

    ParticleSystem[] Spawn(GameObject prefab, Tile t, string label)
    {
        if (prefab == null) return null;
        Bounds b = t.GetComponent<Renderer>() != null ? t.GetComponent<Renderer>().bounds
                                                       : new Bounds(t.transform.position, Vector3.zero);
        Vector3 pos = new Vector3(b.center.x, b.max.y + heightOffset, b.center.z);
        GameObject go = Instantiate(prefab, pos, prefab.transform.rotation, container);
        go.name = $"{label} ({t.name})";
        go.transform.localScale = prefab.transform.localScale * effectScale;
        ParticleSystem[] ps = go.GetComponentsInChildren<ParticleSystem>(true);
        foreach (ParticleSystem p in ps)
        {
            var main = p.main;
            main.playOnAwake = false;
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        return ps;
    }

    bool PlayerOn(Tile t)
    {
        foreach (DancePlayer p in players)
            if (p != null && p.IsStandingOn(t)) return true;
        return false;
    }

    void Update()
    {
        foreach (Slot s in slots)
        {
            bool settled = !s.tile.IsTransitioning;
            bool contactOk = !playOnlyWhenContact || PlayerOn(s.tile);
            bool wantDamage = settled && s.tile.State == TileState.Red && contactOk;
            bool wantHeal = settled && s.tile.State == TileState.Green && contactOk;

            Drive(s.damage, wantDamage, ref s.damageOn);
            Drive(s.heal, wantHeal, ref s.healOn);
        }
    }

    void Drive(ParticleSystem[] fx, bool want, ref bool on)
    {
        if (fx == null || fx.Length == 0) return;
        ParticleSystem root = fx[0];

        if (want && (!on || (repeatWhileActive && !root.IsAlive(true))))
        {
            root.Clear(true);
            root.Play(true);
        }
        else if (!want && on)
        {
            root.Stop(true, ParticleSystemStopBehavior.StopEmitting);   // let it fade out
        }
        on = want;
    }
}
