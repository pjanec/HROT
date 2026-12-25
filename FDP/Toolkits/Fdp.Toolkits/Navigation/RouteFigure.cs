// Its own file on purpose: the IDL generator puts a file's enums into one scope, where RouteHold.None and RouteFigure.None collide.
namespace Fdp.Toolkit.Navigation
{
    /// <summary>⭐ CE-19000 (docs/designs/air-show/DESIGN_Air_Show.md §4) — the aerobatic figure a PLANE flies from a waypoint on (others fly past it). Its size (<c>FigureSizeM</c>, 0 = by its speed): a loop's height — also the Immelmann's, split-S's, half Cuban's and
    /// burst's circle —, the heart's height from its tip, which is some 390 m past the waypoint, a barrel roll's height, the length of an aileron roll or of the flight on edge or inverted. Its angle (<c>FigureAngleDeg</c>): the side of a knife edge (its sign) or the direction a burst leaves in.</summary>
    public enum RouteFigure : byte { None = 0, AileronRoll = 1, BarrelRoll = 2, Loop = 3, Immelmann = 4, SplitS = 5, HalfCuban = 6, KnifeEdge = 7, Inverted = 8, Burst = 9, HalfHeart = 10 }

    /// <summary>⭐ CE-19000 — what an aircraft's coloured smoke does at a waypoint: nothing, off, or on (<c>SmokeRgba</c> 0xRRGGBBAA, 0 = the aircraft's own colour).</summary>
    public enum RouteSmoke : byte { Keep = 0, Off = 1, On = 2 }
}
