using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace FolderKolor
{
    /// <summary>Aplica o quita el color de una carpeta mediante su desktop.ini.</summary>
    static class FolderColorizer
    {
        const string Section = ".ShellClassInfo";
        const string BackupSection = "FolderKolor";

        public static void SetColor(string folder, string colorId)
        {
            folder = NormalizeFolder(folder);
            if (string.Equals(colorId, "quitar", StringComparison.OrdinalIgnoreCase))
            {
                RemoveColor(folder);
                Tracking.Remove(folder);
                return;
            }
            KolorColor c = Palette.Find(colorId);
            if (c == null) throw new ArgumentException("Color desconocido: " + colorId);
            ApplyIcon(folder, IconMaker.EnsureIcon(c));
            Tracking.Add(folder);
        }

        static string NormalizeFolder(string folder)
        {
            folder = folder.Trim().Trim('"');
            if (folder.Length == 2 && folder[1] == ':') folder += "\\";
            folder = Path.GetFullPath(folder);
            if (!Directory.Exists(folder))
                throw new DirectoryNotFoundException("No se encontró la carpeta:\n" + folder);
            string root = Path.GetPathRoot(folder);
            if (string.Equals(root.TrimEnd('\\'), folder.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("No se puede colorear la raíz de una unidad (" + folder + ").");
            return folder.TrimEnd('\\');
        }

        static void ApplyIcon(string folder, string iconPath)
        {
            string ini = Path.Combine(folder, "desktop.ini");

            // 1. Guardar el icono personalizado que tuviera antes (p. ej. Documentos) para restaurarlo luego.
            if (File.Exists(ini))
            {
                FileAttributes original = File.GetAttributes(ini);
                File.SetAttributes(ini, FileAttributes.Normal);
                string current = Read(ini, Section, "IconResource");
                if (current.Length == 0)
                {
                    string file = Read(ini, Section, "IconFile");
                    string index = Read(ini, Section, "IconIndex");
                    if (file.Length > 0) current = file + "," + (index.Length > 0 ? index : "0");
                }
                if (current.Length > 0 && !IsOurs(current) && Read(ini, BackupSection, "PreviousIcon").Length == 0)
                    Write(ini, BackupSection, "PreviousIcon", current);
                Write(ini, Section, "IconFile", null);   // claves antiguas que tendrían prioridad
                Write(ini, Section, "IconIndex", null);
                Flush(ini);
                File.SetAttributes(ini, original | FileAttributes.Hidden | FileAttributes.System);
            }

            // 2. Asignar el icono con la función de Windows (la de Propiedades → Personalizar).
            //    A diferencia de escribir el desktop.ini a mano, invalida la caché del Explorador,
            //    así que el color se ve al instante incluso en la vista de iconos grandes.
            if (SetFolderIcon(folder, iconPath, 0)) return;

            // 3. Respaldo: escribir el desktop.ini a mano.
            if (File.Exists(ini)) File.SetAttributes(ini, FileAttributes.Normal);
            else File.WriteAllText(ini, "[" + Section + "]\r\n", Encoding.Unicode); // UTF-16 para rutas con acentos
            Write(ini, Section, "IconResource", iconPath + ",0");
            Flush(ini);
            File.SetAttributes(ini, FileAttributes.Hidden | FileAttributes.System | FileAttributes.Archive);
            PathMakeSystemFolder(folder); // Explorer solo lee desktop.ini si la carpeta es ReadOnly/System
            Notify(folder);
        }

        /// <summary>Quita el color solo si fue puesto por Folder Kolor. Devuelve true si hizo algo.</summary>
        public static bool RemoveColor(string folder)
        {
            string ini = Path.Combine(folder, "desktop.ini");
            if (!File.Exists(ini)) return false;
            if (!IsOurs(Read(ini, Section, "IconResource"))) return false;

            // 1. Volver al icono anterior (o al normal) con la función de Windows, para que se vea al instante.
            string previous = Read(ini, BackupSection, "PreviousIcon");
            bool viaApi;
            if (previous.Length > 0)
            {
                int comma = previous.LastIndexOf(',');
                int index = 0;
                string file = previous;
                if (comma > 0 && int.TryParse(previous.Substring(comma + 1).Trim(), out index))
                    file = previous.Substring(0, comma);
                viaApi = SetFolderIcon(folder, file, index);
            }
            else
            {
                viaApi = SetFolderIcon(folder, null, 0);
            }

            // 2. Ordenar el desktop.ini: quitar nuestra copia de seguridad y la clave vacía que deja la API.
            if (!File.Exists(ini))
            {
                // La API ya borró el desktop.ini vacío: quitar también la marca de carpeta personalizada.
                PathUnmakeSystemFolder(folder);
                Notify(folder);
                return true;
            }
            FileAttributes original = File.GetAttributes(ini);
            File.SetAttributes(ini, FileAttributes.Normal);
            if (!viaApi || previous.Length == 0)
                Write(ini, Section, "IconResource", previous.Length > 0 ? previous : null);
            Write(ini, BackupSection, null, null);
            Flush(ini);

            if (!HasContent(ini))
            {
                File.Delete(ini);
                PathUnmakeSystemFolder(folder);
            }
            else
            {
                File.SetAttributes(ini, original | FileAttributes.Hidden | FileAttributes.System);
            }
            Notify(folder);
            return true;
        }

        /// <summary>
        /// SHGetSetFolderCustomSettings con FCSM_ICONFILE: lo que usa Windows en Propiedades → Personalizar.
        /// iconFile null quita el icono personalizado.
        /// </summary>
        static bool SetFolderIcon(string folder, string iconFile, int index)
        {
            FOLDERCUSTOMSETTINGS s = new FOLDERCUSTOMSETTINGS();
            s.dwSize = (uint)Marshal.SizeOf(typeof(FOLDERCUSTOMSETTINGS));
            s.dwMask = FCSM_ICONFILE;
            s.pszIconFile = iconFile;
            s.iIconIndex = index;
            try { return SHGetSetFolderCustomSettings(ref s, folder, FCS_FORCEWRITE) == 0; }
            catch (EntryPointNotFoundException) { return false; }
        }

        const uint FCSM_ICONFILE = 0x10;
        const uint FCS_FORCEWRITE = 0x2;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct FOLDERCUSTOMSETTINGS
        {
            public uint dwSize;
            public uint dwMask;
            public IntPtr pvid;
            public string pszWebViewTemplate;
            public uint cchWebViewTemplate;
            public string pszWebViewTemplateVersion;
            public string pszInfoTip;
            public uint cchInfoTip;
            public IntPtr pclsid;
            public uint dwFlags;
            public string pszIconFile;
            public uint cchIconFile;
            public int iIconIndex;
            public string pszLogo;
            public uint cchLogo;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHGetSetFolderCustomSettings(ref FOLDERCUSTOMSETTINGS pfcs, string pszPath, uint dwReadWrite);

        static bool IsOurs(string iconResource)
        {
            foreach (string dir in AppPaths.OurIconDirs)
                if (iconResource.StartsWith(dir + "\\", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        /// <summary>Color de Folder Kolor que tiene la carpeta (p. ej. "rojo"), o null.</summary>
        public static string GetColorId(string folder)
        {
            string ini = Path.Combine(folder, "desktop.ini");
            if (!File.Exists(ini)) return null;
            string res = Read(ini, Section, "IconResource");
            if (!IsOurs(res)) return null;
            int comma = res.LastIndexOf(',');
            string file = comma > 0 ? res.Substring(0, comma) : res;
            KolorColor c = Palette.Find(Path.GetFileNameWithoutExtension(file));
            return c == null ? null : c.Id;
        }

        /// <summary>Quita el color de todas las carpetas registradas. Devuelve cuántas restauró.</summary>
        public static int RemoveAll()
        {
            int n = 0;
            foreach (string folder in Tracking.Load())
            {
                try
                {
                    if (Directory.Exists(folder) && RemoveColor(folder)) n++;
                    Tracking.Remove(folder);
                }
                catch { /* sin permisos: se deja en la lista para intentarlo otra vez */ }
            }
            return n;
        }

        static bool HasContent(string ini)
        {
            foreach (string raw in File.ReadAllLines(ini))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("[") || line.StartsWith(";")) continue;
                return true;
            }
            return false;
        }

        static string Read(string ini, string section, string key)
        {
            StringBuilder sb = new StringBuilder(2048);
            GetPrivateProfileString(section, key, "", sb, (uint)sb.Capacity, ini);
            return sb.ToString().Trim();
        }

        static void Write(string ini, string section, string key, string value)
        {
            if (!WritePrivateProfileString(section, key, value, ini))
                throw new IOException("No se pudo escribir en " + ini +
                    " (código " + Marshal.GetLastWin32Error() + "). ¿Tienes permiso sobre esta carpeta?");
        }

        static void Flush(string ini) { WritePrivateProfileString(null, null, null, ini); }

        static void Notify(string folder)
        {
            SHChangeNotify(SHCNE_UPDATEITEM, SHCNF_PATHW | SHCNF_FLUSH, folder, IntPtr.Zero);
            string parent = Path.GetDirectoryName(folder);
            if (!string.IsNullOrEmpty(parent))
                SHChangeNotify(SHCNE_UPDATEDIR, SHCNF_PATHW | SHCNF_FLUSH, parent, IntPtr.Zero);
        }

        const int SHCNE_UPDATEDIR = 0x00001000;
        const int SHCNE_UPDATEITEM = 0x00002000;
        const uint SHCNF_PATHW = 0x0005;
        const uint SHCNF_FLUSH = 0x1000;

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern void SHChangeNotify(int wEventId, uint uFlags, string dwItem1, IntPtr dwItem2);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        static extern bool PathMakeSystemFolder(string path);

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        static extern bool PathUnmakeSystemFolder(string path);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool WritePrivateProfileString(string section, string key, string value, string file);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern uint GetPrivateProfileString(string section, string key, string def,
                                                   StringBuilder result, uint size, string file);
    }

    /// <summary>Lista de carpetas coloreadas, para poder restaurarlas al desinstalar.</summary>
    static class Tracking
    {
        static T Locked<T>(Func<T> action)
        {
            // Con selección múltiple Explorer lanza varios procesos a la vez.
            using (Mutex m = new Mutex(false, "Local\\FolderKolor.Tracking"))
            {
                try { m.WaitOne(5000); } catch (AbandonedMutexException) { }
                try { return action(); }
                finally { try { m.ReleaseMutex(); } catch (ApplicationException) { } }
            }
        }

        public static List<string> Load()
        {
            return Locked(delegate { return LoadUnlocked(); });
        }

        public static void Add(string folder)
        {
            Locked(delegate
            {
                List<string> list = LoadUnlocked();
                if (!Contains(list, folder)) { list.Add(folder); Save(list); }
                return true;
            });
        }

        public static void Remove(string folder)
        {
            Locked(delegate
            {
                List<string> list = LoadUnlocked();
                list.RemoveAll(delegate(string f) { return string.Equals(f, folder, StringComparison.OrdinalIgnoreCase); });
                Save(list);
                return true;
            });
        }

        static bool Contains(List<string> list, string folder)
        {
            foreach (string f in list)
                if (string.Equals(f, folder, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static List<string> LoadUnlocked()
        {
            List<string> list = new List<string>();
            if (!File.Exists(AppPaths.TrackingFile)) return list;
            foreach (string line in File.ReadAllLines(AppPaths.TrackingFile, Encoding.UTF8))
            {
                string f = line.Trim();
                if (f.Length > 0 && !Contains(list, f)) list.Add(f);
            }
            return list;
        }

        static void Save(List<string> list)
        {
            Directory.CreateDirectory(AppPaths.InstallDir);
            File.WriteAllLines(AppPaths.TrackingFile, list.ToArray(), Encoding.UTF8);
        }
    }
}
