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
        public static string InstallDir
        {
            get
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "Programs", "FolderKolor");
            }
        }
        public static string ExePath      { get { return Path.Combine(InstallDir, "FolderKolor.exe"); } }
        public static string IconsDir     { get { return Path.Combine(InstallDir, "icons"); } }
        public static string AppIcon      { get { return Path.Combine(IconsDir, "app.ico"); } }
        public static string TrackingFile { get { return Path.Combine(InstallDir, "carpetas.txt"); } }
        public static string IconFor(string id) { return Path.Combine(IconsDir, id + ".ico"); }
    }
}
