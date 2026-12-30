using System;
using System.IO;
using System.Reflection;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Foley
{
    sealed partial class Game : FrameworkElement
    {
        const string Ink="081820", Navy="0D252E", Cream="FFEBC3", Paper="FFF2D4", Sun="FFBE32", Coral="FE5739", Sky="6CE3D0", Muted="9FBAB9", White="FFFAE8";
        static double Sin(double a){return Math.Sin(a);}
        static double Cos(double a){return Math.Cos(a);}
        static double Limit(double x,double min=0,double max=1){return x<min?min:x>max?max:x;}
        static double Ease(double x){x=Limit(x);return x*x*(3-2*x);}
        static double Lerp(double a,double b,double u){return a+(b-a)*u;}
        static string Pad(int i){return i.ToString("00");}
        static Random rng=new Random();
        DrawingContext d;
        static Dictionary<string,SolidColorBrush> brushes=new Dictionary<string,SolidColorBrush>();
        static Dictionary<string,Pen> pens=new Dictionary<string,Pen>();
        static Dictionary<string,Geometry> paths=new Dictionary<string,Geometry>();
        static Dictionary<string,FormattedText> types=new Dictionary<string,FormattedText>();
        static Dictionary<string,Geometry> glyphs=new Dictionary<string,Geometry>();
        static CultureInfo zh=CultureInfo.GetCultureInfo("zh-CN");
        static Typeface[] fonts={
            new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Noto Sans SC, DengXian, SimHei"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            new Typeface(new FontFamily("Microsoft YaHei UI, Microsoft YaHei, Noto Sans SC, DengXian, SimHei"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),
            new Typeface(new FontFamily("Impact, Bahnschrift, Arial Black"),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),
            new Typeface(new FontFamily("Bahnschrift, Arial"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal),
            new Typeface(new FontFamily("Consolas, Courier New"),FontStyles.Normal,FontWeights.Bold,FontStretches.Normal)
        };
        static SolidColorBrush B(string c)
        {
            if(c==null)return null;
            SolidColorBrush b;
            if(!brushes.TryGetValue(c,out b)){
                b=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+c));b.Freeze();brushes[c]=b;
            }
            return b;
        }
        static Pen P(string c,double w)
        {
            if(w<=0||c==null)return null;
            string key=c+"."+w;
            Pen p;
            if(!pens.TryGetValue(key,out p)){
                p=new Pen(B(c),w){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round,LineJoin=PenLineJoin.Round};
                p.Freeze();if(pens.Count>1400)pens.Clear();pens[key]=p;
            }
            return p;
        }
        void Box(double x,double y,double w,double h,string fill,double r=0,string edge=null,double border=0)
        {
            if(w<=0||h<=0)return;
            d.DrawRoundedRectangle(B(fill),P(edge,border),new Rect(x,y,w,h),r,r);
        }
        void Gradient(double x,double y,double w,double h,string c1,string c2,bool vertical=true)
        {
            LinearGradientBrush g=new LinearGradientBrush(B(c1).Color,B(c2).Color,vertical?90:0);g.Freeze();
            d.DrawRectangle(g,null,new Rect(x,y,w,h));
        }
        void Oval(double x,double y,double a,double b,string fill,string edge=null,double w=0)
        {
            d.DrawEllipse(B(fill),P(edge,w),new Point(x,y),Math.Abs(a),Math.Abs(b));
        }
        void Dot(double x,double y,double r,string c,string edge=null,double w=0){Oval(x,y,r,r,c,edge,w);}
        void Line(double x,double y,double x2,double y2,string c,double w=3)
        {d.DrawLine(P(c,w),new Point(x,y),new Point(x2,y2));}
        void Poly(string c,string stroke,double thick,params double[] xy)
        {
            StreamGeometry g=new StreamGeometry();
            using(StreamGeometryContext k=g.Open()){
                k.BeginFigure(new Point(xy[0],xy[1]),true,true);
                for(int i=2;i<xy.Length;i+=2)k.LineTo(new Point(xy[i],xy[i+1]),true,false);
            }
            g.Freeze();d.DrawGeometry(B(c),P(stroke,thick),g);
        }
        void Tri(string c,params double[]xy){Poly(c,null,0,xy);}
        void Shape(string f,string fill,string stroke=null,double thick=0)
        {
            Geometry geom;
            if(!paths.TryGetValue(f,out geom)){
                geom=Geometry.Parse(f);geom.Freeze();paths[f]=geom;
            }
            d.DrawGeometry(B(fill),P(stroke,thick),geom);
        }
        void Curve(double x,double y,double x1,double y1,double x2,double y2,string col,double w)
        {
            StreamGeometry g=new StreamGeometry();
            using(StreamGeometryContext c=g.Open()){
                c.BeginFigure(new Point(x,y),false,false);
                c.QuadraticBezierTo(new Point(x1,y1),new Point(x2,y2),true,false);
            }
            g.Freeze();d.DrawGeometry(null,P(col,w),g);
        }
        void At(double x,double y,double zoom=1,double angle=0,double ys=0)
        {
            if(ys==0)ys=zoom;
            double a=angle*Math.PI/180,co=Cos(a),si=Sin(a);
            MatrixTransform m=new MatrixTransform(new Matrix(zoom*co,zoom*si,-ys*si,ys*co,x,y));m.Freeze();
            d.PushTransform(m);
        }
        void Op(double opacity){d.PushOpacity(Limit(opacity));}
        new void Clip(double x,double y,double w,double h,double r=0)
        {RectangleGeometry g=new RectangleGeometry(new Rect(x,y,w,h),r,r);g.Freeze();d.PushClip(g);}
        void Pop(int count=1){for(int i=0;i<count;i++)d.Pop();}
        static FormattedText Words(string s,double sz,string col,int font)
        {
            string k=s+"|"+sz+"|"+font+col;
            FormattedText ft;
            if(!types.TryGetValue(k,out ft)){
                ft=new FormattedText(s,zh,FlowDirection.LeftToRight,fonts[font],sz,B(col),1.0);
                if(types.Count>3200)types.Clear();
                types[k]=ft;
            }
            return ft;
        }
        void Txt(string s,double x,double y,double sz,string col=Paper,int align=0,int font=0,double max=0)
        {
            if(string.IsNullOrEmpty(s))return;
            FormattedText ft=Words(s,sz,col,font);
            double w=ft.WidthIncludingTrailingWhitespace;
            bool scale=max>0&&w>max;
            if(scale){At(x,y,max/w);x=y=0;}
            d.DrawText(ft,new Point(x-w*(align+1)/2,y-ft.Height/2));
            if(scale)Pop();
        }
        void Type(string s,double x,double y,double sz,string fill,string edge,double border,int font=0,double skew=0,int align=0)
        {
            FormattedText f=Words(s,sz,White,font);
            string key=s+"#"+font+"@"+sz;
            Geometry g;
            if(!glyphs.TryGetValue(key,out g)){
                g=f.BuildGeometry(new Point(0,0));g.Freeze();if(glyphs.Count>600)glyphs.Clear();glyphs[key]=g;
            }
            At(x,y);d.PushTransform(new SkewTransform(skew,0));At(-f.Width*(align+1)/2,-f.Height/2);
            if(edge!=fill&&border>0){
                d.DrawGeometry(null,P(edge,border),g);d.DrawGeometry(B(fill),P(fill,.75),g);
            }else d.DrawGeometry(B(fill),P(edge,border),g);
            Pop(3);
        }
        void OutlineText(string text,double x,double y,double size,string color,double angle=0)
        {
            At(x,y,1,angle);
            Type(text,0,4,size,Ink,Ink,8,0,-8);
            Type(text,0,0,size,color,color,1.2,0,-8);Pop();
        }
        void Star(double x,double y,double r,string col,string edge=null,double w=0,int n=5,double ratio=.49,double spin=0)
        {
            double[] a=new double[n*4];
            for(int i=0;i<n*2;i++){
                double t=i*Math.PI/n-Math.PI*.5+spin;
                double rr=i%2==0?r:r*ratio;
                a[i*2]=x+Cos(t)*rr; a[i*2+1]=y+Sin(t)*rr;
            }
            Poly(col,edge,w,a);
        }
        void Spark(double x,double y,double r,string col=Sun)
        {Tri(col,x,y-r*1.4,x+r*.24,y-r*.2,x+r,y,x+r*.24,y+r*.2,x,y+r*1.4,x-r*.24,y+r*.2,x-r,y,x-r*.24,y-r*.2);}
        void Stripe(double x,double y,double width,double h,string color)
        {
            Clip(x,y,width,h);
            for(double i=x-h;i<x+width;i+=h*2)Tri(color,i,y+h,i+h,y+h,i+h*2,y,i+h,y);
            Pop();
        }

        const string Black="09141F", Red="EA4029", Gold="FFC32D",Dark="122738",Deep="0B1F2B",Ice="89E5ED";
        static BitmapSource poster;
        static BitmapSource[] scenery=new BitmapSource[4];
        static BitmapSource Load(string name){
            using(Stream file=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".png")){
                BitmapImage img=new BitmapImage();img.BeginInit();img.CacheOption=BitmapCacheOption.OnLoad;
                img.StreamSource=file;img.EndInit();img.Freeze();return img;
            }
        }
        static void Artwork(){
            if(poster!=null)return;
            poster=Load("cover");
            BitmapSource sheet=Load("sets");
            int w=sheet.PixelWidth/2,h=sheet.PixelHeight/2;
            for(int j=0;j<4;j++){
                CroppedBitmap tile=new CroppedBitmap(sheet,new Int32Rect(j%2*w+2,j/2*h+2,w-4,h-4));
                tile.Freeze();scenery[j]=tile;
            }
        }
        void Cover(BitmapSource b,double x,double y,double w,double h,double align=.5){
            double scale=Math.Max(w/b.PixelWidth,h/b.PixelHeight);
            double ww=b.PixelWidth*scale,hh=b.PixelHeight*scale;
            Clip(x,y,w,h);
            d.DrawImage(b,new Rect(x+(w-ww)*.5,y+(h-hh)*align,ww,hh));Pop();
        }
        void Slash(double x,double y,double w,double h,string c,double tilt=10){
            Tri(c,x+tilt,y,x+w,y,x+w-tilt,y+h,x,y+h);
        }
        void Rivet(double x,double y,double r=5){
            Dot(x,y,r,"53697A",Black,1.7);
            Line(x-r*.49,y+r*.49,x+r*.49,y-r*.49,Black,1.7);
        }
        void Dash(V a,V b,double step,string col,double weight=3){
            double l=(b-a).Len;V v=(b-a).Unit;
            for(double i=0;i<l;i+=step){
                V p=a+v*i,q=a+v*Math.Min(l,i+step*.54);Line(p.X,p.Y,q.X,q.Y,col,weight);
            }
        }
        void Ring(double x,double y,double r,string c,double w,int pieces=28,double a=0,double length=.63){
            for(int i=0;i<pieces;i++){
                double t=a+i*Math.PI*2/pieces,t2=t+length*2*Math.PI/pieces;
                Line(x+r*Cos(t),y+r*Sin(t),x+r*Cos(t2),y+r*Sin(t2),c,w);
            }
        }
        void Arrow(double x,double y,double angle,double length,string color,double w=7){
            At(x,y,1,angle);
            Line(0,0,length,0,Black,w+5);Poly(Black,Black,4,length+14,0,length-5,-11,length-5,11);
            Line(0,0,length,0,color,w);Tri(color,length+14,0,length-6,-10,length-6,10);Pop();
        }
    }
}
