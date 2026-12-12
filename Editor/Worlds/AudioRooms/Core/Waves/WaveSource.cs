using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The source signal: the time derivative of a Gaussian. It adds no net pressure, which matters because a constant
    /// left in a closed room never decays. Its spectrum f exp(-f^2 / 2 fp^2) is 20 dB under its peak at the cutoff.
    /// </summary>
    internal static class WaveSource
    {
        /// <summary>The spectrum is 20 dB below its peak at 2.76 times the peak frequency fp = 1 / (2 pi sigma).</summary>
        const double CutoffOverPeak = 2.76;

        const double HalfLengthInSigmas = 5;

        internal static float[] Pulse(float cutoffHz, double timeStep)
        {
            double sigma = CutoffOverPeak / (2 * Math.PI * cutoffHz);
            int half = (int)Math.Ceiling(HalfLengthInSigmas * sigma / timeStep);
            var pulse = new float[2 * half + 1];
            for (int n = 0; n < pulse.Length; n++)
            {
                double u = (n - half) * timeStep / sigma;
                pulse[n] = (float)(-u * Math.Exp(-u * u / 2));
            }
            return pulse;
        }
    }
}
