using System.Collections.Concurrent;
using System.Numerics;

namespace Hrot.UI.Common.Map3D;

/// <summary>
/// ⭐ CE-4806 (docs/designs/training/DESIGN_Marksmanship_Training.md §5b U-1, U1-1) — the block shape of a paper-target STAND (the <see cref="DeviceKits"/> pattern): two wooden legs from the ground to the frame,
/// a thin wooden frame around the face, and the paper itself a thin pale box whose FRONT is the kit's local +X (the face plane convention of the scoring face, B2-1: the front is at <c>Length / 2</c>).
/// <para>Parts are fractions of the reference box: x = depth (<see cref="Depth"/>, the archery prop's own 0.3 m — a body drawn with another Length scales the depths with it), y = the face's width (centred),
/// z = the face's TOP height (<c>faceCentreZ + faceHeight / 2</c>, from the ground). The frame bars sit just OUTSIDE the face rectangle, so they reach a little beyond the box. The paper is
/// <see cref="ColourRole.Bone"/> — the one existing fixed near-white role (no white role exists). Cached per distinct (width, height, centre): asking again allocates nothing.</para>
/// </summary>
public static class TargetKits
{
    /// <summary>The reference depth (m) the x fractions are measured against.</summary>
    public const float Depth = 0.3f;
    /// <summary>The paper's thickness (m) and the frame's bar width / depth (m).</summary>
    public const float PaperThickness = 0.01f, FrameBar = 0.04f, FrameDepth = 0.04f, LegWidth = 0.06f, LegDepth = 0.06f;

    private static readonly ConcurrentDictionary<(float W, float H, float Z), ShapeKit> Cache = new();

    /// <summary>The reference box (m) the kit's fractions are of, for a face of <paramref name="faceWidth"/> × <paramref name="faceHeight"/> centred <paramref name="faceCentreZ"/> above the ground.</summary>
    public static Vector3 SizeOf(float faceWidth, float faceHeight, float faceCentreZ) => new(Depth, faceWidth, faceCentreZ + faceHeight / 2f);

    /// <summary>The stand of a face (cached; the same instance for the same numbers).</summary>
    public static ShapeKit Stand(float faceWidth, float faceHeight, float faceCentreZ)
        => Cache.TryGetValue((faceWidth, faceHeight, faceCentreZ), out var kit) ? kit : Cache.GetOrAdd((faceWidth, faceHeight, faceCentreZ), static k => Build(k.W, k.H, k.Z));

    private static ShapeKit Build(float w, float h, float z)
    {
        var s = SizeOf(w, h, z);
        float top = s.Z, bottom = z - h / 2f, f = FrameBar;
        KitPart B(float cx, float cy, float cz, float ex, float ey, float ez, ColourRole c)
            => new(PartShape.Box, new Vector3(cx / s.X, cy / s.Y, cz / s.Z), new Vector3(ex / s.X, ey / s.Y, ez / s.Z), c);
        float frontX = s.X / 2f;                                   // the front plane: local +X at Length / 2
        float paperX = frontX - PaperThickness / 2f, frameX = frontX - FrameDepth / 2f, legX = frontX - FrameDepth - LegDepth / 2f;   // the legs stand BEHIND the frame
        float legTop = MathF.Max(bottom + f, 0.1f);                // the legs reach the frame's lower bar (at least a hand's height)
        var parts = new[]
        {
            B(paperX, 0f, z, PaperThickness, w, h, ColourRole.Bone),                                         // the paper = the face
            B(frameX, 0f, top + f / 2f, FrameDepth, w + 2f * f, f, ColourRole.Wood),                         // the frame: top bar
            B(frameX, 0f, bottom - f / 2f, FrameDepth, w + 2f * f, f, ColourRole.Wood),                      // bottom bar
            B(frameX, -(w / 2f + f / 2f), z, FrameDepth, f, h, ColourRole.Wood),                             // left bar
            B(frameX, w / 2f + f / 2f, z, FrameDepth, f, h, ColourRole.Wood),                                // right bar
            B(legX, -w * 0.3f, legTop / 2f, LegDepth, LegWidth, legTop, ColourRole.Wood),                    // the legs, ground (z = 0) to the frame
            B(legX, w * 0.3f, legTop / 2f, LegDepth, LegWidth, legTop, ColourRole.Wood),
        };
        return new ShapeKit(parts, default);
    }
}
