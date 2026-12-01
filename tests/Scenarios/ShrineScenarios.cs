using System.Collections;
using System.Collections.Generic;
using ModTestRunner;
using RoR2;

namespace KarmaWarnings.Tests
{
    // Interactables that commit the player to a milestone: the Shrine of Descent, the Halcyon Shrine and the Legendary Chest.
    internal static class ShrineScenarios
    {
        // Enough for any shrine's price.
        private const int Money = 100000;
        // The shrine takes a moment to open before its second press counts.
        private const float ShrineOpeningSeconds = 3f;
        private const int InteractionsWhenDraining = 2;
        private const float ShrineUsableTimeout = 30f;

        public static IEnumerable<Scenario> All()
        {
            yield return new KarmaScenario(2, "descent_unused_warns", Stages.TitanicPlains,
                new[] { KarmaTriggers.SurviveMajorCatastrophe }, DescentUnused);
            yield return new KarmaScenario(2, "halcyon_idle_warns", Stages.TitanicPlains,
                new[] { KarmaTriggers.CompleteHalcyonShrine }, HalcyonIdle);
            yield return new KarmaScenario(2, "halcyon_draining_gives_advice", Stages.TitanicPlains,
                new[] { KarmaTriggers.CompleteHalcyonShrine }, HalcyonDraining);
            // The shrine changes the stage's teleporter for good, so it goes last in the stage.
            yield return new KarmaScenario(2, "descent_used_then_teleporter_warns", Stages.TitanicPlains,
                new[] { KarmaTriggers.SurviveMajorCatastrophe }, DescentUsed);
            yield return new KarmaScenario(2, "spawned_legendary_chest_silent", Stages.AbyssalDepths,
                new[] { KarmaTriggers.OpenHiddenGoldChest }, SpawnedChestSilent);
        }

        private static IEnumerator DescentUnused(Harness h)
        {
            ShrineCatastropheBehavior shrine = h.SpawnPrefab<ShrineCatastropheBehavior>(GameNames.DescentShrinePrefab);
            yield return h.StandBefore(shrine.gameObject);
            yield return h.ExpectWarning(Texts.Catastrophe);
        }

        // After the shrine is used it is silent itself, and the teleporter takes over the warning until it is charged.
        private static IEnumerator DescentUsed(Harness h)
        {
            TeleporterInteraction teleporter = TeleporterScenarios.Teleporter(h);
            ShrineCatastropheBehavior shrine = h.SpawnPrefab<ShrineCatastropheBehavior>(GameNames.DescentShrinePrefab);
            h.Cmd($"{Commands.GiveMoney} {Money}");
            PurchaseInteraction purchase = shrine.GetComponent<PurchaseInteraction>();
            yield return h.Interact(shrine.gameObject);
            yield return h.Until(() => purchase && !purchase.available, "the Shrine of Descent to be used");

            yield return h.StandBefore(shrine.gameObject);
            yield return h.ExpectNoWarning();
            yield return h.StandBefore(teleporter.gameObject);
            yield return h.ExpectWarning(Texts.Catastrophe);
        }

        private static IEnumerator HalcyonIdle(Harness h)
        {
            HalcyoniteShrineInteractable shrine = null;
            yield return h.Spawned<HalcyoniteShrineInteractable>($"{Commands.SpawnInteractable} {GameNames.HalcyonShrineCard}", found => shrine = found);
            yield return h.StandBefore(shrine.gameObject);
            yield return h.ExpectWarning(Texts.Halcyonite);
        }

        // Also used by MithrixPreviewScenarios.
        public static IEnumerator HalcyonDraining(Harness h)
        {
            HalcyoniteShrineInteractable shrine = null;
            yield return h.Spawned<HalcyoniteShrineInteractable>($"{Commands.SpawnInteractable} {GameNames.HalcyonShrineCard}", found => shrine = found);
            h.Cmd($"{Commands.GiveMoney} {Money}");
            yield return h.Interact(shrine.gameObject);
            yield return h.Wait(ShrineOpeningSeconds);
            yield return h.Interact(shrine.gameObject);
            yield return h.Until(() => shrine.interactions >= InteractionsWhenDraining, "the shrine to start draining");
            // Right after the second press the shrine can't be used for a while, so the game shows no prompt for it and the
            // advice can't show either. Wait until it can be pressed again, then face it, since the press can leave the
            // crosshair off it.
            PurchaseInteraction purchase = shrine.GetComponent<PurchaseInteraction>();
            yield return h.Until(() => purchase && purchase.available, "the draining shrine to be usable again", ShrineUsableTimeout);
            yield return h.StandBefore(shrine.gameObject);
            yield return h.ExpectAdvice(Texts.HalcyonAdvice);
        }

        // The same chest model, spawned by a command, isn't part of the stage file, so it isn't the Karma chest.
        private static IEnumerator SpawnedChestSilent(Harness h)
        {
            PurchaseInteraction chest = null;
            yield return h.Spawned<PurchaseInteraction>($"{Commands.SpawnInteractable} {GameNames.LegendaryChestCard}", found => chest = found);
            yield return h.StandBefore(chest.gameObject);
            yield return h.ExpectNoWarning();
        }
    }
}
