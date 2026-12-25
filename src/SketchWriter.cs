using Inventor;
using System.Reflection;

namespace InventorSvgImport;

internal sealed class SketchWriter(Inventor.Application app,PlanarSketch sketch)
{
    private readonly TransientGeometry tg=app.TransientGeometry;
    private const double JoinTolerance=1e-7; // centimeters, topology only

    private Point2d Point(P p)=>tg.CreatePoint2d(p.X,p.Y);
    private SketchPoint Node(P p)=>sketch.SketchPoints.Add(Point(p),false);
    private static double Distance(SketchPoint point,P p)=>new P(point.Geometry.X-p.X,point.Geometry.Y-p.Y).Norm;

    public int Write(SvgDrawing drawing,double scale)
    {
        if(!double.IsFinite(scale)||scale<=0)throw new ArgumentOutOfRangeException(nameof(scale));
        var tx=app.TransactionManager.StartTransaction(app.ActiveDocument,"Import SVG");
        bool deferred=sketch.DeferUpdates;
        int count=0;
        try
        {
            sketch.DeferUpdates=true;
            foreach(var contour in drawing.InSketch(scale))
            {
                if(contour.Curves.Count==0)continue;
                if(contour.Curves.Count==1&&contour.Curves[0] is Elliptic {Full:true} full)
                {
                    AddFullEllipse(full);count++;continue;
                }
                var first=Node(contour.Curves[0].Start);
                var from=first;
                for(int i=0;i<contour.Curves.Count;i++)
                {
                    var c=contour.Curves[i];
                    bool last=i==contour.Curves.Count-1;
                    if(i>0&&(contour.Curves[i-1].End-c.Start).Norm>JoinTolerance)
                        throw new InvalidOperationException("Discontinuous SVG subpath.");
                    bool close=last&&(contour.Closed||(c.End-contour.Curves[0].Start).Norm<=JoinTolerance);
                    if(close&&(c.End-contour.Curves[0].Start).Norm>JoinTolerance)
                        throw new InvalidOperationException("SVG close path endpoints do not coincide.");
                    var to=close?first:Node(c.End);
                    Add(c,from,to);
                    from=to;count++;
                }
            }
            sketch.DeferUpdates=false;
            sketch.Solve();
            sketch.UpdateProfiles();
            sketch.DeferUpdates=deferred;
            tx.End();
        }
        catch
        {
            try{tx.Abort();}finally{sketch.DeferUpdates=deferred;}
            throw;
        }
        return count;
    }
    private void AddFullEllipse(Elliptic e)
    {
        var (axis,major,minor,_,_)=e.Canonical();
        if(Math.Abs(major-minor)<=major*1e-12)
            sketch.SketchCircles.AddByCenterRadius(Point(e.Center),major);
        else sketch.SketchEllipses.Add(Point(e.Center),tg.CreateUnitVector2d(axis.X,axis.Y),major,minor);
    }
    private void Add(Curve curve,SketchPoint from,SketchPoint to)
    {
        switch(curve)
        {
            case Line:
                sketch.SketchLines.AddByTwoPoints(from,to);break;
            case Bezier b:
                // A Bezier segment is precisely a clamped, non-periodic B-spline.
                // Convert a quadratic to cubic with exact degree elevation.
                P[] cp=b.Poles.Length==3?
                    [b.Poles[0],b.Poles[0]+(b.Poles[1]-b.Poles[0])*(2.0/3),
                     b.Poles[2]+(b.Poles[1]-b.Poles[2])*(2.0/3),b.Poles[2]]:b.Poles;
                double[] poles=cp.SelectMany(p=>new[]{p.X,p.Y}).ToArray();
                double[] knots=[0,0,0,0,1,1,1,1],weights=[1,1,1,1];
                // Reflection lets the installed Interop handle its SAFEARRAY by-ref signature.
                var method=typeof(TransientGeometry).GetMethod("CreateBSplineCurve2d")
                    ??throw new MissingMethodException("CreateBSplineCurve2d");
                BSplineCurve2d native;
                try
                {
                    native=(BSplineCurve2d)method.Invoke(tg,new object[]{4,poles,knots,weights,false})!;
                }
                catch(TargetInvocationException ex){throw new InvalidOperationException("Inventor rejected the NURBS definition.",ex.InnerException??ex);}
                sketch.SketchFixedSplines.Add(native,from,to);
                break;
            case Elliptic e:
                var (axis,major,minor,angle,sweep)=e.Canonical();
                if(Math.Abs(major-minor)<=major*1e-12)
                {
                    sketch.SketchArcs.AddByCenterStartEndPoint(Point(e.Center),from,to,sweep>0);
                    break;
                }
                // Inventor describes elliptical arcs using a counterclockwise sweep.
                // If SVG runs clockwise, create the same arc in the opposite order.
                var a=sketch.SketchEllipticalArcs.Add(Point(e.Center),tg.CreateUnitVector2d(axis.X,axis.Y),
                    major,minor,sweep>0?angle:angle+sweep,Math.Abs(sweep));
                SketchPoint expectedStart=sweep>0?from:to,expectedEnd=sweep>0?to:from;
                P p0=sweep>0?e.Start:e.End,p1=sweep>0?e.End:e.Start;
                if(Distance(a.StartSketchPoint,p0)>JoinTolerance||Distance(a.EndSketchPoint,p1)>JoinTolerance)
                    throw new InvalidOperationException("Inventor elliptical arc endpoints differ from SVG.");
                Merge(a.StartSketchPoint,expectedStart);
                Merge(a.EndSketchPoint,expectedEnd);
                break;
            default:throw new NotSupportedException(curve.GetType().Name);
        }
    }
    private static void Merge(SketchPoint created,SketchPoint existing)
    {
        if(!ReferenceEquals(created,existing))created.Merge(existing);
    }
}
