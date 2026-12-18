using System.Drawing.Drawing2D;
using Slaktforskning.Models;
using Slaktforskning.Services;
using Slaktforskning.Theme;
using Slaktforskning.Controls;
namespace Slaktforskning.Forms;
public sealed class MainForm : Form
{
    private readonly CollectionService service;
    private readonly ToolTip tips=new();
    private readonly List<HeritageButton> cards=new();
    public MainForm(CollectionService service)
    {
        this.service=service;
        Text="Släktforskning"; StartPosition=FormStartPosition.CenterScreen; Size=new Size(900,700); MinimumSize=new Size(720,600); AutoScaleMode=AutoScaleMode.Dpi;
        Font=new Font("Segoe UI",11); BackColor=Palette.Cream; Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,BackColor=Palette.Cream,Margin=Padding.Empty};
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,106));root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.RowStyles.Add(new RowStyle(SizeType.Absolute,55));root.RowStyles.Add(new RowStyle(SizeType.Absolute,32));Controls.Add(root);
        var header=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Navy,Margin=Padding.Empty};root.Controls.Add(header,0,0);

        var landscape = LoadArt("Assets/Illustrations/Header.png");

        if (landscape != null)
        {
            header.Paint += (_, e) =>
            {
                int w = Math.Max(0, header.Width - 535);

                if (w == 0 || header.Height <= 0)
                    return;

                int x = header.Width - w;

                var imageRect = new Rectangle(
                    x,
                    0,
                    w,
                    header.Height);

                e.Graphics.DrawImage(landscape, imageRect);

                int fadeWidth = Math.Min(
                    w,
                    Math.Max(1, (int)(200 * DeviceDpi / 96f)));

                var fadeRect = new Rectangle(
                    x,
                    0,
                    fadeWidth,
                    header.Height);

                using var fadeBrush = new LinearGradientBrush(
                    fadeRect,
                    Palette.Navy,
                    Color.FromArgb(0, Palette.Navy),
                    LinearGradientMode.Horizontal);

                fadeBrush.InterpolationColors = new ColorBlend
                {
                    Colors = new[]
                    {
                Palette.Navy,
                Palette.Navy,
                Color.FromArgb(200, Palette.Navy),
                Color.FromArgb(60, Palette.Navy),
                Color.FromArgb(0, Palette.Navy)
            },
                    Positions = new[]
                    {
                0.0f,
                0.08f,
                0.30f,
                0.70f,
                1.0f
            }
                };

                e.Graphics.FillRectangle(fadeBrush, fadeRect);

                // Säkerställ att bildens vänstra kant
                // har exakt samma färg som sidhuvudet.
                int solidWidth = Math.Min(
                    fadeWidth,
                    Math.Max(1, (int)(6 * DeviceDpi / 96f)));

                using var solidBrush = new SolidBrush(Palette.Navy);

                e.Graphics.FillRectangle(
                    solidBrush,
                    x,
                    0,
                    solidWidth,
                    header.Height);
            };

            header.Resize += (_, _) => header.Invalidate();
            header.Disposed += (_, _) => landscape.Dispose();
        }

        var logo=new PictureBox{Size=new Size(78,78),Location=new Point(16,12),SizeMode=PictureBoxSizeMode.Zoom,Image=LoadArt("Assets/Logo.png")};logo.Disposed+=(_,_)=>logo.Image?.Dispose();header.Controls.Add(logo);
        header.Controls.Add(new Label{Text="SLÄKTFORSKNING",Font=new Font("Georgia",28),ForeColor=Color.White,AutoSize=true,Location=new Point(105,12)});
        header.Controls.Add(new Label{Text="En samling svenska personregister",ForeColor=Color.White,AutoSize=true,Location=new Point(108,60)});
        var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(20,8,20,8)};root.Controls.Add(scroll,0,1);
        var list=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,ColumnCount=1,Margin=Padding.Empty};list.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Controls.Add(list);
        int available=0,total=0;var grids=new List<TableLayoutPanel>();
        foreach(var category in service.Config.Categories){
            var title=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=2,Margin=new Padding(0,5,0,3)};title.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));title.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            title.Controls.Add(new Label{Text=category.Name,Font=new Font("Georgia",18),ForeColor=Palette.Navy,AutoSize=true,Margin=new Padding(0,4,10,4)},0,0);
            title.Controls.Add(new Panel{BackColor=Palette.Gold,Height=2,Dock=DockStyle.None,Anchor=AnchorStyles.Left|AnchorStyles.Right,Margin=new Padding(0,0,3,0)},1,0);list.Controls.Add(title);
            int cols=category.Programs.Count==2?2:3;int rows=(category.Programs.Count+cols-1)/cols;if(rows==0)continue;
            var grid=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=cols,RowCount=rows,Margin=Padding.Empty};grids.Add(grid);
            for(int i=0;i<cols;i++)grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/cols));for(int i=0;i<rows;i++)grid.RowStyles.Add(new RowStyle(SizeType.Absolute,106));
            for(int i=0;i<category.Programs.Count;i++){var p=category.Programs[i];var missing=service.Missing(p);total++;if(missing==null)available++;grid.Controls.Add(Card(p,category.Name,missing),i%cols,i/cols);}list.Controls.Add(grid);
        }
        scroll.Resize+=(_,_)=>{int rows=grids.Sum(g=>g.RowCount);if(rows==0)return;int h=Math.Clamp((scroll.ClientSize.Height-(int)(110*DeviceDpi/96f))/rows,(int)(90*DeviceDpi/96f),(int)(150*DeviceDpi/96f));foreach(var g in grids)foreach(RowStyle r in g.RowStyles)r.Height=h;};
        var footer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,Padding=new Padding(10,4,10,4)};footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));root.Controls.Add(footer,0,2);
        var actions=new FlowLayoutPanel{Dock=DockStyle.Fill,WrapContents=false,Margin=Padding.Empty};footer.Controls.Add(actions,0,0);
        actions.Controls.Add(Action("Hjälp",95,()=>new InfoForms(service).Help(this)));actions.Controls.Add(Action("Om programmen",180,()=>new InfoForms(service).Programs(this)));actions.Controls.Add(Action("Om samlingen",165,()=>new InfoForms(service).About(this)));
        footer.Controls.Add(Action("Avsluta",100,Close),1,0);
        var status=new Label{Dock=DockStyle.Fill,BackColor=Palette.Navy,ForeColor=Color.White,TextAlign=ContentAlignment.MiddleLeft,Padding=new Padding(12,0,0,0),Margin=Padding.Empty,Text=available==total?$"✓  Samtliga {total} program är tillgängliga.":$"⚠  {available} av {total} program är tillgängliga."};root.Controls.Add(status,0,3);
        LocalState.Restore(this);FormClosing+=(_,_)=>LocalState.Save(this);
    }
    private Image? LoadArt(string path){try{var f=service.Resolve(path);if(!File.Exists(f))return null;using var image=Image.FromFile(f);return new Bitmap(image);}catch(Exception ex){LocalState.Log(ex,"Läsa illustration");return null;}}
    private HeritageButton Card(ProgramConfig p,string category,string? missing){var b=new HeritageButton{Text=p.DisplayTitle,Subtitle=category,AccessibleName=p.Name,Enabled=missing==null,Dock=DockStyle.Fill,Margin=new Padding(3),Font=new Font("Georgia",23,FontStyle.Bold),Artwork=p.Illustration==null?null:LoadArt(p.Illustration)};cards.Add(b);tips.SetToolTip(b,missing??p.Name);b.Click+=(_,_)=>Run(()=>service.Launch(p),p.Name);return b;}
    private HeritageButton Action(string text,int width,Action action){var b=new HeritageButton{Text=text,Width=width,Height=39,Font=new Font("Segoe UI",11),Margin=new Padding(2)};b.Click+=(_,_)=>Run(action,text);return b;}
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        => NavigateCards(keyData) || base.ProcessCmdKey(ref msg,keyData);
    protected override bool ProcessDialogKey(Keys keyData)
        => NavigateCards(keyData) || base.ProcessDialogKey(keyData);
    private bool NavigateCards(Keys keyData)
    {
        if(keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down)
        {
            var current=cards.FirstOrDefault(b=>b.Focused);
            if(current!=null)
            {
                Point Center(Control b)=>b.PointToScreen(new Point(b.Width/2,b.Height/2));
                var origin=Center(current);
                var candidates=cards.Where(b=>b!=current && b.Enabled && b.Visible)
                    .Select(b=>new { Button=b, X=Center(b).X-origin.X, Y=Center(b).Y-origin.Y });
                int tolerance=Math.Max(4,current.Height/3);
                var next=keyData switch {
                    Keys.Left=>candidates.Where(x=>x.X<0 && Math.Abs(x.Y)<tolerance).OrderBy(x=>-x.X).FirstOrDefault(),
                    Keys.Right=>candidates.Where(x=>x.X>0 && Math.Abs(x.Y)<tolerance).OrderBy(x=>x.X).FirstOrDefault(),
                    Keys.Up=>candidates.Where(x=>x.Y < -tolerance).OrderBy(x=>Math.Abs(x.Y)).ThenBy(x=>Math.Abs(x.X)).FirstOrDefault(),
                    _=>candidates.Where(x=>x.Y > tolerance).OrderBy(x=>Math.Abs(x.Y)).ThenBy(x=>Math.Abs(x.X)).FirstOrDefault()
                };
                next?.Button.Focus();
                return true;
            }
        }
        return false;
    }
    private void Run(Action action,string title){try{action();}catch(Exception ex){LocalState.Log(ex,title);MessageBox.Show(this,ex.Message,title,MessageBoxButtons.OK,MessageBoxIcon.Error);}}
    protected override void Dispose(bool disposing){if(disposing)tips.Dispose();base.Dispose(disposing);}
}
