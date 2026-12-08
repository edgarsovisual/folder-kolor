# Folder Kolor

Colorea tus carpetas de Windows según su **prioridad**, directo desde el clic derecho. Gratis y ligero.

![Colores de Folder Kolor](docs/preview.png)

### ⬇️ [Descargar la última versión](../../releases/latest)

| Color | Prioridad |
|---|---|
| 🔴 Rojo | Urgente |
| 🟠 Naranja | Alta |
| 🟡 Amarillo | Media |
| 🟢 Verde | Baja |
| 🔵 Azul | Información |
| 🟣 Morado | Ideas |
| ⚪ Gris | En pausa |

## Instalación

1. Descarga `FolderKolor.exe` desde [Releases](../../releases/latest).
2. Ábrelo y pulsa **Instalar**.
3. Haz clic derecho sobre una o varias carpetas → **Color de carpeta** → elige la prioridad.

**En Windows 11** se instala como extensión del menú moderno, así que la opción aparece directamente al hacer clic derecho. La primera vez, Windows pide **permiso de administrador** para confiar en el certificado de Folder Kolor. Solo se pide una vez.

**En Windows 10** se instala el menú clásico, sin permisos de administrador.

> **"Windows protegió su PC"**: aparece porque el `.exe` no tiene una firma comercial. Pulsa **Más información → Ejecutar de todas formas**.

Requisitos: Windows 10 (2004 o posterior) u 11, en PCs x64 o ARM64.

## Desinstalación

Abre **Folder Kolor** desde el menú Inicio y pulsa **Desinstalar**. Las carpetas coloreadas vuelven a su icono original.

Si lo desinstalas desde *Configuración → Aplicaciones*, primero pulsa **Quitar todos los colores** en el programa. Si no, esas carpetas se quedarán con un icono vacío.

## Cómo funciona

Windows permite asignar un icono propio a cada carpeta mediante un archivo oculto `desktop.ini`. Folder Kolor:

- Escribe `IconResource=...\icons\<color>.ico,0` en el `desktop.ini` de la carpeta y la marca como carpeta personalizada.
- Si la carpeta ya tenía un icono propio (por ejemplo, *Documentos*), lo guarda y lo restaura al quitar el color.
- Avisa al Explorador para que redibuje el icono al momento.

### Windows 11: extensión del menú moderno

El menú moderno de Windows 11 solo muestra extensiones que vienen en un **paquete MSIX firmado**:

- `shell/FolderKolorShell.cpp`: DLL en C++ que implementa `IExplorerCommand`. Dibuja "Color de carpeta" con su submenú y, al elegir un color, lanza `FolderKolor.exe` mediante su alias de ejecución.
- `packaging/AppxManifest.xml`: declara el menú (`windows.fileExplorerContextMenus`), el servidor COM y el alias `folderkolor.exe`.
- Los iconos y la lista de carpetas se guardan en `%LOCALAPPDATA%\Packages\<paquete>\LocalState`, una ruta estable entre actualizaciones.

### Windows 10: menú clásico

Se instala para el usuario actual en `%LOCALAPPDATA%\Programs\FolderKolor` y registra el menú en `HKCU\Software\Classes\Directory\shell\FolderKolor`.

### Línea de comandos

```
FolderKolor.exe --install [--classic] [--quiet]
FolderKolor.exe --uninstall [--quiet]
FolderKolor.exe --color <rojo|naranja|amarillo|verde|azul|morado|gris|quitar> "C:\carpeta1" ["C:\carpeta2" ...]
FolderKolor.exe --remove-all [--quiet]
FolderKolor.exe --export-icons <carpeta>
```

## Compilar

**Solo el programa clásico** (no hace falta instalar nada: usa el compilador de C# que trae Windows):

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 -ClassicOnly
```

**Todo, incluida la extensión de Windows 11**: requiere Visual Studio Build Tools (C++ x64 y ARM64) y el Windows SDK.

```powershell
$env:FK_PFX_PATH = "C:\ruta\FolderKolor.pfx"; $env:FK_PFX_PASSWORD = "..."
powershell -ExecutionPolicy Bypass -File build.ps1
```

Resultado en `dist\`:

- `FolderKolor.exe`: programa e instalador. Lleva el paquete incrustado.
- `FolderKolor.msixbundle`: el paquete firmado (x64 + ARM64).
- `FolderKolor.cer`: el certificado público.

Para la Microsoft Store, consulta [docs/microsoft-store.md](docs/microsoft-store.md).

## Estructura

```
src/Program.cs           punto de entrada y comandos
src/Palette.cs           colores/prioridades, rutas y detección del paquete
src/IconMaker.cs         dibuja los iconos (diseño propio) y genera .ico y logos
src/FolderColorizer.cs   aplica/quita el color (desktop.ini)
src/Installer.cs         instalación clásica (registro, acceso directo, "Aplicaciones")
src/ExtensionSetup.cs    instala la extensión de Windows 11 incrustada en el exe
src/MainForm.cs          ventana principal
shell/                   extensión del menú moderno (C++)
packaging/               manifiesto MSIX y certificado público
```

## Publicar una nueva versión

1. Cambia `Version` en `src/Program.cs` (y `AssemblyVersion`/`AssemblyFileVersion`).
2. Escribe las notas en `docs/releases/vX.Y.Z.md`.
3. Crea y sube la etiqueta:
   ```powershell
   git tag v1.2.0
   git push origin v1.2.0
   ```

GitHub Actions compila todo, firma el paquete con los secretos `FK_PFX_BASE64` / `FK_PFX_PASSWORD` y lo publica en Releases con sus SHA-256. Si la etiqueta no coincide con la versión del código, la publicación se detiene.

## Notas

- El color viaja con la carpeta (el `desktop.ini` va dentro), pero en otra PC solo se ve si allí también está instalado Folder Kolor.
- [Política de privacidad](PRIVACY.md): Folder Kolor no recoge ningún dato.

## Licencia

[MIT](LICENSE): libre para usar, copiar, modificar y compartir.
