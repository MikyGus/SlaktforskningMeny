using Slaktforskning.Models;
using Slaktforskning.Services;
using Slaktforskning.Theme;
namespace Slaktforskning.Forms;
public sealed class MainForm : Form
{
    private readonly CollectionService service;
    private readonly Label status = new() { Dock = DockStyle.Fill, ForeColor = Color.White, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12,0,0,0) };
    public MainForm(CollectionService service)
    {
        this.service = service;
        Text = "Släktforskning"; StartPosition = FormStartPosition.CenterScreen; Size = new Size(900,700); MinimumSize = new Size(720,600); AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI",11); BackColor = Palette.Cream; Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount=1, RowCount=4, BackColor=Palette.Cream };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,100)); root.RowStyles.Add(new RowStyle(SizeType.Percent,100)); root.RowStyles.Add(new RowStyle(SizeType.Absolute,55)); root.RowStyles.Add(new RowStyle(SizeType.Absolute,32)); Controls.Add(root);
        var header = new Panel { Dock=DockStyle.Fill, BackColor=Palette.Navy, Margin=Padding.Empty };
        var logo = new PictureBox { Size=new Size(76,76), Location=new Point(16,12), SizeMode=PictureBoxSizeMode.Zoom }; var logoPath=service.Resolve("Assets/Logo.png"); if(File.Exists(logoPath)) logo.Image=Image.FromFile(logoPath); header.Controls.Add(logo);
        header.Controls.Add(new Label { Text="SLÄKTFORSKNING", Font=new Font("Georgia",28), ForeColor=Color.White, AutoSize=true, Location=new Point(105,12) });
        header.Controls.Add(new Label { Text="En samling svenska personregister", ForeColor=Color.White, AutoSize=true, Location=new Point(108,60) }); root.Controls.Add(header,0,0);
        var scroll = new Panel { Dock=DockStyle.Fill, AutoScroll=true, Padding=new Padding(20,8,20,8) }; root.Controls.Add(scroll,0,1);
        var list = new TableLayoutPanel { Dock=DockStyle.Top, AutoSize=true, AutoSizeMode=AutoSizeMode.GrowAndShrink, ColumnCount=1 }; scroll.Controls.Add(list);
        int available=0,total=0;
        foreach(var category in service.Config.Categories)
        {
            list.Controls.Add(new Label { Text=category.Name, Font=new Font("Georgia",18), ForeColor=Palette.Navy, AutoSize=true, Margin=new Padding(0,8,0,8) });
            int cols=category.Programs.Count==2?2:3;
            var grid=new TableLayoutPanel { Dock=DockStyle.Top, AutoSize=true, ColumnCount=cols, RowCount=(category.Programs.Count+cols-1)/cols, Margin=Padding.Empty };
            for(int i=0;i<cols;i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/cols));
            for(int i=0;i<category.Programs.Count;i++) { var p=category.Programs[i]; var missing=service.Missing(p); total++; if(missing==null)available++; grid.Controls.Add(Card(p,missing),i%cols,i/cols); }
            list.Controls.Add(grid);
        }
        var footer=new FlowLayoutPanel { Dock=DockStyle.Fill, Padding=new Padding(12,6,0,0) }; root.Controls.Add(footer,0,2);
        var info=new Button { Text="Om programmen", AutoSize=true, Height=34 }; info.Click += (_,_)=>MessageBox.Show(string.Join("\n", service.Config.Categories.SelectMany(c=>c.Programs).Select(p=>$"{p.Name} – {p.Version}")),"Om programmen"); footer.Controls.Add(info);
        var exit=new Button { Text="Avsluta", AutoSize=true, Height=34 }; exit.Click+=(_,_)=>Close(); footer.Controls.Add(exit);
        status.BackColor=Palette.Navy; status.Text=available==total?$"Samtliga {total} program är tillgängliga.":$"{available} av {total} program är tillgängliga."; root.Controls.Add(status,0,3);
    }
    private Button Card(ProgramConfig p,string? missing)
    {
        var b=new Button { Text=p.DisplayTitle+(missing==null?"":"\nEj tillgängligt"), AccessibleName=p.Name, Enabled=missing==null, Height=92, Dock=DockStyle.Fill, Margin=new Padding(3), FlatStyle=FlatStyle.Flat, BackColor=Color.White, ForeColor=Palette.Navy, Font=new Font("Georgia",19), TextAlign=ContentAlignment.MiddleCenter };
        b.FlatAppearance.BorderColor=Palette.Gold; b.FlatAppearance.MouseOverBackColor=Color.FromArgb(230,237,243);
        if(p.Illustration is string path && File.Exists(service.Resolve(path))) { using var image=Image.FromFile(service.Resolve(path)); b.Image=new Bitmap(image,new Size(76,48)); b.TextImageRelation=TextImageRelation.ImageBeforeText; }
        b.Click+=(_,_)=> { try {service.Launch(p);} catch(Exception ex){MessageBox.Show(this,ex.Message,p.Name,MessageBoxButtons.OK,MessageBoxIcon.Error);} };
        return b;
    }
}
