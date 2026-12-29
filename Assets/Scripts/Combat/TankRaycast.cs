using UnityEngine;

// Общий луч для прицела, снарядов и зрения врагов: не замечает танк, который его пустил.
public static class TankRaycast
{
    private static readonly RaycastHit[] Hits = new RaycastHit[32];

    public static bool Cast(Vector3 origin, Vector3 direction, float distance, Transform ignoreRoot, out RaycastHit nearest)
    {
        nearest = default;
        bool found = false;
        int count = Physics.RaycastNonAlloc(origin, direction, Hits, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        for (int i = 0; i < count; i++)
        {
            if (ignoreRoot != null && Hits[i].transform.IsChildOf(ignoreRoot)) continue;
            if (found && Hits[i].distance >= nearest.distance) continue;
            nearest = Hits[i];
            found = true;
        }
        return found;
    }
}
