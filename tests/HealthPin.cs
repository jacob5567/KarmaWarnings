using RoR2;
using UnityEngine;

namespace KarmaWarnings.Tests
{
    // Holds a body's health at a fraction every frame, for bodies that heal themselves back between the test's setting
    // and its check: SPEX regains about 1.5 of its 10 health within a quarter of a second on game 1.5.1. Host only.
    // Runs after the game's own FixedUpdate (where regeneration happens) and again before the mod reads in Update.
    [DefaultExecutionOrder(10000)]
    internal sealed class HealthPin : MonoBehaviour
    {
        public float Fraction = 1f;

        private HealthComponent health;

        private void Awake()
        {
            health = GetComponent<HealthComponent>();
        }

        private void FixedUpdate()
        {
            Pin();
        }

        private void Update()
        {
            Pin();
        }

        private void Pin()
        {
            if (health) health.Networkhealth = health.fullHealth * Fraction;
        }
    }
}
