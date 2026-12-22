namespace Fdp.Toolkit.Tkb.Domain
{
    /// <summary>
    /// ⭐ <c>CE-13025</c> (📄 docs/designs/modern-front/DESIGN_Drone_War_Behaviours.md §9.1 DW-8) — a type's CAMOUFLAGE (a ghillie suit, a cammo net): × on how long
    /// a DAYLIGHT camera or eye needs to recognise him while he keeps still (<c>Concealment.FactorOf</c>). Moving cancels it; a thermal camera ignores it.
    /// ⚠ Design value, to tune.
    /// </summary>
    [Fdp.Toolkit.Tkb.Attributes.TkbDescriptor("Gen.Camouflage")]
    public record CamouflageDto
    {
        /// <summary>× on the acquisition delay while still (1 = none).</summary>
        public float Factor { get; init; } = 2f;
    }
}
