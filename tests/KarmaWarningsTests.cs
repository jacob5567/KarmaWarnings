using System.Collections;
using System.Collections.Generic;
using ModTestRunner;
using RoR2;

namespace KarmaWarnings.Tests
{
    // The KarmaWarnings scenarios, and what the runner needs to know about the mod: when they can run, when a stage is
    // ready, what to put back, and what the mod saw at a failure.
    internal sealed class KarmaWarningsTests : ModTests
    {
        public override string Name => KarmaWarningsPlugin.PluginName;

        // One suite per feature, each from its file.
        public override IEnumerable<Suite> Suites()
        {
            yield return new Suite("gates", KarmaGateScenarios.All());
            yield return new Suite("portals", PortalScenarios.All());
            yield return new Suite("items", ItemScenarios.All());
            yield return new Suite("teleporter", TeleporterScenarios.All());
            yield return new Suite("shrines", ShrineScenarios.All());
            yield return new Suite("combat", CombatScenarios.All());
            yield return new Suite("places", FixedPlaceScenarios.All());
            yield return new Suite("mithrix", MithrixPreviewScenarios.All());
            yield return new Suite("earning", EarningScenarios.All());
        }

        // The run's own Karma setting, put back by Finish; null until the suite turns Karma on.
        private bool? runKarmaEnabled;

        public override string Precondition(Scenario scenario)
        {
            KarmaManager manager = KarmaManager.instance;
            if (!manager) return "no Karma manager";

            // Karma is now a lobby rule in every mode and automated runs don't pin it, so the suite turns it on itself
            // (host only). The game sets up its triggers in KarmaManager.OnEnable, before Start applies the rule, so
            // they're already in the run; only the enabled flag needs changing.
            if (!manager.NetworkisKarmaEnabled)
            {
                runKarmaEnabled = runKarmaEnabled ?? false;
                manager.NetworkisKarmaEnabled = true;
            }

            // TryGetKarma is also false at the maximum, which has the Karma it read in the out value.
            if (!KarmaGate.TryGetKarma(out int karma) && karma < KarmaManager.maxKarma) return "Karma is off for this run";

            PluginConfig settings = KarmaWarningsPlugin.Settings;
            if (!settings.Enabled.Value) return "Enabled is off in the KarmaWarnings config";
            if (settings.DebugAlwaysShow.Value) return "DebugAlwaysShow is on in the KarmaWarnings config";

            if (scenario is KarmaScenario karmaScenario)
            {
                foreach (string id in karmaScenario.Triggers)
                {
                    if (KarmaTriggers.FindInRun(id) == null) return $"{id} is not in this run";
                    if (KarmaTriggerState.IsEarned(id)) return $"{id} is already earned";
                }
            }
            return null;
        }

        // The banner is read through the HUD controller, which attaches a little after the stage loads.
        public override bool Ready()
        {
            return KarmaWarningsChecks.Controller != null;
        }

        public override IEnumerator Cleanup(Harness h)
        {
            h.Cmd($"{Commands.KarmaCommand} 0");
            yield break;
        }

        public override IEnumerator Finish(Harness h)
        {
            if (runKarmaEnabled.HasValue && KarmaManager.instance)
            {
                KarmaManager.instance.NetworkisKarmaEnabled = runKarmaEnabled.Value;
            }
            runKarmaEnabled = null;
            yield break;
        }

        // The mod's F8 line for this HUD, which names the aimed-at object, the exit and the fight checks.
        public override string Diagnose()
        {
            KarmaWarningsController controller = KarmaWarningsChecks.Controller;
            return controller != null ? controller.Describe() : null;
        }
    }
}
