using System;
using System.Threading;
using System.Threading.Tasks;

namespace AdventurersGuild.World
{
    public enum HorizonMode { Flat, HorizonChecks, VertexBend, BakedHeight, SpherePatch }
    public enum HorizonSpacing { Coarse = 32, Standard = 64, Fine = 128 }

    // Map coordinates are metres along the tangent plane (radial arc length in D).
    // All modes reuse the same samples and triangle diagonals.
    internal sealed class HorizonSurface
    {
        public const int Half = 32000, Tile = 2000, Across = Half*2/Tile;
        public const double Radius = 6371000;
        public readonly int Cells, Last;
        public readonly float Step;
        readonly float[] elevation;
        int completed;
        public int Completed => Volatile.Read(ref completed);

        public HorizonSurface(int cells)
        {
            Cells=cells;
            Step=Tile/(float)cells;
            Last=Across*cells;
            elevation=new float[(Last+1)*(Last+1)];
        }

        static double Smooth(double a,double b,double v)
        {
            double t=Math.Max(0,Math.Min(1,(v-a)/(b-a)));
            return t*t*(3-2*t);
        }

        static double Sq(double x) => x*x;

        // An uninterrupted level transect runs east-west through the southern plain.
        public static double Metres(double x,double z)
        {
            double fade=Smooth(2800,7400,Math.Abs(z+24500));
            if (fade==0) return 0;
            double roll=GradientNoise.Fbm(x/3800,z/3800,145,4);
            double spine=x+16100-3400*Math.Sin(z/6300)-roll*2400;
            double ridges=GradientNoise.Ridged(x/4300,z/4900,71,4);
            double west=Math.Exp(-Sq(spine/5800))*Smooth(-19500,2000,z);
            double north=Math.Exp(-Sq((z-23200+3500*Math.Cos(x/6700))/4800));
            double plateau=Smooth(6200,13500,x+roll*5000)*Smooth(-17600,-6000,z);
            double river=x-1500-4100*Math.Sin(z/6800)-800*Math.Cos(z/1700);
            double valley=Smooth(250,5100,Math.Abs(river));
            double gorge=Smooth(350,1450,Math.Abs(z-4500-2400*Math.Sin(x/4100)-roll*600));
            double hills=155+180*roll+32*GradientNoise.Perlin(x/590,z/590,314);
            double peaks=(west*1720+north*1080)*(.25+.88*ridges);
            double mesas=plateau*(135+gorge*510+90*roll);
            return fade*(16+.0008*(z+32000)+valley*Math.Max(0,hills+peaks+mesas));
        }

        public void Generate(CancellationToken token)
        {
            var options=new ParallelOptions { CancellationToken=token,
                MaxDegreeOfParallelism=Math.Min(8,Math.Max(1,Environment.ProcessorCount-1)) };
            Parallel.For(0,Last+1,options,j=>{
                for (int i=0;i<=Last;i++)
                    elevation[j*(Last+1)+i]=(float)Metres(i*Step-Half,j*Step-Half);
                Interlocked.Increment(ref completed);
            });
        }

        public float Sample(int i,int j) => elevation[j*(Last+1)+i];

        public double Ground(double x,double z)
        {
            double u=Math.Max(0,Math.Min(Last,(x+Half)/Step));
            double v=Math.Max(0,Math.Min(Last,(z+Half)/Step));
            int i=Math.Min(Last-1,(int)u),j=Math.Min(Last-1,(int)v);
            double a=u-i,b=v-j;
            return a+b<=1
                ? Sample(i,j)*(1-a-b)+Sample(i+1,j)*a+Sample(i,j+1)*b
                : Sample(i+1,j+1)*(a+b-1)+Sample(i,j+1)*(1-a)+Sample(i+1,j)*(1-b);
        }

        public static double Horizon(double h) => Radius*Math.Acos(Radius/(Radius+Math.Max(0,h)));

        public static void Project(HorizonMode mode,double x,double h,double z,
                                   out float px,out float py,out float pz)
        {
            double scale=1, sq=x*x+z*z;
            if (mode==HorizonMode.BakedHeight) h-=sq/(2*Radius);
            if (mode==HorizonMode.SpherePatch)
            {
                double r=Math.Sqrt(sq), theta=r/Radius;
                // Centre of Earth is (0,-R,0). Keep the subtraction in double precision.
                if (r>0) scale=(Radius+h)*Math.Sin(theta)/r;
                h=(Radius+h)*Math.Cos(theta)-Radius;
            }
            px=(float)(x*scale); py=(float)h; pz=(float)(z*scale);
        }
    }
}
