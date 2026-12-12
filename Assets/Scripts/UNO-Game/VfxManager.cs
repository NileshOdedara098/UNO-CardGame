using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Central manager for spawning and lifecycle-managing UNO URP gameplay ParticleSystem effects.
/// Guards all instantiation behind active Play Mode checks so EditMode tests stay allocation-safe.
/// </summary>
public class VfxManager : MonoBehaviour
{
    public static VfxManager Instance { get; private set; }

    [Header("VFX Prefabs")]
    [SerializeField] private ParticleSystem cardPlayBurstPrefab;
    [SerializeField] private ParticleSystem wildColorWavePrefab;
    [SerializeField] private ParticleSystem penaltyImpactPrefab;
    [SerializeField] private ParticleSystem unoBurstPrefab;
    [SerializeField] private ParticleSystem victoryConfettiPrefab;

    [Header("Spawn Anchors")]
    [SerializeField] private Transform discardAnchor;
    [SerializeField] private Transform centerAnchor;
    [SerializeField] private float spawnZOffset = -10f;

    private readonly List<ParticleSystem> activeSystems = new List<ParticleSystem>();

    public ParticleSystem CardPlayBurstPrefab => cardPlayBurstPrefab;
    public ParticleSystem WildColorWavePrefab => wildColorWavePrefab;
    public ParticleSystem PenaltyImpactPrefab => penaltyImpactPrefab;
    public ParticleSystem UnoBurstPrefab => unoBurstPrefab;
    public ParticleSystem VictoryConfettiPrefab => victoryConfettiPrefab;
    public int ActiveSystemCount
    {
        get
        {
            PruneDestroyedSystems();
            return activeSystems.Count;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        StopAllVfx();
        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Maps an UNO color name ("Red", "Green", "Blue", "Yellow", "Wild") to its vibrant RGBA tint.
    /// Defaults to warm gold for Wild or unrecognized color names.
    /// </summary>
    public static Color GetUnoColor(string colorName)
    {
        if (string.IsNullOrWhiteSpace(colorName))
        {
            return Colors.FromHex("FFD166");
        }

        switch (colorName.Trim().ToLowerInvariant())
        {
            case "red":
                return Colors.FromHex("FF5555");
            case "green":
                return Colors.FromHex("55AA55");
            case "blue":
                return Colors.FromHex("5555FD");
            case "yellow":
                return Colors.FromHex("FFAA00");
            case "wild":
            default:
                return Colors.FromHex("FFD166");
        }
    }

    /// <summary>
    /// Spawns a radial spark burst over the discard pile tinted to the played card color.
    /// </summary>
    public void PlayCardBurst(string colorName)
    {
        if (!CanSpawnVfx(cardPlayBurstPrefab)) return;
        SpawnBurst(cardPlayBurstPrefab, GetAnchorPosition(discardAnchor), GetUnoColor(colorName));
    }

    /// <summary>
    /// Spawns an expanding shockwave ring over the discard pile tinted to the chosen Wild color.
    /// </summary>
    public void PlayWildColorWave(string colorName)
    {
        if (!CanSpawnVfx(wildColorWavePrefab)) return;
        SpawnBurst(wildColorWavePrefab, GetAnchorPosition(discardAnchor), GetUnoColor(colorName));
    }

    /// <summary>
    /// Spawns a crimson/amber penalty shockwave when +2/+4 draws or challenge penalties hit.
    /// </summary>
    public void PlayPenaltyImpact(int penaltyAmount)
    {
        if (!CanSpawnVfx(penaltyImpactPrefab)) return;
        Color? tint = penaltyAmount >= 4 ? Colors.FromHex("FF3B30") : (Color?)null;
        SpawnBurst(penaltyImpactPrefab, GetAnchorPosition(discardAnchor), tint);
    }

    /// <summary>
    /// Spawns a gold starburst when a player calls UNO!.
    /// </summary>
    public void PlayUnoBurst()
    {
        if (!CanSpawnVfx(unoBurstPrefab)) return;
        SpawnBurst(unoBurstPrefab, GetAnchorPosition(centerAnchor != null ? centerAnchor : discardAnchor), null);
    }

    /// <summary>
    /// Spawns multi-color celebration confetti on round or match victory.
    /// </summary>
    public void PlayVictoryConfetti()
    {
        if (!CanSpawnVfx(victoryConfettiPrefab)) return;
        Vector3 spawnPos = GetAnchorPosition(centerAnchor != null ? centerAnchor : discardAnchor);
        spawnPos.y += 12f;
        SpawnBurst(victoryConfettiPrefab, spawnPos, null);
    }

    /// <summary>
    /// Stops and cleans up all active spawned VFX instances.
    /// </summary>
    public void StopAllVfx()
    {
        for (int i = activeSystems.Count - 1; i >= 0; i--)
        {
            ParticleSystem ps = activeSystems[i];
            if (ps == null) continue;

            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (Application.isPlaying)
            {
                Destroy(ps.gameObject);
            }
            else
            {
                DestroyImmediate(ps.gameObject);
            }
        }

        activeSystems.Clear();
    }

    private bool CanSpawnVfx(ParticleSystem prefab)
    {
        return Application.isPlaying && gameObject.activeInHierarchy && prefab != null;
    }

    private Vector3 GetAnchorPosition(Transform anchor)
    {
        if (anchor != null)
        {
            Vector3 p = anchor.position;
            return new Vector3(p.x, p.y, p.z + spawnZOffset);
        }

        if (Camera.main != null)
        {
            return Camera.main.transform.position + Camera.main.transform.forward * 90f;
        }

        return new Vector3(0f, 0f, 90f);
    }

    private void SpawnBurst(ParticleSystem prefab, Vector3 worldPos, Color? tint)
    {
        PruneDestroyedSystems();

        ParticleSystem instance = Instantiate(prefab, worldPos, Quaternion.identity);
        if (instance == null) return;

        instance.gameObject.SetActive(true);
        if (tint.HasValue)
        {
            ApplyTint(instance, tint.Value);
        }

        instance.Play(true);
        activeSystems.Add(instance);
    }

    private static void ApplyTint(ParticleSystem root, Color color)
    {
        ParticleSystem[] systems = root.GetComponentsInChildren<ParticleSystem>(true);
        for (int i = 0; i < systems.Length; i++)
        {
            var main = systems[i].main;
            main.startColor = color;
        }
    }

    private void PruneDestroyedSystems()
    {
        for (int i = activeSystems.Count - 1; i >= 0; i--)
        {
            if (activeSystems[i] == null)
            {
                activeSystems.RemoveAt(i);
            }
        }
    }
}
