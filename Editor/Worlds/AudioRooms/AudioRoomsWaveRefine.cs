using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEngine;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// The optional wave pass: re-measures the low band of each indoor zone with a wave simulation (bass bends round
    /// doorways that rays pass straight by) and corrects the baked data. A zone's low decay is taken as simulated; each
    /// opening's low coupling is scaled by how much more (or less) bass reached the next room than the ray-measured
    /// rooms predict (between indoor rooms only).
    /// </summary>
    internal static class AudioRoomsWaveRefine
    {
        private const float MinDecay = 0.05f, MaxDecay = 12f;

        /// <summary>Runs the wave pass and corrects <paramref name="data"/>; returns a line for the bake report.</summary>
        internal static string Apply(AudioRoomsFind found, ParelAudioRoomsData data)
        {
            ParelAudioRoomsSettings.Waves waves = found.Settings.waves;
            WaveZoneResult[] results;
            try
            {
                results = WavePass.Run(found.Space, found.Zoning, waves, Skip(data), Beta(data), Duration(data, waves),
                    (done, total) => UnityEditor.EditorUtility.DisplayProgressBar("Finding 3D Audio Rooms", $"Bass with waves: room {done} of {total}", (float)done / Mathf.Max(1, total)));
            }
            finally
            {
                UnityEditor.EditorUtility.ClearProgressBar();
            }

            float[][] predicted = Predicted(data, results);
            int refined = 0;
            var factors = new List<float>[data.openings.Length];
            for (int z = 0; z < results.Length; z++)
            {
                if (results[z] == null) continue;
                refined++;
                Decay(data, z, results[z].Decay);
                Factors(data, z, results[z].EnergyByZone, predicted[z], factors, waves);
            }

            for (int o = 0; o < factors.Length; o++)
                if (factors[o] != null) data.openings[o].coupling.low *= Mean(factors[o]);
            return $" Wave pass: {refined} of {data.zones.Length} rooms.";
        }

        private static bool[] Skip(ParelAudioRoomsData data) => System.Array.ConvertAll(data.zones, z => z.outdoors);

        private static float[] Beta(ParelAudioRoomsData data) => System.Array.ConvertAll(data.zones, z =>
            WaveAbsorption.BetaFromAbsorption(Mathf.Clamp(z.absorptionArea.low / Mathf.Max(z.surface, 0.01f), 0.01f, 0.95f)));

        private static float[] Duration(ParelAudioRoomsData data, ParelAudioRoomsSettings.Waves waves) =>
            System.Array.ConvertAll(data.zones, z => Mathf.Min(waves.longestRun, waves.runPerEcho * z.decaySeconds.low));

        /// <summary>Per zone simulated: the low-band energy of every zone from a sound in it, by the ray-measured rooms.</summary>
        private static float[][] Predicted(ParelAudioRoomsData data, WaveZoneResult[] results)
        {
            var energy = new ParelAudioRoomsEnergy(data);
            energy.Rebuild(null);
            var predicted = new float[results.Length][];
            for (int z = 0; z < results.Length; z++)
                if (results[z] != null) predicted[z] = (float[])energy.From(z).Clone();
            return predicted;
        }

        private static void Decay(ParelAudioRoomsData data, int z, float seconds)
        {
            if (float.IsNaN(seconds) || seconds <= 0f) return;
            float t = Mathf.Clamp(seconds, MinDecay, MaxDecay);
            data.zones[z].decaySeconds.low = t;
            data.zones[z].absorptionArea.low = 0.161f * data.zones[z].volume / t;
        }

        /// <summary>
        /// For each opening of zone z to another indoor zone: simulated over predicted share of bass reaching that zone.
        /// Outdoors is left as rays measured it: its level is an average over open air the wave grid only grazes.
        /// </summary>
        private static void Factors(ParelAudioRoomsData data, int z, float[] simulated, float[] predicted, List<float>[] factors,
            ParelAudioRoomsSettings.Waves waves)
        {
            float simulatedHere = simulated[z], predictedHere = predicted[z];
            if (!(simulatedHere > 0f) || !(predictedHere > 0f)) return;
            for (int o = 0; o < data.openings.Length; o++)
            {
                int other = data.openings[o].a == z ? data.openings[o].b : data.openings[o].b == z ? data.openings[o].a : -1;
                if (other < 0 || data.zones[other].outdoors || !(simulated[other] > 0f) || !(predicted[other] > 0f)) continue;
                float factor = simulated[other] / simulatedHere / (predicted[other] / predictedHere);
                (factors[o] ??= new List<float>()).Add(Mathf.Clamp(factor, waves.leastFactor, waves.mostFactor));
            }
        }

        private static float Mean(List<float> values)
        {
            float sum = 0f;
            foreach (float v in values) sum += v;
            return sum / values.Count;
        }
    }
}
