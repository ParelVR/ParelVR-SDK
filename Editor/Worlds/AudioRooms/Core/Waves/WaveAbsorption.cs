using System;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>Wall absorption and the boundary admittance of the wave grid, for a locally reacting wall of real impedance.</summary>
    public static class WaveAbsorption
    {
        const double HardestXi = 1e6, SoftestXi = 1.5672;
        const int Halvings = 60;

        /// <summary>Paris formula: what a wall of normalized admittance beta absorbs averaged over all angles of incidence.</summary>
        public static double RandomIncidence(double beta)
        {
            double xi = 1 / beta;
            return 8 / xi * (1 + 1 / (1 + xi) - 2 / xi * Math.Log(1 + xi));
        }

        /// <summary>
        /// The admittance whose random-incidence absorption is alpha (as rays and Sabine measure it), on the hard-wall side;
        /// alpha above the formula's peak of about 0.951 gives the peak's admittance.
        /// </summary>
        public static float BetaFromAbsorption(float alpha)
        {
            if (!(alpha > 0)) return 0f;
            double hard = HardestXi, soft = SoftestXi;
            for (int i = 0; i < Halvings; i++)
            {
                double mid = Math.Sqrt(hard * soft);
                if (RandomIncidence(1 / mid) < alpha) hard = mid;
                else soft = mid;
            }
            return (float)(1 / Math.Sqrt(hard * soft));
        }
    }
}
