using System;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Folder Kolor")]
[assembly: System.Reflection.AssemblyDescription("Colorea carpetas de Windows por prioridad")]
[assembly: System.Reflection.AssemblyProduct("Folder Kolor")]
[assembly: System.Reflection.AssemblyCopyright("Gratis para todos")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

namespace FolderKolor
{
    static class Program
    {
        public const string Name = "Folder Kolor";
        public const string Version = "1.0.0";

        [STAThread]
        static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                if (args.Length > 0)
                    return RunCommand(args);
                Application.Run(new MainForm());
                return 0;
            }
            catch (Exception ex)
            {
                // Con --quiet (instalación silenciosa o compilación automática) no se muestra ninguna ventana.
                if (!HasFlag(args, "--quiet"))
                    MessageBox.Show(ex.Message, Name, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        static bool HasFlag(string[] args, string flag)
        {
            foreach (string a in args)
                if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static int RunCommand(string[] args)
        {
            bool quiet = HasFlag(args, "--quiet");
            switch (args[0].ToLowerInvariant())
            {
                case "--color":
                    if (args.Length < 3)
                        throw new ArgumentException("Uso: FolderKolor.exe --color <color|quitar> \"<carpeta>\"");
                    FolderColorizer.SetColor(args[2], args[1]);
                    return 0;

                case "--install":
                    Installer.Install();
                    if (!quiet)
                        MessageBox.Show(Installer.InstalledMessage, Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;

                case "--uninstall":
                    if (!quiet && MessageBox.Show(Installer.UninstallQuestion, Name,
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return 0;
                    Installer.Uninstall();
                    if (!quiet)
                        MessageBox.Show("Folder Kolor se desinstaló correctamente.", Name,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;

                case "--export-icons":
                    IconMaker.ExportAll(args.Length > 1 ? args[1] : "icons");
                    return 0;

                default:
                    throw new ArgumentException("Comando desconocido: " + args[0] +
                        "\n\nComandos: --install, --uninstall, --color <color|quitar> \"<carpeta>\", --export-icons <carpeta>");
            }
        }
    }
}
