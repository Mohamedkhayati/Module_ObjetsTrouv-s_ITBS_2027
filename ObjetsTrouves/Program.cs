using ObjetsTrouves.Views;

namespace ObjetsTrouves;
internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test"))
        {
            SelfTests.Run();
            return;
        }

        using var mutex = new System.Threading.Mutex(true, "ObjetsTrouves_ITBS_Sprint1", out bool first);
        if (!first)
        {
            MessageBox.Show("Une instance est déjà ouverte.");
            return;
        }

        try
        {
            Application.Run(new LoginForm(new SprintController()));
        }
        catch (Exception e)
        {
            MessageBox.Show(e.Message + "\n\nVérifiez SQL Server et le fichier SqlServer.config. Consultez le README pour la configuration.", "Démarrage impossible", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
