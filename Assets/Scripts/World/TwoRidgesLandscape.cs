using System;
using System.Collections.Generic;

namespace AdventurersGuild.World
{
    /// The height field for the "Two Ridges and a Tower" test map
    /// (docs/design/Adventurers-Guild.txt, section 5, step 1).
    ///
    /// A 16 x 16 km landscape: a west ridge and an east ridge about 10 km
    /// apart, running north-south, with a valley between them and a river
    /// that winds down the valley floor from north to south.
    ///
    /// Coordinates here are "map metres": u runs west to east and v runs
    /// south to north, both from 0 to SizeMeters. The generator places the
    /// map so its centre is the Unity world origin (world x = u - Size / 2,
    /// world z = v - Size / 2), which keeps float positions within 8 km of
    /// the origin.
    ///
    /// Pure C# with no UnityEngine calls, so it is deterministic and
    /// thread-safe. All shape numbers below are first guesses, tuned only by
    /// looking at a hillshade preview.
    public sealed class TwoRidgesLandscape
    {
        public const double SizeMeters = 16000;

        public int Seed { get; }

        public TwoRidgesLandscape(int seed = 1)
        {
            Seed = seed;
        }

        // ---- Valley floor and river -------------------------------------

        /// Valley floor height: 60 m at the south edge rising to 140 m at the
        /// north edge, so the river runs south.
        public double FloorHeight(double v) => 60 + 80 * (v / SizeMeters);

        /// River centreline (u) at a given v.
        public double RiverX(double v) =>
            8000 + 900 * Math.Sin(v / 2200 + 0.4) + 350 * Math.Sin(v / 830 + 2.0);

        /// d(RiverX)/dv: how far the river moves east per metre north.
        public double RiverSlope(double v) =>
            900.0 / 2200 * Math.Cos(v / 2200 + 0.4) + 350.0 / 830 * Math.Cos(v / 830 + 2.0);

        /// Approximate perpendicular distance from the river centreline.
        public double RiverDistance(double u, double v) =>
            Math.Abs(u - RiverX(v)) / Math.Sqrt(1 + RiverSlope(v) * RiverSlope(v));

        public const double RiverHalfWidth = 18;
        public const double RiverBankWidth = 45;
        public const double RiverDepth = 3;

        /// Height of the water surface (1 m below the valley floor, 2 m above the bed).
        public double WaterLevel(double v) => FloorHeight(v) - 1;

        // ---- Ridges -------------------------------------------------------

        public double WestCrestX(double v) =>
            3000 + 350 * Math.Sin(v / 2900 + 0.7) + 150 * GradientNoise.Perlin(v / 1500, 0.5, Seed + 11);

        public double WestCrestHeight(double v) =>
            560 + 120 * Math.Sin(v / 3400 + 0.3) + 60 * GradientNoise.Perlin(v / 1200, 0.5, Seed + 13);

        public double EastCrestX(double v) =>
            13000 + 400 * Math.Sin(v / 3100 + 1.9) + 150 * GradientNoise.Perlin(v / 1500, 0.5, Seed + 17);

        public double EastCrestHeight(double v) =>
            640 + 140 * Math.Sin(v / 2700 + 2.2) + 60 * GradientNoise.Perlin(v / 1200, 0.5, Seed + 19);

        /// Ridge cross-section: 1 at the crest, falling off exponentially with
        /// distance, with the cusp rounded over about 150 m.
        static double RidgeProfile(double d, double width, double round = 150)
        {
            double dd = Math.Sqrt(d * d + round * round) - round;
            return Math.Exp(-dd / width);
        }

        // ---- Height -------------------------------------------------------

