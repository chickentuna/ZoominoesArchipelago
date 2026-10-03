using System.Globalization;
using ES3Internal;
using HarmonyLib;
using UnityEngine;

namespace ZoominoesArchipelago.Patches;

/// Fills holes in Easy Save's reference table.
///
/// Runs save their entities as ES3 reference ids, resolved through the scene's
/// ES3ReferenceMgr. An entity missing from that table (Armadillo, as shipped) is
/// handed a random id when the run is saved, which no later session can resolve, so
/// the tile comes back with null data and resuming the run ends in a game over.
///
/// Each missing entity is registered under an id derived from its GUID, so the id a
/// save records is the one every later session resolves.
[HarmonyPatch]
public static class ReferenceGapPatch
{
    [HarmonyPostfix]
    [HarmonyPatch(typeof(ES3ReferenceMgrBase), "Awake")]
    public static void Awake_Postfix(ES3ReferenceMgrBase __instance)
    {
        var added = 0;
        foreach (var entity in Resources.LoadAll<EntityData>("Data"))
        {
            if (__instance.Get(entity) != -1) continue;
            if (!TryStableId(entity.id, out var id) || __instance.Contains(id)) continue;

            __instance.Add(entity, id);
            added++;
            Plugin.Logger.LogInfo($"[refs] registered {entity.name} as {id}");
        }

        if (added > 0)
            Plugin.Logger.LogInfo($"[refs] {added} entities were missing from the save references");
    }

    /// The first half of the entity's GUID, read as a 64-bit id.
    public static bool TryStableId(string entityId, out long id)
    {
        id = 0;
        if (entityId == null || entityId.Length < 16) return false;
        if (!ulong.TryParse(entityId.Substring(0, 16), NumberStyles.HexNumber,
                CultureInfo.InvariantCulture, out var bits)) return false;
        id = unchecked((long)bits);
        return id != -1;
    }
}
