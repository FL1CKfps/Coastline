// Coastline 1.0. Original vector header and app icon. GPL-3.0-or-later.
using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

internal static class CoastArt {
    static Color C(string s){return (Color)ColorConverter.ConvertFromString("#"+s);}
    static Brush B(string s){return new SolidColorBrush(C(s));}
    static void Path(DrawingContext d,string fill,string path) {d.DrawGeometry(B(fill),null,Geometry.Parse(path));}
    public static void Save(BitmapSource im,string file,bool ico) {
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(im));
        using(var mem=new MemoryStream()){
            png.Save(mem);
            using(var f=new BinaryWriter(File.Create(file))){
                if(ico) {
                    f.Write((ushort)0); f.Write((ushort)1); f.Write((ushort)1); f.Write(0);
                    f.Write((ushort)1); f.Write((ushort)32); f.Write((int)mem.Length); f.Write(22);
                }
                f.Write(mem.ToArray());
            }
        }
    }
    public static BitmapSource Paint(bool icon) {
        int w=icon?256:856,h=icon?256:148;
        var vis=new DrawingVisual();
        using(var d=vis.RenderOpen()) {
            if(icon) {
                d.DrawRoundedRectangle(B("0E1F31"),null,new Rect(0,0,256,256),56,56);
                d.DrawEllipse(new LinearGradientBrush(C("FFDC8C"),C("FA687F"),90),null,new Point(135,107),72,72);
                Path(d,"0E1F31","M30,145 Q88,90 140,135 T240,105 L240,225 30,225Z");
                for(int y=0;y<2;y++){
                    d.PushTransform(new TranslateTransform(0,36*y));
                    d.DrawGeometry(null,new Pen(B(y==0?"64F2D3":"4AABCB"),17){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round},Geometry.Parse("M40,153 Q85,116 128,151 T216,140")); d.Pop();
                }
            }else {
                var sky=new LinearGradientBrush(C("383366"), C("FF9A70"),90);
                sky.GradientStops.Add(new GradientStop(C("C35383"),0.49));
                d.DrawRectangle(sky,null,new Rect(0,0,w,113));
                var glow=new RadialGradientBrush(C("8EFFB266"),C("00FFB266"));
                d.DrawEllipse(glow,null,new Point(649,83),163,115);
                d.DrawEllipse(new LinearGradientBrush(C("FFF8AD"),C("FF996C"),90),null,new Point(649,84),52,52);
                for(int i=0;i<4;i++) d.DrawRectangle(B("F18870"),null,new Rect(592,82+i*8,114,1+i*0.5));
                var rng=new Random(45);
                foreach(var i in new int[]{0,1}) {
                    int x=318;
                    while(x<w) {
                        int width=rng.Next(8,27);
                        int max=(int)Math.Min(67,12+Math.Abs(x-647)*0.51);
                        int high=rng.Next(7,max);
                        var brush=B(i==0?"7D4265":"2D2A50");
                        d.DrawRectangle(brush,null,new Rect(x,113-high,width,high));
                        if(high>35) {
                            d.DrawRectangle(brush,null,new Rect(x+4,109-high,width-8,5));
                            d.DrawRectangle(brush,null,new Rect(x+6,97-high,1,14));
                        }
                        for(int a=3;a<width-2;a+=5) for(int b=4;b<high-2;b+=5)
                            if(rng.Next(5)==1) d.DrawRectangle(B(i==0?"EC8784":"F79A86"),null,new Rect(x+a,113-high+b,2,1.5));
                        x+=width+rng.Next(0,5);
                    }
                }
                d.DrawRectangle(new LinearGradientBrush(C("643D69"),C("142034"),90),null,new Rect(0,112,w,36));
                for(int i=0;i<115;i++) d.DrawRectangle(B(i%3==0?"D46B82":"93618B"),null,new Rect(rng.Next(350,w),rng.Next(113,h),rng.Next(3,38),1));
                for(int i=0;i<24;i++) d.DrawRectangle(B(i%2==0?"FFA47D":"FF7C76"),null,new Rect(rng.Next(601,661),rng.Next(113,144),rng.Next(4,55),1.4));
                Path(d,"181D34","M440 127 L850 106 862 113 440 132Z M510 124 h5 v19 h-5Z M576 120 h5 v17 h-5Z M724 114 h5 v14 h-5Z M782 112 h5 v13 h-5Z");
                foreach(int i in new int[]{0,1}) {
                    d.PushTransform(new TranslateTransform(i==0?776:486,i==0?38:67));
                    d.PushTransform(new ScaleTransform(i==0?1:-0.64,i==0?1:0.72));
                    Path(d,"10182B","M0,0 Q15,33 18,120 L33,120 Q23,38 0,0Z M-1,0 Q-54,-23 -79,18 Q-57,3 -41,5 L-36,1 L-37,6 Q-18,1 -1,5 Q-40,6 -48,48 Q-34,29 -24,26 L-20,17 L-20,23 L-1,5 Q-19,27 -8,60 Q-7,38 3,8 Q34,20 46,51 Q47,14 9,3 Q40,0 63,17 Q51,-10 8,-4 Q18,-23 48,-32 Q12,-33 1,-8 Q-23,-39 -59,-23 Q-23,-19 -1,0Z");
                    d.Pop(); d.Pop();
                }
                Path(d,"10182B","M665 148 Q750 121 792 126 L860 112 860 148Z");
                var fade=new LinearGradientBrush(C("111C2B"),C("00111C2B"),0);
                fade.GradientStops.Add(new GradientStop(C("122033"),0.30));
                fade.GradientStops.Add(new GradientStop(C("ED152236"),0.37));
                fade.GradientStops.Add(new GradientStop(C("00152236"),0.72));
                d.DrawRectangle(fade,null,new Rect(0,0,w,h));
            }
        }
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bmp.Render(vis);bmp.Freeze();return bmp;
    }
}
