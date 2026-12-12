using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>T60 from energy bins: the Schroeder backward integral in dB, with a least-squares line from -5 to -25 dB.</summary>
    internal static class WaveDecay
    {
        const double FitFromDb = -5, FitToDb = -25;

        /// <summary>NaN when the curve never reaches -25 dB or does not fall.</summary>
        internal static float T60(double[] bins, double binSeconds)
        {
            var curve = Schroeder(bins);
            if (curve == null) return float.NaN;
            int first = FirstAtOrBelow(curve, FitFromDb), end = FirstAtOrBelow(curve, FitToDb);
            if (end < 0 || end - first < 2) return float.NaN;
            double slope = Slope(curve, first, end) / binSeconds;
            return slope < 0 ? (float)(-60 / slope) : float.NaN;
        }

        /// <summary>Per bin: the energy from that bin on, in dB of the total; null without energy.</summary>
        static double[] Schroeder(double[] bins)
        {
            var curve = new double[bins.Length];
            double tail = 0;
            for (int k = bins.Length - 1; k >= 0; k--)
            {
                tail += bins[k];
                curve[k] = tail;
            }
            double total = curve[0];
            if (!(total > 0)) return null;
            for (int k = 0; k < curve.Length; k++) curve[k] = 10 * Math.Log10(curve[k] / total);
            return curve;
        }

        static int FirstAtOrBelow(double[] curve, double db)
        {
            for (int k = 0; k < curve.Length; k++)
                if (curve[k] <= db) return k;
            return -1;
        }

        /// <summary>Least-squares slope in dB per bin over bins first..end-1.</summary>
        static double Slope(double[] curve, int first, int end)
        {
            double n = end - first, sumX = 0, sumY = 0, sumXX = 0, sumXY = 0;
            for (int k = first; k < end; k++)
            {
                sumX += k;
                sumY += curve[k];
                sumXX += (double)k * k;
                sumXY += k * curve[k];
            }
            return (n * sumXY - sumX * sumY) / (n * sumXX - sumX * sumX);
        }
    }
}
