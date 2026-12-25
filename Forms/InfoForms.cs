using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using Slaktforskning.Models;
using Slaktforskning.Services;
using Slaktforskning.Theme;
namespace Slaktforskning.Forms;
internal sealed class InfoForms(CollectionService service)
{
    private Form Dialog(string title,int width=700,int height=470)=>new(){Text=title,Size=new Size(width,height),MinimumSize=new Size(500,350),StartPosition=FormStartPosition.CenterParent,Font=new Font("Segoe UI",11),BackColor=Palette.Cream,AutoScaleMode=AutoScaleMode.Dpi,ShowInTaskbar=false};
    private static Button Button(string text,Action action,Form owner){var b=new Button{Text=text,AutoSize=true,MinimumSize=new Size(120,35),FlatStyle=FlatStyle.Flat,BackColor=Color.White,ForeColor=Palette.Navy,Margin=new Padding(4)};b.FlatAppearance.BorderColor=Palette.Gold;b.Click+=(_,_)=>{try{action();}catch(Exception ex){LocalState.Log(ex,text);MessageBox.Show(owner,ex.Message,text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}};return b;}
    private static void Open(string path){if(!File.Exists(path)&&!Directory.Exists(path))throw new FileNotFoundException("Filen eller katalogen finns inte: "+path);if(Directory.Exists(path)){
        string target=ExplorerPath(path);
        var start=new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe")){UseShellExecute=false};
        start.ArgumentList.Add(target);
        using var explorer=Process.Start(start);
        return;
    }
    using var process=Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}
    [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
    private static extern uint QueryDosDevice(string lpDeviceName, StringBuilder lpTargetPath, int ucchMax);
    // Explorer can run in another logon/elevation context where SUBST is not visible.
    // Resolve only the directory passed to Explorer; never change legacy program paths.
    private static string ExplorerPath(string path)
    {
        var full=Path.GetFullPath(path);
        for(int i=0;i<8;i++){
            var root=Path.GetPathRoot(full);
            if(root==null || root.Length!=3 || root[1]!=':')break;
            var buffer=new StringBuilder(32768);
            if(QueryDosDevice(root[..2],buffer,buffer.Capacity)==0)break;
            var mapping=buffer.ToString().Split('\0')[0];
            const string prefix=@"\??\";
            if(!mapping.StartsWith(prefix,StringComparison.Ordinal) || mapping.Length<7 || mapping[5]!=':' || mapping[6]!='\\')break;
            var resolved=Path.GetFullPath(Path.Combine(mapping[prefix.Length..],full[root.Length..]));
            if(string.Equals(resolved,full,StringComparison.OrdinalIgnoreCase) || !Directory.Exists(resolved))break;
            full=resolved;
        }
        return full;
    }
    private static void AddCloseFooter(Form f,Control content)
    {
        var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty};
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        f.Controls.Add(layout);layout.Controls.Add(content,0,0);
        var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,AutoSizeMode=AutoSizeMode.GrowAndShrink,FlowDirection=FlowDirection.RightToLeft,WrapContents=false,Padding=new Padding(8)};
        var close=Button("Stäng",f.Close,f);footer.Controls.Add(close);layout.Controls.Add(footer,0,1);f.CancelButton=close;
    }
    private static Label Heading(string text)=>new(){Text=text,AutoSize=true,Font=new Font("Georgia",18),ForeColor=Palette.Navy,Margin=new Padding(4,8,4,12)};
    private static FlowLayoutPanel Stack()=>new(){Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,AutoScroll=true,Padding=new Padding(16)};
    public void Programs(Form owner){using var f=Dialog("Om programmen",760,480);var split=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,40));split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,60));AddCloseFooter(f,split);var tree=new TreeView{Dock=DockStyle.Fill,HideSelection=false};split.Controls.Add(tree,0,0);var detail=Stack();split.Controls.Add(detail,1,0);TreeNode? first=null;
        foreach(var c in service.Config.Categories){var parent=tree.Nodes.Add(c.Name);foreach(var p in c.Programs){var n=parent.Nodes.Add(p.DisplayTitle);n.Tag=p;first??=n;}}tree.ExpandAll();
        void Show(ProgramConfig? p){while(detail.Controls.Count>0)detail.Controls[0].Dispose();if(p==null){detail.Controls.Add(Heading("Välj ett program"));return;}detail.Controls.Add(Heading(p.Name));var missing=service.Missing(p);detail.Controls.Add(new Label{AutoSize=true,Text=$"Version: {p.Version}\nDatabasdatum: {p.DatabaseDate??"Okänt"}{(p.Id=="1890"?" (rapporterat, ej verifierat utgivningsdatum)":"")}\nStatus: {missing??"Tillgängligt"}",MaximumSize=new Size(390,0)});var launch=Button("Starta program",()=>service.Launch(p),f);launch.Enabled=missing==null;detail.Controls.Add(launch);
            var dir=service.Resolve(p.Directory);var manuals=Directory.Exists(dir)?Directory.GetFiles(dir,"*.pdf",SearchOption.TopDirectoryOnly):Array.Empty<string>();detail.Controls.Add(new Label{AutoSize=true,Text=manuals.Length==0?"Ingen PDF-manual hittades.":"Originalmanualer och hjälptexter:"});foreach(var file in manuals)detail.Controls.Add(Button(Path.GetFileName(file),()=>Open(file),f));}
        tree.AfterSelect+=(_,e)=>Show(e.Node?.Tag as ProgramConfig);if(first!=null)tree.SelectedNode=first;else Show(null);f.ShowDialog(owner);}
    public void Help(Form owner)
    {
        using var f=Dialog("Hjälp");
        var panel=Stack();AddCloseFooter(f,panel);panel.Controls.Add(Heading("Användning och underhåll"));
        
        panel.Controls.Add(
            Button(
                "Kontrollera samlingens filer",
                () =>
                {
                    using var integrityForm =
                        new IntegrityForm(service);

                    integrityForm.ShowDialog(f);
                },
                f));
        panel.Controls.Add(
            Button(
                "Kopiera samlingen till datorn",
                () =>
                {
                    using var copyForm =
                        new CollectionCopyForm(
                            AppContext.BaseDirectory);

                    copyForm.ShowDialog(f);
                },
                f));

        var manual=Button("Läs användarmanual",()=>Open(service.Resolve("Läs mig.pdf")),f);
        manual.Enabled=File.Exists(service.Resolve("Läs mig.pdf"));
        panel.Controls.Add(manual);
        panel.Controls.Add(Button("Öppna programkatalogen",()=>Open(service.Resolve("Program")),f));
        var backups=Button("Öppna säkerhetskopiorna",()=>Open(service.Resolve("Säkerhetskopior")),f);
        backups.Enabled=Directory.Exists(service.Resolve("Säkerhetskopior"));
        panel.Controls.Add(backups);
        panel.Controls.Add(Button("Visa loggfil",()=>{
            if(!File.Exists(LocalState.LogPath))
            {
                MessageBox.Show(f,"Ingen fellogg har skapats ännu.","Loggfil");
                return;
            }
           Open(LocalState.LogPath);
        },f));
        f.ShowDialog(owner);
    }
    public void About(Form owner)
    {        
        using var f=Dialog("Om samlingen", 720, 690);
        var panel=Stack();
        AddCloseFooter(f,panel);
        panel.Controls.Add(Heading("Släktforskning"));
        int total=service.Config.Categories.Sum(c=>c.Programs.Count);
        string storage="Okänt";
        try
        {
            var drive=new DriveInfo(Path.GetPathRoot(service.Root)!);
            storage=$"{drive.AvailableFreeSpace/1073741824d:F2} GiB ledigt";
        }
        catch(Exception ex)
        {
            LocalState.Log(ex,"Lagringsinformation");
        }
        panel.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(590,0),Text=$"En samling svenska personregister\n{total} släktforskningsprogram\nSammanställd i december 2026\nStartmeny: {typeof(InfoForms).Assembly.GetName().Version?.ToString(3)}\n\nLagringsplats: {service.Root}\n{storage}"});
        panel.Controls.Add(new Label{AutoSize=true,MaximumSize=new Size(550,0),Text="Illustrationerna är genererade kulturhistoriska motiv, inte autentiska arkivfotografier."});

        // Julhälsning
        panel.Controls.Add(new Panel
        {
            BackColor = Palette.Gold,
            Width = 580,
            Height = 2,
            Margin = new Padding(4, 18, 4, 12)
        });

        panel.Controls.Add(Heading("God jul, pappa!"));

        panel.Controls.Add(new Label
        {
            AutoSize = true,
            MaximumSize = new Size(580, 0),
            ForeColor = Palette.Navy,
            Font = new Font("Segoe UI", 11),
            Text = """
        Jag har samlat dina släktforskningsprogram och gett dem ett nytt gemensamt hem, så att du kan fortsätta utforska vår historia utan att behöva bekymra dig om gamla installationer och nya datorer.

        Förhoppningsvis kommer den här samlingen att ge dig många fler trevliga stunder bland människor, platser och berättelser från gångna tider.

        Det förflutna har fortfarande mycket kvar att berätta.

        God jul 2026!

        Mikael
        """
        });

        f.ShowDialog(owner);
    }
}
