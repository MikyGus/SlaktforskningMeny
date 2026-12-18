using Slaktforskning.Forms;
using Slaktforskning.Services;
namespace Slaktforskning;
internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try { Application.Run(new MainForm(new CollectionService(AppContext.BaseDirectory))); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "Släktforskning – fel", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
