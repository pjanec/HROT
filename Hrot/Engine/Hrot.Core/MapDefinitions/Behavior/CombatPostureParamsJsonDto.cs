using System.Numerics;
using System.Text.Json.Serialization;
using Fdp.Toolkit.Replication;
using Fdp.Toolkit.Behavior.Attributes;
using Fdp.Core;

namespace Hrot.Map.Definitions.Behavior
{
    /// <summary>
    /// ⭐ <c>CE-3160</c> (L4, R-266) — the authored contract of the library's <c>CombatPosture</c>: where to advance and how fast.
    /// Every other value is the behaviour's own default (📄 docs/DESIGN_Decision_Layer.md §3.3h). ⚠ The shape is the one every
    /// scenario already writes — <c>{"advance":{"Objective":[x,y,z],"Speed":3,"ArrivalRadius":5,"CooldownSeconds":1}}</c> — so the
    /// retired JSON tree's payloads load unchanged. A zero field keeps the default.
    /// </summary>
    [ParamsDto]   // CE-3185 (R-2000): a params DTO, listed by the one registry with its origin
    public struct CombatPostureParamsJsonDto
    {
        public const string BehaviorId = BehaviorNames.CombatPosture;

        /// <summary>The advance-and-attack leg.</summary>
        [JsonPropertyName("advance")]
        public CombatPostureAdvanceJsonDto Advance;

        /// <summary>⭐ AQ89 D (R-269) — the order is an ASSAULT: at a hidden enemy the unit closes to throw under its own fire when
        /// its OBEDIENCE allows (an ordinary soldier's does), instead of its own bravery deciding. Default false.</summary>
        [JsonPropertyName("assault")]
        public bool Assault;

        /// <summary>⭐ <c>CE-3170</c> (<c>docs/DESIGN_Entity_Control.md</c> C-5) — an ATTACK order's target: the unit fights THIS enemy
        /// (a nearer threat does not take over) and the posture succeeds when it is down. With no objective the advance closes on
        /// it. An <see cref="EntityRef"/>: picked on the map, remapped at scenario load; JSON is the bare network id. Default none.</summary>
        [JsonPropertyName("target")]
        public EntityLink Target;

        /// <summary>⭐ <c>CE-2297</c> LD-3e — a point he WATCHES toward (sim metres, Z up) while no threat and no sector of his own point his
        /// eyes; scanned ±30°. Zero = none. 📄 docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md §3.3a.</summary>
        [JsonPropertyName("watchTowards")]
        public PointLink WatchTowards;
        /// <summary>⭐ <c>CE-2297</c> slice 2a (R-2055) — he STAYS: nothing ends the posture by finishing (arriving, his target or his
        /// threat going down) — his eyes and his fight go on until a new order replaces it. A squad's Hold / Watch man is sent it.
        /// Default false: the posture ends when its winner does. 📄 docs/designs/look-direction/DESIGN_Look_Direction_And_FOV.md §3.3a.</summary>
        [JsonPropertyName("stay")]
        public bool Stay;
        /// <summary>⭐ <c>CE-13030</c> (D-16; Drone_War §6.2a) — he is his fireteam's SKY WATCHER: he keeps the <c>AirWatch</c> mark on (a drone is
        /// acquired after a quarter of the dwell) while he holds his post.</summary>
        [JsonPropertyName("skyWatch")]
        public bool SkyWatch;
        /// <summary>⭐ <c>CE-2275</c> D-2a (PC-14) — his POST: he takes cover only on it or his alternate. A squad defence sends it; none
        /// (radius 0) = anywhere. 📄 docs/designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md §8c D-2a.</summary>
        [JsonPropertyName("post")]
        public CombatPosturePostJsonDto Post;
    }

    /// <summary>⭐ <c>CE-2275</c> D-2a — the post of <see cref="CombatPostureParamsJsonDto"/>.</summary>
    public struct CombatPosturePostJsonDto
    {
        /// <summary>The post (sim metres, Z up).</summary>
        [JsonPropertyName("point")]
        public PointLink Point;

        /// <summary>His alternate post, when <see cref="HasAlternate"/>.</summary>
        [JsonPropertyName("alternate")]
        public PointLink Alternate;

        [JsonPropertyName("hasAlternate")]
        public bool HasAlternate;

        /// <summary>A hide point this close to <see cref="Point"/> is on his post (m); 0 = no post.</summary>
        [JsonPropertyName("radius")]
        public float Radius;

        /// <summary>A WINDOW post: he fights it the window way (prone under the sill, up at it); else a cover post.</summary>
        [JsonPropertyName("window")]
        public bool Window;

        /// <summary>⭐ D-2b (DA-6) — a SET-BACK window post: he hides among set-back points (1.5–2.5 m inside), never at the sill.</summary>
        [JsonPropertyName("setBack")]
        public bool SetBack;

        /// <summary>⭐ D-2g (DA-5, DA-22) — a ROOF post: prone behind the parapet, up to the point's stance (crouched) to fire over it.</summary>
        [JsonPropertyName("roof")]
        public bool Roof;
        /// <summary>⭐ D-13 (CE-4666) — an OPEN post (a squad's dispersal spot, no cover in reach): he lies PRONE on it and returns fire from
        /// there, whatever the fight's decision. Default false.</summary>
        [JsonPropertyName("open")]
        public bool Open;
        /// <summary>⭐ CE-13040 (VT-4) — the post is a FIGHTING POSITION (a trench's bay, a foxhole): his move there may climb in.</summary>
        [JsonPropertyName("hole")]
        public bool Hole;

        /// <summary>⭐ D-2l (DA-77…DA-84, R-2059) — a FRAME post: he stands beside the window frame behind the wall at
        /// <see cref="Point"/> (one of <see cref="FrameA"/> / <see cref="FrameB"/>) and leans out toward <see cref="Opening"/> to watch
        /// and to fire.</summary>
        [JsonPropertyName("frame")]
        public bool Frame;

        /// <summary>The window's two frame points (beside each edge, inside the wall) and the opening's centre (sim metres).</summary>
        [JsonPropertyName("frameA")]
        public PointLink FrameA;

        [JsonPropertyName("frameB")]
        public PointLink FrameB;

        [JsonPropertyName("opening")]
        public PointLink Opening;
    }

    /// <summary>⭐ <c>CE-3160</c> — the advance of <see cref="CombatPostureParamsJsonDto"/>.</summary>
    public struct CombatPostureAdvanceJsonDto
    {
        /// <summary>Where to advance to (sim metres, Z up).</summary>
        [JsonPropertyName("Objective")]
        public PointLink Objective;

        /// <summary>The asked speed (m/s); 0 = 3. The body's stance caps it (AQ88).</summary>
        [JsonPropertyName("Speed")]
        public float Speed;

        /// <summary>How close counts as arrived (m); 0 = 5.</summary>
        [JsonPropertyName("ArrivalRadius")]
        public float ArrivalRadius;

        /// <summary>Seconds between shots while advancing; 0 = 1.</summary>
        [JsonPropertyName("CooldownSeconds")]
        public float CooldownSeconds;

        /// <summary>⭐ <c>CE-2549</c> (R-2161) — a HOLD WHERE HE STANDS (the objective is his own spot when it was given, not a place to go):
        /// when the task resumes after one of his own reactions moved him (a break, a crawl to cover), he holds where he is now instead of
        /// walking back. ⛔ No effect with a post (a posted man goes back to his post).</summary>
        [JsonPropertyName("Here")]
        public bool Here;
    }
}
