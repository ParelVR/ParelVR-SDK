using System;
using System.Collections.Generic;
using ParelVR.WorldSDK;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ParelVR.SDK.Worlds.AudioRooms
{
    /// <summary>
    /// Finds a scene's rooms by simulation: finds where players can be, shapes the air round them in fine detail, listens
    /// from many points to split it into zones, then lets sound loose in each zone to measure it. See
    /// docs/audio-rooms-ray-bake.md.
    /// </summary>
    internal sealed class AudioRoomsFind
    {
        private const float Margin = 0.5f, GroundDetail = 1f / 2000f;
        private const string Title = "Finding 3D Audio Rooms";

        internal ParelAudioRoomsSettings Settings;
        internal Bounds Area;
        internal RoomSpace Space;
        internal RoomZoning Zoning;
        internal AudioRoomsMeasure Measured;
        internal bool[] OpenProbes, DeepProbes;
        internal string Warning = "";
        internal string Times = "";

        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();

        internal static AudioRoomsFind Run(Scene scene, List<ParelRaycastAudio> owners, List<ParelAudioRoom> rooms, ParelAudioRoomsSettings settings)
        {
            ParelRaycastAudioEngine.ForgetMaterials();
            var found = new AudioRoomsFind { Settings = settings };
            try
            {
                using AudioRoomsGeometry geometry = AudioRoomsGeometry.Copy(scene, AudioRoomsArea.Mask(owners), settings);
                found.Steps(geometry, AudioRoomsArea.Starts(scene), owners, rooms);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return found;
        }

        private void Steps(AudioRoomsGeometry geometry, List<Vector3> starts, List<ParelRaycastAudio> owners, List<ParelAudioRoom> rooms)
        {
            ParelAudioRoomsSettings s = Settings;
            var tracer = new AudioRoomsTracer(geometry, s.rays);
            var queries = new AudioRoomsSpaceQueries(geometry, s);
            Progress("Finding where players can be", 0.02f);
            Bounds region = AudioRoomsArea.ScanRegion(geometry, starts, owners, rooms, s.players.searchReach);
            AudioRoomsFloors floors = AudioRoomsFloorScan.Scan(geometry, region, s.players);
            AudioRoomsReach.Mark(floors, queries, starts);
            Area = AudioRoomsArea.Of(floors, owners, rooms);
            geometry.SetArea(Area);
            Progress("Shaping the air", 0.1f);
            Space = Shape(queries, floors, Area, rooms, s);
            Progress("Listening from every part of it", 0.3f);
            var sky = new LeafCheck(Space.Tree, points => AudioRoomsKinds.OpenAir(queries, s.covered, points));
            var roof = new LeafCheck(Space.Tree, points => AudioRoomsKinds.Roofed(queries, s.covered, points));
            bool[] open = AudioRoomsKinds.Of(Space, queries, rooms, s.covered, sky, s.splitting.openAirReach, out bool[] deep);
            (OpenProbes, DeepProbes) = (open, deep);
            int[] rows = Rows(open, out int[] covered);
            int[] anchors = Space.ChooseAnchors(covered, s.detail.listeningAnchors);
            float[,] heard = AudioRoomsProfilePass.Run(tracer, Space, covered, anchors, s.detail.listeningSpacing);
            Progress("Splitting it into rooms", 0.6f);
            Zoning = RoomZoning.Build(Space, heard, rows, Forced(rooms), s.splitting, s.openings, s.detail.lookupCell, open, deep, sky, roof);
            Progress("Measuring each room", 0.75f);
            Measured = AudioRoomsMeasure.From(Zoning, AudioRoomsCouplingPass.Run(tracer, Space, Zoning, s.walls));
            Progress("Done", 1f);
            if (Space.Tree.MinLeaf > s.detail.finestCell) Warning = " The playable area is too big for full detail, so thin walls and small gaps may be missed.";
        }

        /// <summary>Profile row per probe: covered probes in order, -1 for open ones.</summary>
        private static int[] Rows(bool[] open, out int[] covered)
        {
            var rows = new int[open.Length];
            var list = new List<int>();
            for (int p = 0; p < open.Length; p++)
            {
                rows[p] = open[p] ? -1 : list.Count;
                if (!open[p]) list.Add(p);
            }

            covered = list.ToArray();
            return rows;
        }

        /// <summary>
        /// The space at the finest detail the leaf budget allows. Over budget the ground leaves grow first, up to
        /// the coarsest ground cell, and only then every leaf: walls decide where rooms part, while wide ground
        /// mostly borders open air.
        /// </summary>
        private static RoomSpace Shape(AudioRoomsSpaceQueries queries, AudioRoomsFloors floors, Bounds area, List<ParelAudioRoom> rooms,
            ParelAudioRoomsSettings s)
        {
            ParelAudioRoomsSettings.Detail detail = s.detail;
            Vector3 origin = area.min - Vector3.one * Margin;
            float extent = Mathf.Max(area.size.x, Mathf.Max(area.size.y, area.size.z)) + 2f * Margin;
            float ground = Mathf.Clamp(extent * GroundDetail, detail.finestGroundCell, detail.coarsestGroundCell);
            List<System.Numerics.Vector3> seeds = floors.Seeds();
            List<RoomBox> boxes = rooms.ConvertAll(r => new RoomBox(r.WorldBounds.min.ToNumerics(), r.WorldBounds.max.ToNumerics()));
            for (float leaf = detail.finestCell; ;)
            {
                var input = new RoomSpaceInput
                {
                    Origin = origin.ToNumerics(),
                    MinLeaf = leaf,
                    Depth = Mathf.Max(1, Mathf.CeilToInt(Mathf.Log(extent / leaf, 2f))),
                    Overlaps = queries.Overlaps,
                    Contained = queries.Contained,
                    NeedsDetail = queries.NeedsDetail,
                    CoarseLeaf = Mathf.Max(ground, leaf),
                    Seeds = seeds,
                    Listener = points => Listening(floors, queries, points),
                    UnderGround = floors.UnderGround,
                    Area = new RoomBox(area.min.ToNumerics(), area.max.ToNumerics()),
                    Rooms = boxes,
                    ProbeSpacing = detail.listeningSpacing,
                    LeafBudget = (int)Mathf.Min(detail.cellBudget * 1e6f, int.MaxValue / 8f),
                    PlayerWidth = s.players.playerWidth,
                    AirToWalls = s.players.airToWalls
                };
                try
                {
                    return RoomSpace.Build(input);
                }
                catch (RoomBudgetException) when (leaf < detail.coarsestCell || ground < detail.coarsestGroundCell)
                {
                    if (ground < detail.coarsestGroundCell) ground = Mathf.Min(2f * ground, detail.coarsestGroundCell);
                    else leaf = Mathf.Min(2f * leaf, detail.coarsestCell);
                }
            }
        }

        /// <summary>
        /// Listener points: over a playable floor by the floor lines, and over a real surface straight below. The lines
        /// are a grid, so on a slope a lattice point between them can lie just under the ground.
        /// </summary>
        private static bool[] Listening(AudioRoomsFloors floors, AudioRoomsSpaceQueries queries, System.Numerics.Vector3[] points)
        {
            bool[] near = floors.Listener(points);
            var which = new List<int>();
            for (int i = 0; i < near.Length; i++)
                if (near[i]) which.Add(i);
            bool[] grounded = queries.Grounded(which.ConvertAll(i => points[i]).ToArray(), floors.Players.listeningHeight);
            for (int k = 0; k < which.Count; k++) near[which[k]] = grounded[k];
            return near;
        }

        private static List<ForcedRoom> Forced(List<ParelAudioRoom> rooms)
        {
            var forced = new List<ForcedRoom>();
            foreach (ParelAudioRoom r in rooms)
            {
                Bounds b = r.WorldBounds;
                forced.Add(new ForcedRoom { Box = new RoomBox { Min = b.min.ToNumerics(), Max = b.max.ToNumerics() }, Outdoors = r.outdoors });
            }

            return forced;
        }

        private void Progress(string step, float done)
        {
            Times += $"{_clock.Elapsed.TotalSeconds:0.0} s {step.ToLowerInvariant()}; ";
            EditorUtility.DisplayProgressBar(Title, step, done);
        }
    }
}
