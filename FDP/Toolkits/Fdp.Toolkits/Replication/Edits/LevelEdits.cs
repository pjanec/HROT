using System.Globalization;

namespace Fdp.Toolkit.Replication.Edits
{
    /// <summary>
    /// ⭐ CE-4961 (LC-34, 📄 docs/DESIGN_Add_Entity_Picker.md D6c) — how a node that does not own a unit's POSITION asks its owner to move him to a level of the building he stands in:
    /// the JSON patch <c>{"$level":n}</c> on the existing attribute-change request, intercepted by the owner's <c>UpdateEntityAttributeRequestSystem</c> (the <see cref="ReviveEdits"/> shape).
    /// ⛔ No new wire type. The work is <c>SpawnLevels.MoveToLevel</c>, the ONE body, on either path.
    /// </summary>
    public static class LevelEdits
    {
        /// <summary>The patch key the owner's request system intercepts.</summary>
        public const string PatchKey = "$level";

        /// <summary>The patch a non-owner sends for <paramref name="level"/> (0 = ground, +n above, −n below).</summary>
        public static string Patch(int level) => "{\"" + PatchKey + "\":" + level.ToString(CultureInfo.InvariantCulture) + "}";
    }
}
