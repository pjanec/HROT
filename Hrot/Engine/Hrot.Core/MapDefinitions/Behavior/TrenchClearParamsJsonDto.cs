using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-13049</c> / <c>CE-13018</c> — the authored contract of a squad commander's <c>TrenchClear</c>: the squad gets into the trench the target holds
    /// (the bays round it asked of the terrain, a grenade before entry, the jump in) and — once CE-13043 lands — clears it corner by corner.
    /// No target ⇒ the squad's top identified contact. A zero field keeps its default. 📄 docs/designs/modern-front/DESIGN_Trench_Fighting.md §4, §4a.
    /// </summary>
    [ParamsDto]   // CE-3185 (R-2000): a params DTO, listed by the one registry with its origin
    public struct TrenchClearParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.TrenchClear;

        /// <summary>The enemy whose trench is assaulted; none ⇒ the squad's top identified contact.</summary>
        [JsonPropertyName("Target")]
        public Fdp.Toolkit.Replication.EntityLink Target;

        /// <summary>The members' asked speed (m/s); 0 = 3.</summary>
        [JsonPropertyName("Speed")]
        public float Speed;
    }
}
