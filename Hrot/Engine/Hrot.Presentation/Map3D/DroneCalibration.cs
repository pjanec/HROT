using System;
using Fdp.Toolkit.Vis2D.Abstractions;

namespace Hrot.UI.Common.Map3D
{
    /// <summary>
    /// ⭐ CE-2514 (DT-4, drone design §8 D4) — the CALIBRATION capture of the D4 page: with the sticks at rest <see cref="Begin"/> takes the centre of each of the four assigned axes, while the trainee
    /// sweeps every stick to its ends <see cref="Sample"/> keeps the extremes, and <see cref="Finish"/> stores centre and ends into a new <see cref="DroneControlSettings"/> (the assignment, reversal and
    /// deadzone are the page's own and are kept). An axis whose end was not reached by at least <see cref="MinReach"/> keeps its previous end (the page says which — <see cref="NotSwept"/>). Reads only
    /// the one input seam (<see cref="IInputProvider.GamepadAxisRaw"/>); 0 B per sample.
    /// </summary>
    public sealed class DroneCalibration
    {
        /// <summary>How far from the centre an end must have been pushed to count as swept (raw units).</summary>
        public const float MinReach = 0.3f;

        private readonly float[] _centre = new float[4], _min = new float[4], _max = new float[4];
        private readonly int[] _index = new int[4];

        public bool Active { get; private set; }

        /// <summary>The raw value each axis rests at (valid while <see cref="Active"/>).</summary>
        public ReadOnlySpan<float> Centre => _centre;

        public void Begin(DroneControlSettings settings, IInputProvider input)
        {
            for (int i = 0; i < 4; i++)
            {
                _index[i] = settings.Axes[i].Index;
                float v = input.GamepadAxisRaw(_index[i]);
                _centre[i] = _min[i] = _max[i] = v;
            }
            Active = true;
        }

        public void Sample(IInputProvider input)
        {
            if (!Active) return;
            for (int i = 0; i < 4; i++)
            {
                float v = input.GamepadAxisRaw(_index[i]);
                if (v < _min[i]) _min[i] = v;
                if (v > _max[i]) _max[i] = v;
            }
        }

        /// <summary>Whether axis <paramref name="i"/>'s low / high end has been pushed far enough since <see cref="Begin"/>.</summary>
        public bool SweptLow(int i) => _centre[i] - _min[i] >= MinReach;
        /// <inheritdoc cref="SweptLow"/>
        public bool SweptHigh(int i) => _max[i] - _centre[i] >= MinReach;

        /// <summary>How many of the 8 ends (4 axes × 2) are still unswept.</summary>
        public int NotSwept { get { int n = 0; for (int i = 0; i < 4; i++) { if (!SweptLow(i)) n++; if (!SweptHigh(i)) n++; } return n; } }

        /// <summary>The settings with the captured centres and ends, stamped <paramref name="utcNow"/>; ends not swept keep their old value. Ends the capture.</summary>
        public DroneControlSettings Finish(DroneControlSettings settings, string utcNow)
        {
            var axes = new DroneAxisCalibration[4];
            for (int i = 0; i < 4; i++)
                axes[i] = settings.Axes[i] with
                {
                    Centre = _centre[i],
                    Min = SweptLow(i) ? _min[i] : settings.Axes[i].Min,
                    Max = SweptHigh(i) ? _max[i] : settings.Axes[i].Max,
                };
            Active = false;
            return settings with { Axes = axes, CalibratedUtc = utcNow };
        }

        public void Cancel() => Active = false;
    }
}
