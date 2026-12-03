$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$brand = Join-Path $repo 'Assets\BetweenUs\Branding'
$launcher = Join-Path $repo 'launcher\src\main\res\mipmap-mdpi'
New-Item -ItemType Directory -Force -Path $brand | Out-Null
if ($PSVersionTable.PSEdition -eq 'Desktop') { Add-Type -AssemblyName System.Drawing }
$drawingDir = Split-Path -Parent ([System.Drawing.Bitmap].Assembly.Location)
$drawing = @([System.Drawing.Bitmap].Assembly.Location, [System.Drawing.Color].Assembly.Location, (Join-Path $drawingDir 'System.Private.Windows.GdiPlus.dll'), (Join-Path $drawingDir 'System.Private.Windows.Core.dll'))
$source = @'
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
public static class BetweenUsIconBuilder {
    static GraphicsPath Profile() {
        var p = new GraphicsPath();
        p.StartFigure();
        p.AddBezier(65,438,68,390,78,360,112,342);
        p.AddBezier(112,342,133,331,163,324,177,309);
        p.AddBezier(177,309,187,299,186,287,180,277);
        p.AddBezier(180,277,166,266,158,249,157,235);
        p.AddBezier(157,235,150,226,147,216,151,207);
        p.AddBezier(151,207,153,201,161,198,166,196);
        p.AddBezier(166,196,153,180,148,163,155,146);
        p.AddBezier(155,146,164,126,187,115,211,118);
        p.AddBezier(211,118,236,121,253,140,258,164);
        p.AddBezier(258,164,261,175,269,181,277,187);
        p.AddBezier(277,187,284,193,282,199,274,202);
        p.AddBezier(274,202,280,204,291,207,292,213);
        p.AddBezier(292,213,293,218,281,220,274,220);
        p.AddBezier(274,220,276,226,273,232,266,236);
        p.AddBezier(266,236,260,241,254,245,245,246);
        p.AddBezier(245,246,237,247,229,244,222,240);
        p.AddBezier(222,240,219,256,218,270,220,281);
        p.AddBezier(220,281,224,296,244,305,265,314);
        p.AddBezier(265,314,282,328,289,348,286,380);
        p.AddBezier(286,380,280,400,273,420,270,438);
        p.CloseFigure();
        return p;
    }
    static void FillProfile(Graphics g,float scale,float tx,float ty,bool mirror) {
        using(var p=Profile()) using(var m=mirror?new Matrix(-scale,0,0,scale,g.VisibleClipBounds.Width-tx,ty):new Matrix(scale,0,0,scale,tx,ty)) using(var b=new SolidBrush(Color.FromArgb(250,248,247))) {
            p.Transform(m); g.FillPath(b,p);
        }
    }
    static Bitmap Render(int size,bool circular,bool solidBackground) {
        var bmp=new Bitmap(size,size,PixelFormat.Format32bppArgb);
        using(var g=Graphics.FromImage(bmp)) {
            g.SmoothingMode=SmoothingMode.AntiAlias; g.PixelOffsetMode=PixelOffsetMode.HighQuality; g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.Clear(Color.Transparent); float u=size/512f;
            if(solidBackground) { using(var b=new SolidBrush(Color.FromArgb(5,7,10))) g.FillRectangle(b,0,0,size,size); }
            else if(circular) {
                using(var b=new SolidBrush(Color.FromArgb(5,7,10))) g.FillEllipse(b,11*u,11*u,490*u,490*u);
                using(var pen=new Pen(Color.FromArgb(42,47,56),3*u)) g.DrawEllipse(pen,12.5f*u,12.5f*u,487*u,487*u);
                using(var clip=new GraphicsPath()) { clip.AddEllipse(11*u,11*u,490*u,490*u); g.SetClip(clip); }
            }
            float sourceScale=(circular?0.72f:0.53f)*u;
            float tx=circular?20*u:(256-256*0.53f)*u;
            float ty=circular?65*u:(216-279*0.53f)*u;
            FillProfile(g,sourceScale,tx,ty,false); FillProfile(g,sourceScale,tx,ty,true);
            using(var pen=new Pen(Color.FromArgb(214,24,43),4*u)) { pen.StartCap=LineCap.Round; pen.EndCap=LineCap.Round; g.DrawLine(pen,236*u,212*u,276*u,212*u); }
            using(var b=new SolidBrush(Color.FromArgb(235,28,46))) g.FillEllipse(b,246*u,202*u,20*u,20*u);
            using(var b=new SolidBrush(Color.FromArgb(255,120,126))) g.FillEllipse(b,252*u,208*u,8*u,8*u);
            if(circular) g.ResetClip();
        }
        return bmp;
    }
    public static void Save(string path,int size,bool circular,bool background) { using(var bmp=Render(size,circular,background)) bmp.Save(path,ImageFormat.Png); }
}
'@
if ($PSVersionTable.PSEdition -eq 'Desktop') {
    Add-Type -AssemblyName System.Drawing
    Add-Type -TypeDefinition $source -ReferencedAssemblies System.Drawing
} else {
    Add-Type -TypeDefinition $source -ReferencedAssemblies $drawing
}
[BetweenUsIconBuilder]::Save((Join-Path $brand 'BetweenUs-AppIcon.png'),512,$true,$false)
[BetweenUsIconBuilder]::Save((Join-Path $brand 'BetweenUs-Adaptive-Foreground.png'),432,$false,$false)
[BetweenUsIconBuilder]::Save((Join-Path $brand 'BetweenUs-Adaptive-Background.png'),432,$false,$true)
[BetweenUsIconBuilder]::Save((Join-Path $launcher 'app_icon.png'),96,$true,$false)
[BetweenUsIconBuilder]::Save((Join-Path $launcher 'ic_launcher_foreground.png'),108,$false,$false)
[BetweenUsIconBuilder]::Save((Join-Path $launcher 'ic_launcher_background.png'),108,$false,$true)
Write-Output 'Generated 512px Unity source icon, 432px adaptive layers, and 96/108px Android launcher resources.'
