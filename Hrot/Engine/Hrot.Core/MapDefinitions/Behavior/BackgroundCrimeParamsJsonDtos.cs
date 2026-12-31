using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>⭐⭐ <c>CE-13396</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md, E18) — the authored contract of <c>BackgroundCrimes</c>. Every field unset ⇒ its default.</summary>
    [ParamsDto]
    public struct BackgroundCrimesParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.BackgroundCrimes;

        /// <summary>How far round the marker its people and cars are looked for (m); 0 = 200.</summary>
        [JsonPropertyName("radiusM")]
        public float RadiusM;

        /// <summary>Crimes an hour by day; 0 = 1.</summary>
        [JsonPropertyName("crimesPerHour")]
        public float CrimesPerHour;

        /// <summary>How many times more by night (the sun is down); 0 = 2.</summary>
        [JsonPropertyName("nightFactor")]
        public float NightFactor;

        /// <summary>At most this many, 0 = no limit.</summary>
        [JsonPropertyName("atMost")]
        public int AtMost;

        /// <summary>No muggings here.</summary>
        [JsonPropertyName("noMuggings")]
        public bool NoMuggings;

        /// <summary>No cars taken here.</summary>
        [JsonPropertyName("noCarThefts")]
        public bool NoCarThefts;

        /// <summary>Another number, another run of the same place.</summary>
        [JsonPropertyName("seed")]
        public int Seed;
    }

    /// <summary>⭐ <c>CE-13396</c> — the authored contract of <c>StealCar</c>.</summary>
    [ParamsDto]
    public struct StealCarParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.StealCar;

        /// <summary>The parked car.</summary>
        [JsonPropertyName("car")]
        public Fdp.Toolkit.Replication.EntityLink Car;

        /// <summary>Where he drives it.</summary>
        [JsonPropertyName("away")]
        public Fdp.Toolkit.Replication.PointLink Away;

        /// <summary>⭐ <c>CE-13410</c> — somebody sits in it: he pulls the driver out. Off: he leaves an occupied car alone.</summary>
        [JsonPropertyName("carjack")]
        public bool Carjack;
    }
}
