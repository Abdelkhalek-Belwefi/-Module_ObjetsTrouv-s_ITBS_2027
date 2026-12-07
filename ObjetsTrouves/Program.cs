using ObjetsTrouves.Forms;
using ObjetsTrouves.Services;
namespace ObjetsTrouves;
internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test")) { SelfTests.Run(); return; }
        using var mutex = new System.Threading.Mutex(true, "ObjetsTrouves_ITBS_Sprint1", out bool first);
        if (!first) { MessageBox.Show("Une instance est déjà ouverte."); return; }
        try { Application.Run(new LoginForm(new AppService())); }
        catch (Exception e) { MessageBox.Show(e.Message, "Démarrage impossible", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
