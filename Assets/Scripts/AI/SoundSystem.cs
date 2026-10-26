using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lightweight event-driven sound system.
/// Guards register/unregister themselves; any script can call
/// <see cref="MakeNoise"/> to alert nearby guards.
/// </summary>
public static class SoundSystem
{
    private static readonly List<Guard> guards = new List<Guard>();

    public static void RegisterGuard(Guard guard)
    {
        if (!guards.Contains(guard))
            guards.Add(guard);
    }

    public static void UnregisterGuard(Guard guard)
    {
        guards.Remove(guard);
    }

    /// <summary>
    /// Emit a noise at <paramref name="position"/> with the given
    /// <paramref name="radius"/>. Every registered guard whose hearing
    /// range overlaps the noise radius will be notified.
    /// </summary>
    /// <param name="position">World-space origin of the sound.</param>
    /// <param name="radius">How far the sound travels in metres.</param>
    /// <param name="instigator">
    /// Optional GameObject that caused the noise (e.g. the player).
    /// Guards can use this to ignore sounds they made themselves.
    /// </param>
    public static void MakeNoise(Vector3 position, float radius, GameObject instigator = null)
    {
        for (int i = guards.Count - 1; i >= 0; i--)
        {
            Guard guard = guards[i];
            if (guard == null) { guards.RemoveAt(i); continue; }

            // Skip if the guard itself is the instigator
            if (instigator != null && guard.gameObject == instigator) continue;

            guard.OnHearNoise(position, radius);
        }
    }
}
