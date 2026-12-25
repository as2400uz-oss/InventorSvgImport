using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace InventorSvgImport;

internal sealed class Numbers(string text)
{
    private static readonly Regex NumberRegex=new(@"\G[+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?",RegexOptions.CultureInvariant);
    private int i;
    private void Skip(){while(i<text.Length&&(char.IsWhiteSpace(text[i])||text[i]==','))i++;}
    public bool End {get{Skip();return i==text.Length;}}
    public bool HasNumber {get{Skip();return i<text.Length&&(char.IsAsciiDigit(text[i])||text[i] is '+' or '-' or '.');}}
    public char Command(){Skip();return i<text.Length&&char.IsAsciiLetter(text[i])?text[i++]: '\0';}
    public double Read()
    {
        Skip();var m=NumberRegex.Match(text,i);
        if(!m.Success||!double.TryParse(m.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out double v)||!double.IsFinite(v))
            throw new FormatException($"Expected an SVG number at offset {i}.");
        i+=m.Length;return v;
    }
    public bool Flag(){Skip();if(i>=text.Length||text[i] is not ('0' or '1'))throw new FormatException("Invalid SVG arc flag.");return text[i++]=='1';}
    public P Point()=>new(Read(),Read());
    public static double[] All(string text){var n=new Numbers(text);var l=new List<double>();while(!n.End)l.Add(n.Read());return l.ToArray();}
}
internal static class SvgReader
{
    private static readonly XNamespace Svg="http://www.w3.org/2000/svg";
    private static readonly Regex LengthPattern=new(@"^\s*([+-]?(?:\d+(?:\.\d*)?|\.\d+)(?:[eE][+-]?\d+)?)\s*(px|mm|cm|in|pt|pc|Q)?\s*$",RegexOptions.CultureInvariant);
    public static SvgDrawing Read(string file)
    {
        using var xr=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=20_000_000});
        var root=XDocument.Load(xr).Root??throw new FormatException("Empty SVG.");
        if(root.Name!=Svg+"svg")throw new FormatException("Expected an SVG document.");
        var vb=root.Attribute("viewBox") is { } v?Numbers.All(v.Value):null;
        if(vb!=null&&(vb.Length!=4||vb[2]<=0||vb[3]<=0))throw new FormatException("Invalid viewBox.");
        double width=Length(root.Attribute("width")?.Value,vb?[2]??300);
        double height=Length(root.Attribute("height")?.Value,vb?[3]??150);
        if(width<=0||height<=0)throw new FormatException("Invalid SVG viewport.");
        Matrix m=Matrix.Identity;
        if(vb!=null)
        {
            double sx=width/vb[2], sy=height/vb[3], dx=0,dy=0;
            string[] ar=((string?)root.Attribute("preserveAspectRatio")??"xMidYMid meet").Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
            if(ar.Length<1)throw new FormatException("Invalid preserveAspectRatio.");
            if(ar[0]!="none")
            {
                if(!Regex.IsMatch(ar[0],@"^x(Min|Mid|Max)Y(Min|Mid|Max)$")||ar.Length>2||(ar.Length==2&&ar[1] is not ("meet" or "slice")))
                    throw new FormatException("Unsupported preserveAspectRatio.");
                if(ar.Length==2&&ar[1]=="slice")throw new FormatException("SVG viewport clipping (slice) is not supported.");
                double s=Math.Min(sx,sy);sx=sy=s;
                dx=(width-vb[2]*s)*(ar[0].StartsWith("xMin")?0:ar[0].StartsWith("xMid") ? 0.5 : 1);
                dy=(height-vb[3]*s)*(ar[0].EndsWith("YMin")?0:ar[0].EndsWith("YMid") ? 0.5 : 1);
            }
            m=Matrix.Translate(dx,dy)*Matrix.Scale(sx,sy)*Matrix.Translate(-vb[0],-vb[1]);
        }
        var result=new SvgDrawing([],width,height,[]);
        Visit(root,Transform((string?)root.Attribute("transform"))*m,result,true);
        if(result.Contours.Count==0)throw new FormatException("No supported geometry found.");
        return result;
    }
    private static double Length(string? value,double fallback=0)
    {
        if(value is null)return fallback;
        var m=LengthPattern.Match(value);
        if(!m.Success)throw new FormatException($"Unsupported SVG length: {value}");
        double v=double.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture);
        double f=m.Groups[2].Value switch{"mm"=>96/25.4,"cm"=>96/2.54,"in"=>96,"pt"=>96/72.0,"pc"=>16,"Q"=>96/101.6,_=>1};
        if(!double.IsFinite(v*f))throw new FormatException("Non-finite SVG length.");
        return v*f;
    }
    private static Matrix Transform(string? str)
    {
        if(string.IsNullOrWhiteSpace(str))return Matrix.Identity;
        Matrix m=Matrix.Identity;int i=0;
        foreach(Match match in Regex.Matches(str,@"([a-zA-Z]+)\s*\(([^()]*)\)"))
        {
            if(str[i..match.Index].Trim(' ',',','\t','\n','\r').Length!=0)throw new FormatException("Invalid SVG transform.");
            i=match.Index+match.Length;
            var a=Numbers.All(match.Groups[2].Value);
            double angle=a.Length>0?a[0]*Math.PI/180:0;
            Matrix t=match.Groups[1].Value switch
            {
                "matrix" when a.Length==6=>new(a[0],a[1],a[2],a[3],a[4],a[5]),
                "translate" when a.Length is 1 or 2=>Matrix.Translate(a[0],a.Length==2?a[1]:0),
                "scale" when a.Length is 1 or 2=>Matrix.Scale(a[0],a.Length==2?a[1]:a[0]),
                "rotate" when a.Length==1=>Matrix.Rotate(angle),
                "rotate" when a.Length==3=>Matrix.Translate(a[1],a[2])*Matrix.Rotate(angle)*Matrix.Translate(-a[1],-a[2]),
                "skewX" when a.Length==1=>new(1,0,Math.Tan(angle),1,0,0),
                "skewY" when a.Length==1=>new(1,Math.Tan(angle),0,1,0,0),
                _=>throw new FormatException("Unsupported SVG transform: "+match.Value)
            };m=m*t;
        }
        if(str[i..].Trim().Length!=0)throw new FormatException("Invalid SVG transform.");
        return m;
    }
    private static void Visit(XElement e,Matrix parent,SvgDrawing drawing,bool root=false)
    {
        if(e.Name.Namespace!=Svg)return;
        string tag=e.Name.LocalName;
        string? Attr(string name)=>(string?)e.Attribute(name);
        string? Style(string name)=>Attr("style")?.Split(';').Select(x=>x.Split(':',2))
            .LastOrDefault(x=>x.Length==2&&x[0].Trim()==name)?[1].Trim();
        if((Style("display")??Attr("display"))=="none"||(Style("visibility")??Attr("visibility")) is "hidden" or "collapse")return;
        if(tag is "defs" or "metadata" or "title" or "desc")return;
        if((Style("clip-path")??Attr("clip-path")) is { } clip && clip!="none" ||
           (Style("mask")??Attr("mask")) is { } mask && mask!="none")
            throw new FormatException("Clipping and masks are not supported.");
        var m=root?parent:parent*Transform(Attr("transform"));
        double L(string name,double defaultValue=0)=>Length(Attr(name),defaultValue);
        P XY(string x,string y)=>new(L(x),L(y));
        void Add(Contour c){ if(c.Curves.Count>0)drawing.Contours.Add(c.Transform(m));}
        void Polygon(IEnumerable<P> enumerable,bool closed)
        {
            var p=enumerable.ToArray();var curves=new List<Curve>();
            for(int j=1;j<p.Length;j++)if(p[j]!=p[j-1])curves.Add(new Line(p[j-1],p[j]));
            if(closed&&p.Length>1&&p[^1]!=p[0])curves.Add(new Line(p[^1],p[0]));
            Add(new(curves,closed));
        }
        switch(tag)
        {
            case "svg" when root:
            case "g":
                foreach(var child in e.Elements())Visit(child,m,drawing);break;
            case "path":
                foreach(var contour in ParsePath(Attr("d")??""))Add(contour);break;
            case "line": Polygon([XY("x1","y1"),XY("x2","y2")],false);break;
            case "polyline":
            case "polygon":
                var coords=Numbers.All(Attr("points")??"");
                if(coords.Length%2!=0)throw new FormatException("Invalid polygon point list.");
                Polygon(Enumerable.Range(0,coords.Length/2).Select(j=>new P(coords[2*j],coords[2*j+1])),tag=="polygon");break;
            case "circle":
            case "ellipse":
                double rx=tag=="circle"?L("r"):L("rx"),ry=tag=="circle"?rx:L("ry");
                if(rx<0||ry<0)throw new FormatException("Negative radius.");
                if(rx>0&&ry>0)Add(new([Elliptic.FullEllipse(XY("cx","cy"),rx,ry)],true));break;
            case "rect":
                double x=L("x"),y=L("y"),w=L("width"),h=L("height");
                if(w<0||h<0)throw new FormatException("Invalid rectangle dimensions.");
                if(w==0||h==0)break;
                double xr=L("rx",L("ry")),yr=L("ry",xr);
                if(xr<0||yr<0)throw new FormatException("Negative corner radius.");
                xr=Math.Min(xr,w/2);yr=Math.Min(yr,h/2);
                if(xr==0||yr==0)Polygon([new(x,y),new(x+w,y),new(x+w,y+h),new(x,y+h)],true);
                else
                {
                    P[] p=[new(x+xr,y),new(x+w-xr,y),new(x+w,y+yr),new(x+w,y+h-yr),
                        new(x+w-xr,y+h),new(x+xr,y+h),new(x,y+h-yr),new(x,y+yr)];
                    List<Curve> curves=[];
                    for(int j=0;j<8;j++)
                    {P a=p[j],b=p[(j+1)%8];Curve? c=j%2==0?(a==b?null:new Line(a,b)):Elliptic.FromSvgArc(a,b,xr,yr,0,false,true);if(c!=null)curves.Add(c);}
                    Add(new(curves,true));
                }
                break;
            case "style": drawing.Warnings.Add("Stylesheets are not evaluated.");break;
            default: drawing.Warnings.Add($"Skipped unsupported element: {tag}");break;
        }
    }
    internal static List<Contour> ParsePath(string data)
    {
        var n=new Numbers(data); List<Contour> output=[]; List<Curve> curves=[];
        P here=default,start=default,control=default;
        char command='\0',previous='\0';bool started=false;
        void Finish(bool closed){if(curves.Count>0)output.Add(new(curves,closed));curves=[];}
        void Add(Curve? curve){if(curve!=null)curves.Add(curve);}
        void LineTo(P p){if(p!=here)Add(new Line(here,p));here=p;}
        while(!n.End)
        {
            char next=n.Command();
            if(next!='\0')command=next;
            else if(command=='\0'||!n.HasNumber)throw new FormatException("Expected SVG path command.");
            bool relative=char.IsLower(command);char c=char.ToUpperInvariant(command);
            if(!started&&c!='M')throw new FormatException("Path must start with M.");
            P Pt(){P p=n.Point();return relative?here+p:p;}
            switch(c)
            {
                case 'M': Finish(false);here=Pt();start=here;started=true;command=relative?'l':'L';break;
                case 'L': LineTo(Pt());break;
                case 'H': {double x=n.Read();LineTo(new(relative?here.X+x:x,here.Y));break;}
                case 'V': {double y=n.Read();LineTo(new(here.X,relative?here.Y+y:y));break;}
                case 'C':
                {
                    P a=Pt(),b=Pt(),p=Pt();Add(new Bezier([here,a,b,p]));here=p;control=b;break;
                }
                case 'S':
                {
                    P a=previous is 'C' or 'S'?here*2-control:here,b=Pt(),p=Pt();
                    Add(new Bezier([here,a,b,p]));here=p;control=b;break;
                }
                case 'Q':
                {
                    P a=Pt(),p=Pt();Add(new Bezier([here,a,p]));here=p;control=a;break;
                }
                case 'T':
                {
                    P a=previous is 'Q' or 'T'?here*2-control:here,p=Pt();
                    Add(new Bezier([here,a,p]));here=p;control=a;break;
                }
                case 'A':
                {
                    double rx=n.Read(),ry=n.Read(),rotate=n.Read();
                    bool large=n.Flag(),sweep=n.Flag();P p=Pt();
                    Add(Elliptic.FromSvgArc(here,p,rx,ry,rotate,large,sweep));here=p;break;
                }
                case 'Z':
                    LineTo(start);Finish(true);here=start;command='\0';break;
                default:throw new FormatException($"Unsupported SVG path command: {command}");
            }
            // After close, another drawing command can begin at the subpath's closed point.
            previous=c;
        }
        Finish(false);return output;
    }
}
