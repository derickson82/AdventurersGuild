using System;
using System.Collections.Generic;
using AdventurersGuild.World;

// Density is sampled in world space so that the two tiles share one field.
internal sealed class SteppeField
{
    public const float Radius = 500;
    readonly double cx, cz;
    readonly TwoRidgesLandscape land = new TwoRidgesLandscape();
    readonly List<(double x, double z, double r)> gaps = new List<(double,double,double)>();

    public SteppeField(double x, double z) { cx=x; cz=z; }
    public void Clear(double x, double z, double r) => gaps.Add((x,z,r));
    static double Clamp(double x) => Math.Min(1,Math.Max(0,x));
    static double Noise(double x, double z, int seed) => GradientNoise.Perlin(x,z,seed);

    public double Cover(double x, double z, double margin)
    {
        double dx=x-cx, dz=z-cz;
        double edge=Radius-Math.Sqrt(dx*dx+dz*dz)-margin;
        if (edge<=0) return 0;
        double half=TwoRidgesLandscape.SizeMeters/2;
        double bank=land.RiverDistance(x+half,z+half)
            -TwoRidgesLandscape.RiverHalfWidth-TwoRidgesLandscape.RiverBankWidth-margin;
        if (bank<=0) return 0;
        double weight=Clamp(edge/32)*Clamp(bank/12);
        foreach (var g in gaps)
        {
            double a=x-g.x,b=z-g.z,r=g.r+margin;
            if (Math.Abs(a)>r+3 || Math.Abs(b)>r+3) continue;
            weight*=Clamp((Math.Sqrt(a*a+b*b)-r)/3);
        }
        return weight;
    }

    public double Silver(double x, double z) => Clamp(.53
        + 1.2*Noise(x/106,(z+.29*x)/43,35) + .51*Noise(x/29,z/17,71));

    // One density-map cell is about 1.95 m square. Stochastic rounding
    // avoids a hard boundary where a sparse plant drops below one per cell.
    public void Populate(int[][,] maps, int ix, int iz, double x, double z, double width, Random rng)
    {
        double weight=Cover(x,z,width*.71+.65);
        if (weight<=0) return;
        double silver=Silver(x,z);
        double count=weight*(8+5*Noise(x/11,z/13,81));
        maps[0][iz,ix]=(int)(count*silver+rng.NextDouble());
        maps[1][iz,ix]=(int)(count*(1-silver)+rng.NextDouble());
        double scrub=Clamp((Noise(x/25,z/21,14)-.21)*3);
        double flowers=Clamp((Noise(x/12,z/9,74)-.18)*3);
        maps[2][iz,ix]=(int)(weight*scrub*.72+rng.NextDouble());
        maps[3][iz,ix]=(int)(weight*flowers*2.2+rng.NextDouble());
    }
}
