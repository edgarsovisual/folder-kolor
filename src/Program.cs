using System;
using System.Collections.Generic;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Folder Kolor")]
[assembly: System.Reflection.AssemblyDescription("Colorea carpetas de Windows por prioridad")]
[assembly: System.Reflection.AssemblyProduct("Folder Kolor")]
[assembly: System.Reflection.AssemblyCopyright("Gratis para todos")]
[assembly: System.Reflection.AssemblyVersion("1.1.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.1.0.0")]

namespace FolderKolor
{
    static class Program
    {
        public const string Name = "Folder Kolor";
        public const string Version = "1.1.0";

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
                {
                    if (args.Length < 3)
                        throw new ArgumentException("Uso: FolderKolor.exe --color <color|quitar> \"<carpeta>\" [\"<carpeta>\" ...]");
                    // Varias carpetas a la vez (selección múltiple en el Explorador)
                    List<string> errors = new List<string>();
                    for (int i = 2; i < args.Length; i++)
                    {
                        if (args[i].StartsWith("--")) continue;
                        try { FolderColorizer.SetColor(args[i], args[1]); }
                        catch (Exception ex) { errors.Add(ex.Message); }
                    }
                    if (errors.Count > 0)
                    {
                        if (!quiet)
                            MessageBox.Show(string.Join("\n\n", errors.ToArray()), Name,
                                MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return 1;
                    }
                    return 0;
                }

                case "--remove-all":
                {
                    int n = FolderColorizer.RemoveAll();
                    if (!quiet)
                        MessageBox.Show("Se quitó el color de " + n + " carpeta(s).", Name,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;
                }

                case "--export-assets":
                    IconMaker.ExportPackageAssets(args.Length > 1 ? args[1] : "Assets");
                    return 0;

                case "--install":
                    if (HasFlag(args, "--classic") || !ExtensionSetup.IsAvailable) Installer.Install();
                    else ExtensionSetup.Install();
                    if (!quiet)
                        MessageBox.Show(Installer.InstalledMessage, Name, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;

                case "--uninstall":
                    if (!quiet && MessageBox.Show(Installer.UninstallQuestion, Name,
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                        return 0;
                    if (ExtensionSetup.IsInstalled && !PackageInfo.IsPackaged) ExtensionSetup.Uninstall();
                    else Installer.Uninstall();
                    if (!quiet)
                        MessageBox.Show("Folder Kolor se desinstaló correctamente.", Name,
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return 0;

                case "--export-icons":
                    IconMaker.ExportAll(args.Length > 1 ? args[1] : "icons");
                    return 0;

                default:
                    throw new ArgumentException("Comando desconocido: " + args[0] +
                        "\n\nComandos: --install, --uninstall, --color <color|quitar> \"<carpeta>\"..., " +
                        "--remove-all, --export-icons <carpeta>, --export-assets <carpeta>");
            }
        }
    }
}
