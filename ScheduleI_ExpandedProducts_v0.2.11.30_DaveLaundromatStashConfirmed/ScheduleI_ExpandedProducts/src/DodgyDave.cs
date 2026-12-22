using S1API.Entities;
using S1API.Leveling;
using S1API.Lifecycle;
using UnityEngine;

namespace ExpandedProducts;

/// <summary>
/// Native supplier NPC for the three Expanded Products lab supplies. S1API owns
/// his meeting locations, supplier shop, stash, and save/network lifecycle.
/// </summary>
public sealed class DodgyDave : NPC
{
    // Confirmed from the user's loaded scene log: Alleyway behind the laundromat (Docks).
    private const string LaundromatStashDeadDropGuid = "555e565d-2f65-4882-9edb-7167168b2e00";
    public override bool IsPhysical => true;
    public override bool IsSupplier => true;

    protected override void ConfigurePrefab(NPCPrefabBuilder builder)
    {
        builder.WithIdentity(
                id: "community_expandedproducts_dodgy_dave",
                firstName: "Dodgy",
                lastName: "Dave")
            // Fallback world position for the supplier framework. During a meeting,
            // the native supplier system moves him to one of its valid meeting spots.
            .WithSpawnPosition(new Vector3(-53.5f, 1.1f, 67.8f))
            .WithAppearanceDefaults(avatar => avatar.WithRandomImpostor())
            .WithRelationshipDefaults(relationship => relationship
                .WithDelta(2f)
                .SetUnlocked(false)
                .SetUnlockType(NPCRelationship.UnlockType.DirectApproach))
            .WithSupplierDefaults(supplier =>
            {
                supplier
                    .WithDeliveryItem("community.expandedproducts:lab-solvent")
                    .WithDeliveryItem("community.expandedproducts:pressed-substrate")
                    .WithDeliveryItem("community.expandedproducts:catalyst-pack")
                    .WithOrderLimits(minimum: 100f, maximum: 1000f)
                    // S1API resolves this stable scene GUID when supplier runtime data starts.
                    .WithStashDeadDrop(LaundromatStashDeadDropGuid)
                    .WithRecommendationMessage("Dodgy Dave can sort you out with some specialist lab supplies.")
                    .WithUnlockHint("Dodgy Dave has three specialist lab supplies available. Ask him for a meeting.");

            });
    }

    protected override void OnCreated()
    {
        base.OnCreated();
        Appearance.Build();
        DodgyDaveUnlockManager.TryUnlock(this);
    }
}

internal static class DodgyDaveUnlockManager
{
    private static readonly FullRank RequiredRank = new(Rank.Enforcer, 5);
    private static bool _initialized;

    public static void Initialize()
    {
        if (_initialized) return;
        _initialized = true;
        LevelManager.OnRankUp += HandleRankUp;
        GameLifecycle.OnLoadComplete += TryUnlockLoadedDave;
    }

    public static void Shutdown()
    {
        if (!_initialized) return;
        _initialized = false;
        LevelManager.OnRankUp -= HandleRankUp;
        GameLifecycle.OnLoadComplete -= TryUnlockLoadedDave;
    }

    private static void HandleRankUp(FullRank previous, FullRank current)
    {
        if (!(current >= RequiredRank)) return;
        TryUnlockLoadedDave();
    }

    private static void TryUnlockLoadedDave()
    {
        if (!LevelManager.Exists || !(LevelManager.CurrentRank >= RequiredRank)) return;
        if (NPC.Get<DodgyDave>() is DodgyDave dave)
            TryUnlock(dave);
    }

    public static void TryUnlock(DodgyDave dave)
    {
        if (dave == null || !LevelManager.Exists || !(LevelManager.CurrentRank >= RequiredRank)) return;

        // Relationship unlock is the persistent one-time guard. It prevents Dave
        // from sending the introduction message again every time a save is loaded.
        if (dave.Relationship.IsUnlocked) return;

        try
        {
            if (!dave.Supplier.IsSupplier) return;
            dave.Supplier.Unlock();
            if (!dave.Relationship.IsUnlocked)
                dave.Relationship.Unlock(NPCRelationship.UnlockType.DirectApproach, notify: false);
            dave.Messaging.SendTextMessage(
                "Alright mate, Dodgy Dave here. Heard you've made Enforcer. I've got a few specialist supplies you won't find in the shops. Come meet me and I'll show you what I've got.");
            MelonLoader.MelonLogger.Msg("[Expanded Products] Dodgy Dave unlocked at Enforcer 5 and sent his introduction text.");
        }
        catch (Exception ex)
        {
            MelonLoader.MelonLogger.Warning("[Expanded Products] Could not unlock Dodgy Dave: " + ex.Message);
        }
    }
}
