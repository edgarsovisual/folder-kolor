using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace FolderKolor
{
    /// <summary>
    /// Instala la extensión de Windows 11 (paquete MSIX firmado) que va incrustada en el .exe.
    /// Solo existe en la versión publicada en GitHub; la de la Microsoft Store se instala desde la Store.
    /// </summary>
    static class ExtensionSetup
    {
        const string PackageResource = "FolderKolor.Package";
        const string CertResource = "FolderKolor.Cert";
        const string SideloadPackageName = "FolderKolor"; // Identity Name del paquete de GitHub

        public static bool IsWindows11 { get { return Environment.OSVersion.Version.Build >= 22000; } }

        /// <summary>Este .exe trae el paquete incrustado y el sistema es Windows 11.</summary>
        public static bool IsAvailable { get { return IsWindows11 && HasResource(PackageResource); } }

        public static bool IsInstalled { get { return File.Exists(AppPaths.AliasPath); } }

        public static void Install()
        {
            string tmp = Path.Combine(Path.GetTempPath(), "FolderKolor-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            try
            {
                string package = Extract(PackageResource, Path.Combine(tmp, "FolderKolor.msixbundle"));
                string cer = Extract(CertResource, Path.Combine(tmp, "FolderKolor.cer"));

                // 1. Confiar en el certificado (una sola vez, pide permiso de administrador)
                X509Certificate2 cert = new X509Certificate2(cer);
                if (!IsTrusted(cert)) TrustCertificate(cer);

                // 2. Recordar las carpetas coloreadas con la versión clásica para conservarlas
                Dictionary<string, List<string>> previous = ClassicColors();

                // 3. Instalar (o actualizar) el paquete
                RunPowerShell("Add-AppxPackage -Path '" + package.Replace("'", "''") + "' -ForceApplicationShutdown");

                // 4. Retirar el menú clásico (si estaba) y volver a pintar sus carpetas con la extensión
                if (Installer.IsInstalled) Installer.Uninstall();
                foreach (KeyValuePair<string, List<string>> kv in previous)
                    RunAlias("--color " + kv.Key + " " + QuoteAll(kv.Value) + " --quiet");
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }
        }

        public static void Uninstall()
        {
            // Devolver las carpetas a su icono normal antes de quitar el paquete (sus iconos se borran con él)
            if (IsInstalled)
            {
                try { RunAlias("--remove-all --quiet"); } catch { }
            }
            RunPowerShell("Get-AppxPackage -Name '" + SideloadPackageName + "' | Remove-AppxPackage");
            if (Installer.IsInstalled) Installer.Uninstall();
        }

        // ------------------------------------------------------------------

        static Dictionary<string, List<string>> ClassicColors()
        {
            Dictionary<string, List<string>> byColor = new Dictionary<string, List<string>>();
            if (PackageInfo.IsPackaged) return byColor;
            foreach (string folder in Tracking.Load())
            {
                string id = null;
                try { if (Directory.Exists(folder)) id = FolderColorizer.GetColorId(folder); } catch { }
                if (id == null) continue;
                if (!byColor.ContainsKey(id)) byColor[id] = new List<string>();
                byColor[id].Add(folder);
            }
            return byColor;
        }

        static string QuoteAll(List<string> paths)
        {
            StringBuilder sb = new StringBuilder();
            foreach (string p in paths)
                sb.Append(" \"").Append(p.TrimEnd('\\')).Append('"');
            return sb.ToString().Trim();
        }

        static bool HasResource(string name)
        {
            return Assembly.GetExecutingAssembly().GetManifestResourceInfo(name) != null;
        }

        static string Extract(string resource, string path)
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource))
            {
                if (s == null) throw new InvalidOperationException("Este ejecutable no incluye la extensión de Windows 11.");
                using (FileStream f = File.Create(path)) s.CopyTo(f);
            }
            return path;
        }

        static bool IsTrusted(X509Certificate2 cert)
        {
            foreach (StoreName name in new StoreName[] { StoreName.TrustedPeople, StoreName.Root })
            {
                X509Store store = new X509Store(name, StoreLocation.LocalMachine);
                try
                {
                    store.Open(OpenFlags.ReadOnly);
                    if (store.Certificates.Find(X509FindType.FindByThumbprint, cert.Thumbprint, false).Count > 0)
                        return true;
                }
                finally { store.Close(); }
            }
            return false;
        }

        static void TrustCertificate(string cerPath)
        {
            ProcessStartInfo psi = new ProcessStartInfo("certutil.exe",
                "-addstore -f TrustedPeople \"" + cerPath + "\"");
            psi.Verb = "runas";
            psi.UseShellExecute = true;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            try
            {
                using (Process p = Process.Start(psi))
                {
                    p.WaitForExit();
                    if (p.ExitCode != 0)
                        throw new InvalidOperationException("No se pudo registrar el certificado (código " + p.ExitCode + ").");
                }
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) // el usuario pulsó "No" en el aviso de administrador
                    throw new OperationCanceledException(
                        "Se canceló el permiso de administrador.\n\nWindows lo necesita una sola vez para " +
                        "confiar en el certificado de Folder Kolor y poder instalar la extensión.");
                throw;
            }
        }

        static void RunPowerShell(string command)
        {
            string script = "$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'; " + command;
            ProcessStartInfo psi = new ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " +
                Convert.ToBase64String(Encoding.Unicode.GetBytes(script)));
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardOutput = true;
            using (Process p = Process.Start(psi))
            {
                p.StandardOutput.ReadToEndAsync();
                string err = p.StandardError.ReadToEnd();
                p.WaitForExit();
                if (p.ExitCode != 0)
                    throw new InvalidOperationException("Windows no pudo completar la operación:\n\n" + CleanError(err));
            }
        }

        static string CleanError(string err)
        {
            if (string.IsNullOrEmpty(err)) return "(sin detalles)";
            if (err.StartsWith("#< CLIXML")) return "Error de PowerShell. Ejecuta de nuevo para ver más detalles.";
            return err.Length > 900 ? err.Substring(0, 900) + "…" : err.Trim();
        }

        static void RunAlias(string arguments)
        {
            ProcessStartInfo psi = new ProcessStartInfo(AppPaths.AliasPath, arguments);
            psi.UseShellExecute = false;
            using (Process p = Process.Start(psi))
                p.WaitForExit(60000);
        }
    }
}
