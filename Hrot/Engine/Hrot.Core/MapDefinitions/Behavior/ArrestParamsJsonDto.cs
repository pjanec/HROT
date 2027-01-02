using System.Text.Json.Serialization;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐⭐ <c>CE-13375</c> (📄 docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md § CE-13375, the API for E3) — the authored contract of <c>Arrest</c>.
    /// </summary>
    [ParamsDto]
    public struct ArrestParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.Arrest;

        /// <summary>The police car he came in and takes the prisoner away in (an entity).</summary>
        [JsonPropertyName("vehicle")]
        public Fdp.Toolkit.Replication.EntityLink Vehicle;

        /// <summary>Where the call is: local metres (<c>[x, y, z]</c>) or an entity. Unset ⇒ where he stands.</summary>
        [JsonPropertyName("scene")]
        public Fdp.Toolkit.Replication.PointLink Scene;

        /// <summary>Whom to arrest; unset ⇒ the man in custody nearest the scene (30 m).</summary>
        [JsonPropertyName("suspect")]
        public Fdp.Toolkit.Replication.EntityLink Suspect;

        /// <summary>⭐ <c>CE-13381</c> — the suspect is at large: look for him round the scene, run after him, then arrest him.</summary>
        [JsonPropertyName("hunt")]
        public bool Hunt;

        /// <summary>⭐ <c>CE-13396</c> — what the caller said he looks like (<c>SuspectLook</c>, one number); 0 = nothing. He stops the first man who looks like that, and lets him go when he has nothing on him.</summary>
        [JsonPropertyName("look")]
        public uint Look;

        /// <summary>⭐ <c>CE-3945</c> — the call was a robbery of a bag: only somebody's bag proves the man; a lookalike with just a weapon is held for it and the hunt goes on. APPENDED.</summary>
        [JsonPropertyName("bag")]
        public bool Bag;

        /// <summary>⭐ <c>CE-13491</c> — the STOLEN CAR the caller told of: standing near, it is the first place he looks, and whoever sits in it is taken out of it. APPENDED.</summary>
        [JsonPropertyName("car")]
        public Fdp.Toolkit.Replication.EntityLink Car;
    }
}
