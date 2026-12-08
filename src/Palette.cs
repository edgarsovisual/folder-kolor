using System;
using System.Drawing;
using System.IO;

namespace FolderKolor
{
    sealed class KolorColor
    {
        public readonly string Id;
        public readonly string Priority;
        public readonly string ColorName;
        public readonly Color Value;

        public KolorColor(string id, string priority, string colorName, Color value)
        {
            Id = id; Priority = priority; ColorName = colorName; Value = value;
        }

        public string MenuLabel { get { return Priority + " (" + ColorName + ")"; } }
    }

    static class Palette
    {
        // El orden aquí es el orden del menú contextual.
        public static readonly KolorColor[] All = new KolorColor[]
        {
            new KolorColor("rojo",     "Urgente",     "rojo",     Color.FromArgb(229,  57,  53)),
            new KolorColor("naranja",  "Alta",        "naranja",  Color.FromArgb(245, 124,   0)),
            new KolorColor("amarillo", "Media",       "amarillo", Color.FromArgb(251, 192,  45)),
            new KolorColor("verde",    "Baja",        "verde",    Color.FromArgb( 67, 160,  71)),
            new KolorColor("azul",     "Información", "azul",     Color.FromArgb( 30, 136, 229)),
            new KolorColor("morado",   "Ideas",       "morado",   Color.FromArgb(142,  36, 170)),
            new KolorColor("gris",     "En pausa",    "gris",     Color.FromArgb(117, 117, 117)),
        };

        public static KolorColor Find(string id)
        {
            foreach (KolorColor c in All)
                if (string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase)) return c;
            return null;
        }
    }

    static class AppPaths
    {
        static string LocalAppData
        {
            get { return Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData); }
        }

        // ---- Instalación clásica (menú del registro), usada en Windows 10
        public static string InstallDir      { get { return Path.Combine(LocalAppData, "Programs", "FolderKolor"); } }
        public static string ExePath         { get { return Path.Combine(InstallDir, "FolderKolor.exe"); } }
        public static string ClassicIconsDir { get { return Path.Combine(InstallDir, "icons"); } }

        // ---- Extensión de Windows 11 (paquete MSIX)
        /// <summary>Ruta del alias que crea el paquete; existe solo si la extensión está instalada.</summary>
        public static string AliasPath
        {
            get { return Path.Combine(LocalAppData, "Microsoft", "WindowsApps", "folderkolor.exe"); }
        }

        /// <summary>
        /// Datos (iconos y lista de carpetas). Con el paquete se usa su carpeta LocalState: es una ruta
        /// real (sin virtualizar), estable entre actualizaciones, y el Explorador puede leer los iconos.
        /// </summary>
        public static string DataDir
        {
            get
            {
                return PackageInfo.IsPackaged
                    ? Path.Combine(LocalAppData, "Packages", PackageInfo.FamilyName, "LocalState")
                    : InstallDir;
            }
        }

        public static string IconsDir     { get { return Path.Combine(DataDir, "icons"); } }
        public static string AppIcon      { get { return Path.Combine(IconsDir, "app.ico"); } }
        public static string TrackingFile { get { return Path.Combine(DataDir, "carpetas.txt"); } }
        public static string IconFor(string id) { return Path.Combine(IconsDir, id + ".ico"); }

        /// <summary>Carpetas de iconos que se consideran "de Folder Kolor" al quitar un color.</summary>
        public static string[] OurIconDirs
        {
            get
            {
                return string.Equals(IconsDir, ClassicIconsDir, StringComparison.OrdinalIgnoreCase)
                    ? new string[] { ClassicIconsDir }
                    : new string[] { IconsDir, ClassicIconsDir };
            }
        }
    }

    /// <summary>Detecta si el programa corre con identidad de paquete (extensión de Windows 11).</summary>
    static class PackageInfo
    {
        static bool checkedOnce;
        static string familyName;

        public static bool IsPackaged { get { return FamilyName != null; } }

        public static string FamilyName
        {
            get
            {
                if (!checkedOnce)
                {
                    checkedOnce = true;
                    try
                    {
                        uint len = 0;
                        if (GetCurrentPackageFamilyName(ref len, null) == ERROR_INSUFFICIENT_BUFFER)
                        {
                            System.Text.StringBuilder sb = new System.Text.StringBuilder((int)len);
                            if (GetCurrentPackageFamilyName(ref len, sb) == 0) familyName = sb.ToString();
                        }
                    }
                    catch (EntryPointNotFoundException) { }
                }
                return familyName;
            }
        }

        const int ERROR_INSUFFICIENT_BUFFER = 122;

        [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        static extern int GetCurrentPackageFamilyName(ref uint length, System.Text.StringBuilder name);
    }
}
