using InventorSvgImport;

void Require(bool pass,string name){if(!pass)throw new Exception("FAIL: "+name);}
void Near(double a,double b,string name)=>Require(Math.Abs(a-b)<1e-8,name);
void PointNear(P a,P b,string name)=>Near((a-b).Norm,0,name);
if(args.Length<1)throw new ArgumentException("Supply samples/primitives.svg [path to goat SVG].");
var drawing=SvgReader.Read(args[0]);
Near(drawing.WidthMm,100,"physical width");
Near(drawing.HeightMm,80,"physical height");
Require(drawing.Contours.Count==6,"six contours");
Require(drawing.Contours.Count(c=>c.Closed)==5,"five closed contours");
Require(drawing.Contours.Sum(c=>c.Curves.Count)==23,"23 primitives");
var transformed=drawing.InSketch(0.5).ToArray();
var circle=(Elliptic)transformed[0].Curves[0];
Near(circle.Canonical().major,0.4,"circle radius at 50 percent (cm)");
Near(circle.Center.Y,-0.6,"SVG Y orientation");
foreach(var contour in transformed)
{
    for(int i=1;i<contour.Curves.Count;i++)
        PointNear(contour.Curves[i-1].End,contour.Curves[i].Start,"connected segment");
    if(contour.Closed)PointNear(contour.Curves[0].Start,contour.Curves[^1].End,"closure");
    foreach(var ellipse in contour.Curves.OfType<Elliptic>())
    {
        PointNear(ellipse.At(ellipse.Angle),ellipse.Start,"arc start");
        PointNear(ellipse.At(ellipse.Angle+ellipse.Sweep),ellipse.End,"arc end");
        var (axis,major,minor,angle,sweep)=ellipse.Canonical();
        P side=new(-axis.Y,axis.X);
        P At(double a)=>ellipse.Center+axis*(major*Math.Cos(a))+side*(minor*Math.Sin(a));
        PointNear(At(angle),ellipse.Start,"canonical start");
        PointNear(At(angle+sweep/2),ellipse.At(ellipse.Angle+ellipse.Sweep/2),"canonical midpoint");
        PointNear(At(angle+sweep),ellipse.End,"canonical end");
    }
}
var compact=SvgReader.ParsePath("M1 2c1 0 2 0 3 0s2 0 3 0q1 2 2 0t2 0a2 2 0 011 1z");
Require(compact.Count==1&&compact[0].Closed&&compact[0].Curves.Count==6,"relative curves and compact arc flags");
Require(((Bezier)compact[0].Curves[1]).Poles[1]==new P(5,2),"smooth cubic control reflection");
if(args.Length>1)
{
    var goat=SvgReader.Read(args[1]);
    Require(goat.Contours.Count==1&&goat.Contours[0].Closed,"goat contour");
    Require(goat.Contours[0].Curves.Count==20&&goat.Contours[0].Curves.All(c=>c is Bezier),"goat 20 Bezier segments");
    Near(goat.WidthMm,704*25.4/96,"goat viewport width");
    Near(goat.HeightMm,1258*25.4/96,"goat viewport height");
}
Console.WriteLine("PASS: SVG parser and geometry checks.");
