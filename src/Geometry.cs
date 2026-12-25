namespace InventorSvgImport;

internal readonly record struct P(double X, double Y)
{
    public static P operator +(P a, P b) => new(a.X+b.X,a.Y+b.Y);
    public static P operator -(P a, P b) => new(a.X-b.X,a.Y-b.Y);
    public static P operator *(P a, double s) => new(a.X*s,a.Y*s);
    public double Norm => Math.Sqrt(X*X+Y*Y);
    public double Cross(P b) => X*b.Y-Y*b.X;
    public double Dot(P b) => X*b.X+Y*b.Y;
}
internal readonly record struct Matrix(double A,double B,double C,double D,double E,double F)
{
    public static Matrix Identity => new(1,0,0,1,0,0);
    public P Vector(P p) => new(A*p.X+C*p.Y,B*p.X+D*p.Y);
    public P Point(P p) => Vector(p)+new P(E,F);
    public static Matrix operator *(Matrix m,Matrix n) => new(
        m.A*n.A+m.C*n.B,m.B*n.A+m.D*n.B,m.A*n.C+m.C*n.D,m.B*n.C+m.D*n.D,
        m.A*n.E+m.C*n.F+m.E,m.B*n.E+m.D*n.F+m.F);
    public static Matrix Translate(double x,double y) => new(1,0,0,1,x,y);
    public static Matrix Scale(double x,double y) => new(x,0,0,y,0,0);
    public static Matrix Rotate(double a) => new(Math.Cos(a),Math.Sin(a),-Math.Sin(a),Math.Cos(a),0,0);
}
internal abstract record Curve(P Start,P End)
{
    public abstract Curve Transform(Matrix m);
}
internal sealed record Line(P A,P B):Curve(A,B)
{
    public override Curve Transform(Matrix m) => new Line(m.Point(A),m.Point(B));
}
internal sealed record Bezier(P[] Poles):Curve(Poles[0],Poles[^1])
{
    public override Curve Transform(Matrix m) => new Bezier(Poles.Select(m.Point).ToArray());
}
// Center + U*cos(t) + V*sin(t). This remains exact under affine transforms.
internal sealed record Elliptic(P Center,P U,P V,double Angle,double Sweep,P A,P B,bool Full=false):Curve(A,B)
{
    public P At(double t) => Center+U*Math.Cos(t)+V*Math.Sin(t);
    public override Curve Transform(Matrix m) =>
        new Elliptic(m.Point(Center),m.Vector(U),m.Vector(V),Angle,Sweep,m.Point(A),m.Point(B),Full);
    public static Elliptic FullEllipse(P center,double rx,double ry) =>
        new(center,new(rx,0),new(0,ry),0,2*Math.PI,center+new P(rx,0),center+new P(rx,0),true);
    // Convert arbitrary affine ellipse into orthogonal major/minor axes.
    public (P axis,double major,double minor,double angle,double sweep) Canonical()
    {
        double xx=U.X*U.X+V.X*V.X, yy=U.Y*U.Y+V.Y*V.Y, xy=U.X*U.Y+V.X*V.Y;
        double phi=0.5*Math.Atan2(2*xy,xx-yy);
        P axis=new(Math.Cos(phi),Math.Sin(phi));
        double major=Math.Sqrt(Math.Pow(axis.Dot(U),2)+Math.Pow(axis.Dot(V),2));
        double minor=Math.Abs(U.Cross(V))/major;
        if (!(minor>0) || !double.IsFinite(major)) throw new FormatException("Degenerate ellipse.");
        P side=new(-axis.Y,axis.X);
        P delta=Start-Center;
        return (axis,major,minor,Math.Atan2(delta.Dot(side)/minor,delta.Dot(axis)/major),
            Sweep*Math.Sign(U.Cross(V)));
    }
    public static Curve? FromSvgArc(P start,P end,double rx,double ry,double rotation,bool large,bool sweep)
    {
        if (start==end) return null;
        rx=Math.Abs(rx); ry=Math.Abs(ry);
        if (rx==0 || ry==0) return new Line(start,end);
        double phi=rotation*Math.PI/180, c=Math.Cos(phi), s=Math.Sin(phi);
        P half=(start-end)*0.5;
        double x=c*half.X+s*half.Y, y=-s*half.X+c*half.Y;
        double q=x*x/(rx*rx)+y*y/(ry*ry);
        if(q>1){ double f=Math.Sqrt(q); rx*=f;ry*=f; }
        double numerator=rx*rx*ry*ry-rx*rx*y*y-ry*ry*x*x;
        double denominator=rx*rx*y*y+ry*ry*x*x;
        double factor=(large==sweep?-1:1)*Math.Sqrt(Math.Max(0,numerator/denominator));
        double cx=factor*rx*y/ry,cy=-factor*ry*x/rx;
        P center=(start+end)*0.5+new P(c*cx-s*cy,s*cx+c*cy);
        P a=new((x-cx)/rx,(y-cy)/ry), b=new((-x-cx)/rx,(-y-cy)/ry);
        double angle=Math.Atan2(a.Y,a.X), delta=Math.Atan2(a.Cross(b),a.Dot(b));
        if(sweep && delta<0)delta+=2*Math.PI;
        if(!sweep && delta>0)delta-=2*Math.PI;
        return new Elliptic(center,new(rx*c,rx*s),new(-ry*s,ry*c),angle,delta,start,end);
    }
}
internal sealed record Contour(List<Curve> Curves,bool Closed)
{
    public Contour Transform(Matrix m) => new(Curves.Select(c=>c.Transform(m)).ToList(),Closed);
}
internal sealed record SvgDrawing(List<Contour> Contours,double WidthPx,double HeightPx,List<string> Warnings)
{
    public const double CmPerPx=2.54/96;
    public double WidthMm=>WidthPx*CmPerPx*10;
    public double HeightMm=>HeightPx*CmPerPx*10;
    public IEnumerable<Contour> InSketch(double scale) => Contours.Select(c=>c.Transform(
        Matrix.Scale(CmPerPx*scale,-CmPerPx*scale)));
}
