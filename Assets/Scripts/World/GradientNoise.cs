using System;

namespace AdventurersGuild.World
{
    /// Deterministic 2D gradient (Perlin-style) noise in double precision.
    /// Uses its own integer hash instead of UnityEngine.Mathf.PerlinNoise so
    /// the same seed gives the same world on every machine and in a headless
    /// server, and so it can run off the main thread.
    public static class GradientNoise
    {
        static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)x * 0x85EBCA77u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xC2B2AE3Du;
                h *= 0x27D4EB2Fu;
                h ^= h >> 15;
                return h;
            }
        }

        static double Grad(uint hash, double dx, double dy)
        {
            switch (hash & 7u)
            {
                case 0: return dx + dy;
                case 1: return -dx + dy;
                case 2: return dx - dy;
                case 3: return -dx - dy;
                case 4: return dx;
                case 5: return -dx;
                case 6: return dy;
                default: return -dy;
            }
        }

        static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);

        /// Roughly in [-1, 1], zero at integer lattice points.
        public static double Perlin(double x, double y, int seed)
        {
            double x0 = Math.Floor(x), y0 = Math.Floor(y);
            double fx = x - x0, fy = y - y0;
            int xi = (int)x0, yi = (int)y0;

            double n00 = Grad(Hash(xi, yi, seed), fx, fy);
            double n10 = Grad(Hash(xi + 1, yi, seed), fx - 1, fy);
            double n01 = Grad(Hash(xi, yi + 1, seed), fx, fy - 1);
            double n11 = Grad(Hash(xi + 1, yi + 1, seed), fx - 1, fy - 1);

            double u = Fade(fx), v = Fade(fy);
            double a = n00 + (n10 - n00) * u;
            double b = n01 + (n11 - n01) * u;
            return a + (b - a) * v;
        }

        /// Fractal sum of octaves, normalised to roughly [-1, 1].
        public static double Fbm(double x, double y, int seed, int octaves)
        {
            double sum = 0, amp = 1, total = 0, freq = 1;
            for (int i = 0; i < octaves; i++)
            {
                sum += amp * Perlin(x * freq, y * freq, seed + i * 131);
                total += amp;
                amp *= 0.5;
                freq *= 2;
            }
            return sum / total;
        }

        /// Ridged fractal noise in roughly [0, 1]; sharp creases where Perlin crosses zero.
        public static double Ridged(double x, double y, int seed, int octaves)
        {
            double sum = 0, amp = 1, total = 0, freq = 1;
            for (int i = 0; i < octaves; i++)
            {
                double n = 1 - Math.Abs(Perlin(x * freq, y * freq, seed + i * 131));
                sum += amp * n * n;
                total += amp;
                amp *= 0.5;
                freq *= 2;
            }
            return sum / total;
        }
    }
}
