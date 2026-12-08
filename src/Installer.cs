using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FolderKolor
{
    /// <summary>Instalación por usuario: no necesita permisos de administrador.</summary>
    static class Installer
    {
        const string MenuKeyFolder = @"Software\Classes\Directory\shell\FolderKolor";
        const string MenuKeyBackground = @"Software\Classes\Directory\Background\shell\FolderKolor";
        const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\FolderKolor";

        public static string InstalledMessage
        {
            get
            {
                return ExtensionSetup.IsInstalled
                    ? "¡Folder Kolor está instalado!\n\nHaz clic derecho sobre una carpeta → «Color de carpeta»."
                    : "¡Folder Kolor está instalado!\n\n" +
                      "Haz clic derecho sobre una carpeta → «Color de carpeta».\n" +
                      "En Windows 11: mantén Shift mientras haces clic derecho para ver el menú clásico.";
            }
        }

        public const string UninstallQuestion =
            "¿Desinstalar Folder Kolor?\n\nLas carpetas que coloreaste volverán a su icono normal.";

        static string ShortcutPath
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Folder Kolor.lnk"); }
        }

        public static bool IsInstalled
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(MenuKeyFolder))
                    return k != null && File.Exists(AppPaths.ExePath);
            }
        }

        public static void Install()
        {
            Directory.CreateDirectory(AppPaths.InstallDir);
            string self = Application.ExecutablePath;
            if (!SamePath(self, AppPaths.ExePath))
                File.Copy(self, AppPaths.ExePath, true);

            IconMaker.ExportAll(AppPaths.ClassicIconsDir);
            RegisterMenu(MenuKeyFolder);
            RegisterMenu(MenuKeyBackground);
            RegisterUninstallEntry();
            CreateShortcut();
        }

        public static void Uninstall()
        {
            // 1. Devolver las carpetas coloreadas a su icono original
            FolderColorizer.RemoveAll();

            // 2. Quitar menú, entrada de "Aplicaciones" y acceso directo
            Registry.CurrentUser.DeleteSubKeyTree(MenuKeyFolder, false);
            Registry.CurrentUser.DeleteSubKeyTree(MenuKeyBackground, false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false);
            try { if (File.Exists(ShortcutPath)) File.Delete(ShortcutPath); } catch { }

            // 3. Borrar los archivos (si nos estamos ejecutando desde ahí, se borran al cerrar)
            string dir = AppPaths.InstallDir;
            if (!Directory.Exists(dir)) return;
            if (Application.ExecutablePath.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase))
            {
                ProcessStartInfo psi = new ProcessStartInfo("cmd.exe",
                    "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + dir + "\"");
                psi.CreateNoWindow = true;
                psi.UseShellExecute = false;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                Process.Start(psi);
            }
            else
            {
                // El Explorador puede tener abiertos los iconos un instante: reintentar.
                for (int attempt = 0; attempt < 10 && Directory.Exists(dir); attempt++)
                {
                    try { Directory.Delete(dir, true); }
                    catch (IOException) { System.Threading.Thread.Sleep(300); }
                    catch (UnauthorizedAccessException) { System.Threading.Thread.Sleep(300); }
                }
            }
        }

        static void RegisterMenu(string keyPath)
        {
            Registry.CurrentUser.DeleteSubKeyTree(keyPath, false);
            using (RegistryKey root = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                root.SetValue("MUIVerb", "Color de carpeta");
                root.SetValue("Icon", Path.Combine(AppPaths.ClassicIconsDir, "app.ico"));
                root.SetValue("SubCommands", "");
                using (RegistryKey shell = root.CreateSubKey("shell"))
                {
                    int i = 1;
                    foreach (KolorColor c in Palette.All)
                    {
                        AddItem(shell, i.ToString("00") + c.Id, c.MenuLabel,
                                Path.Combine(AppPaths.ClassicIconsDir, c.Id + ".ico"), c.Id, false);
                        i++;
                    }
                    AddItem(shell, "99quitar", "Quitar color", null, "quitar", true);
                }
            }
        }

        static void AddItem(RegistryKey shell, string name, string label, string icon, string colorId, bool separatorBefore)
        {
            using (RegistryKey item = shell.CreateSubKey(name))
            {
                item.SetValue("MUIVerb", label);
                if (icon != null) item.SetValue("Icon", icon);
                if (separatorBefore) item.SetValue("CommandFlags", 0x20, RegistryValueKind.DWord);
                using (RegistryKey cmd = item.CreateSubKey("command"))
                    cmd.SetValue("", "\"" + AppPaths.ExePath + "\" --color " + colorId + " \"%V\"");
            }
        }

        static void RegisterUninstallEntry()
        {
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                k.SetValue("DisplayName", Program.Name);
                k.SetValue("DisplayVersion", Program.Version);
                k.SetValue("Publisher", Program.Name);
                k.SetValue("DisplayIcon", AppPaths.ExePath);
                k.SetValue("InstallLocation", AppPaths.InstallDir);
                k.SetValue("UninstallString", "\"" + AppPaths.ExePath + "\" --uninstall");
                k.SetValue("QuietUninstallString", "\"" + AppPaths.ExePath + "\" --uninstall --quiet");
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("EstimatedSize", (int)(DirSize(AppPaths.InstallDir) / 1024), RegistryValueKind.DWord);
            }
        }

        static void CreateShortcut()
        {
            object shell = null, link = null;
            try
            {
                Type t = Type.GetTypeFromProgID("WScript.Shell");
                shell = Activator.CreateInstance(t);
                link = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { ShortcutPath });
                Type lt = link.GetType();
                lt.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { AppPaths.ExePath });
                lt.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { AppPaths.InstallDir });
                lt.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "Colorea tus carpetas por prioridad" });
                lt.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch { /* el acceso directo es opcional */ }
            finally
            {
                if (link != null) Marshal.FinalReleaseComObject(link);
                if (shell != null) Marshal.FinalReleaseComObject(shell);
            }
        }

        static long DirSize(string dir)
        {
            long total = 0;
            foreach (string f in Directory.GetFiles(dir, "*", SearchOption.AllDirectories))
                total += new FileInfo(f).Length;
            return total;
        }

        static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
    }
}
