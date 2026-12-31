using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐ <c>CE-13378</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md §13) — the authored contract of <c>StreetFight</c>.</summary>
    [ParamsDto]
    public struct StreetFightParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.StreetFight;

        /// <summary>The man he quarrels with (an entity); he needs the same order, naming this one.</summary>
        [JsonPropertyName("opponent")]
        public Fdp.Toolkit.Replication.EntityLink Opponent;

        /// <summary>He keeps on when the police tell them to stop.</summary>
        [JsonPropertyName("stubborn")]
        public bool Stubborn;

        /// <summary>⭐ <c>CE-13405</c> — seconds of argument (talk, then yelling and pointing) before the fists; 0 (the default) = none.</summary>
        [JsonPropertyName("quarrel")]
        public float Quarrel;

        /// <summary>⭐ <c>CE-13405</c> — false: the argument never comes to blows, they part when it is over (absent = true).</summary>
        [JsonPropertyName("blows")]
        public bool? Blows;
    }
}
