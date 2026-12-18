using System.ComponentModel;
using System.Drawing.Drawing2D;
using Slaktforskning.Theme;
namespace Slaktforskning.Controls;
internal sealed class HeritageButton : Button
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Image? Artwork {get;set;}
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string? Subtitle {get;set;}
    private bool hover, pressed;
    public HeritageButton() { SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true); FlatStyle=FlatStyle.Flat; FlatAppearance.BorderSize=0; BackColor=Palette.Cream; ForeColor=Palette.Navy; Cursor=Cursors.Hand; }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=false;pressed=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);pressed=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);pressed=false;Invalidate();}
    protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
    protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
    protected override void OnEnabledChanged(EventArgs e){base.OnEnabledChanged(e);Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics; g.Clear(BackColor); g.SmoothingMode=SmoothingMode.AntiAlias;
        if(Width<10||Height<10)return;
        float scale=DeviceDpi/96f; int inset=Math.Max(2,(int)(3*scale));
        var box=new Rectangle(inset,inset,Width-2*inset-1,Height-2*inset-1);
        int d=Math.Min(Math.Min(box.Width,box.Height),Math.Max(8,(int)(18*scale)));
        using var path=new GraphicsPath(); path.AddArc(box.Left,box.Top,d,d,180,90); path.AddArc(box.Right-d,box.Top,d,d,270,90); path.AddArc(box.Right-d,box.Bottom-d,d,d,0,90); path.AddArc(box.Left,box.Bottom-d,d,d,90,90); path.CloseFigure();
        using var fill=new SolidBrush(!Enabled?Color.FromArgb(232,230,224):pressed?Color.FromArgb(212,224,233):hover?Color.FromArgb(235,241,245):Color.White);
        using var pen=new Pen(Focused?Palette.Navy:Palette.Gold,Focused?2:1); g.FillPath(fill,path);g.DrawPath(pen,path);
        int pad=(int)((Subtitle==null?6:10)*scale); var text=new Rectangle(box.X+pad,box.Y+pad,Math.Max(1,box.Width-2*pad),Math.Max(1,box.Height-2*pad));
        if(Artwork!=null && box.Width>180*scale){int w=Math.Min((int)(125*scale),box.Width/3); int h=Math.Min(text.Height,(int)(w*(double)Artwork.Height/Artwork.Width)); g.DrawImage(Artwork,new Rectangle(text.X,text.Y+(text.Height-h)/2,w,h)); text.X+=w+pad;text.Width=Math.Max(1,text.Width-w-pad);}
        var color=Enabled?Palette.Navy:Color.DimGray;
        var flags=TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix;
        if(Subtitle!=null){int sub=(int)(23*scale); var top=new Rectangle(text.X,text.Y,text.Width,Math.Max(1,text.Height-sub)); TextRenderer.DrawText(g,Text,Font,top,color,flags); using var sf=new Font("Segoe UI",10); TextRenderer.DrawText(g,Enabled?Subtitle:"Ej tillgängligt",sf,new Rectangle(text.X,top.Bottom,text.Width,sub),color,flags);}
        else TextRenderer.DrawText(g,Text,Font,text,color,flags);
        if(Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(box,-5,-5));
    }
    protected override void Dispose(bool disposing){if(disposing)Artwork?.Dispose();base.Dispose(disposing);}
}