        /// Terrain height in metres at map position (u, v).
        public double Height(double u, double v)
        {
            double floor = FloorHeight(v);
            double dr = RiverDistance(u, v);

            // Valley floor, rising gently away from the river.
            double h = floor + 25 * SmoothStep(0, 2500, dr);

            // The two ridges.
            double west = RidgeProfile(u - WestCrestX(v), 1800);
            double east = RidgeProfile(u - EastCrestX(v), 1800);
            h += WestCrestHeight(v) * west + EastCrestHeight(v) * east;

            // Rolling hills, kept away from the river so the banks stay above water.
            double mask = SmoothStep(150, 1200, dr);
            h += 45 * GradientNoise.Fbm(u / 1800, v / 1800, Seed + 1, 5) * mask;

            // Craggy crests.
            h += 140 * (GradientNoise.Ridged(u / 1400, v / 1400, Seed + 2, 4) - 0.5) * (west + east);

            // Small bumps for walking.
            h += 3 * GradientNoise.Fbm(u / 90, v / 90, Seed + 3, 3) * mask;

            // Carve the river channel.
            double bed = floor - RiverDepth;
            double t = SmoothStep(RiverHalfWidth, RiverHalfWidth + RiverBankWidth, dr);
            return bed + (h - bed) * t;
        }

        static double SmoothStep(double a, double b, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }

        // ---- Tower site and observation points ----------------------------

        /// Highest point within +-radius metres (east-west) of u0 at row v.
        public double FindCrest(double u0, double v, double radius = 500, double step = 5)
        {
            double bestU = u0, bestH = double.MinValue;
            for (double u = u0 - radius; u <= u0 + radius; u += step)
            {
                double h = Height(u, v);
                if (h > bestH) { bestH = h; bestU = u; }
            }
            return bestU;
        }

        /// Where the test tower goes: on the west ridge crest at the map's
        /// north-south midpoint, which is also a tile seam, so the builder's
        /// pad has to cross it (section 5, step 2).
        public (double u, double v) TowerSite()
        {
            double v = SizeMeters / 2;
            return (FindCrest(WestCrestX(v), v), v);
        }

        /// True if nothing in the terrain blocks the straight line from
        /// (eye position, eye height) to (target position, target height).
        public bool HasLineOfSight(double eu, double ev, double eh,
                                   double tu, double tv, double th,
                                   double step = 5, double clearance = 1)
        {
            double dist = Math.Sqrt((tu - eu) * (tu - eu) + (tv - ev) * (tv - ev));
            int n = Math.Max(2, (int)(dist / step));
            for (int i = 1; i < n - 1; i++)
            {
                double t = (double)i / (n - 1);
                double line = eh + (th - eh) * t;
                if (Height(eu + (tu - eu) * t, ev + (tv - ev) * t) >= line - clearance)
                    return false;
            }
            return true;
        }

        public struct ObservationSpot
        {
            public double U, V;
            public double GroundHeight;
            public double TargetDistance;
            public bool Found;
        }

        public const double EyeHeight = 1.7;
        public const double TowerHeight = 50;

        /// For each target distance, look along a fan of bearings facing east
        /// (towards the valley and the far ridge) and pick the highest spot
        /// that is not in the river and can see at least the top 40 m of a
        /// 50 m tower at the tower site.
        public List<ObservationSpot> FindObservationSpots(double[] distances)
        {
            var (tu, tv) = TowerSite();
            double baseH = Height(tu, tv);
            var result = new List<ObservationSpot>();

            foreach (double d in distances)
            {
                var best = new ObservationSpot { TargetDistance = d, Found = false };
                for (int deg = -60; deg <= 60; deg += 2)
                {
                    double a = deg * Math.PI / 180;
                    double u = tu + d * Math.Cos(a);
                    double v = tv + d * Math.Sin(a);
                    if (u <= 0 || u >= SizeMeters || v <= 0 || v >= SizeMeters) continue;
                    if (RiverDistance(u, v) < 100) continue;

                    double ground = Height(u, v);
                    if (!HasLineOfSight(u, v, ground + EyeHeight, tu, tv, baseH + 10)) continue;
                    if (best.Found && ground <= best.GroundHeight) continue;

                    best = new ObservationSpot
                    {
                        U = u, V = v, GroundHeight = ground,
                        TargetDistance = d, Found = true,
                    };
                }
                result.Add(best);
            }
            return result;
        }
    }
}
