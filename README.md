# Folder Kolor

Colorea tus carpetas de Windows según su **prioridad**, directo desde el clic derecho. Gratis, ligero (≈180 KB) y sin permisos de administrador.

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
3. Haz clic derecho sobre cualquier carpeta → **Mostrar más opciones** → **Color de carpeta**.
   (Atajo: selecciona la carpeta y pulsa **Shift + F10**.)

> **"Windows protegió su PC"**: aparece porque el programa no tiene firma digital (es de pago). Pulsa **Más información → Ejecutar de todas formas**.

Requisitos: Windows 10 u 11 (usa .NET Framework 4.8, que ya viene incluido en Windows).

## Desinstalación

Desde **Configuración → Aplicaciones → Folder Kolor → Desinstalar**, o abriendo el programa y pulsando **Desinstalar**. Las carpetas coloreadas vuelven a su icono original.

## Cómo funciona

Windows permite asignar un icono propio a cada carpeta mediante un archivo oculto `desktop.ini`. Folder Kolor:

- Escribe `IconResource=...\icons\<color>.ico,0` en el `desktop.ini` de la carpeta y la marca como carpeta personalizada.
- Si la carpeta ya tenía un icono propio (por ejemplo, *Documentos*), lo guarda y lo restaura al quitar el color.
- Avisa al Explorador para que redibuje el icono al momento.
- Se instala solo para el usuario actual en `%LOCALAPPDATA%\Programs\FolderKolor` y registra el menú en `HKCU\Software\Classes\Directory\shell\FolderKolor`.

### Línea de comandos

```
FolderKolor.exe --install [--quiet]
FolderKolor.exe --uninstall [--quiet]
FolderKolor.exe --color <rojo|naranja|amarillo|verde|azul|morado|gris|quitar> "C:\ruta\carpeta"
FolderKolor.exe --export-icons <carpeta>
```

## Compilar

No necesitas instalar nada: usa el compilador de C# que trae Windows.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

El resultado queda en `dist\FolderKolor.exe` y los iconos en `icons\`.

## Estructura

```
src/Program.cs          punto de entrada y comandos
src/Palette.cs          colores/prioridades y rutas de instalación
src/IconMaker.cs        dibuja los iconos (diseño propio) y genera los .ico
src/FolderColorizer.cs  aplica/quita el color (desktop.ini)
src/Installer.cs        instala/desinstala (menú contextual, acceso directo, "Aplicaciones")
src/MainForm.cs         ventana principal
```

## Publicar una nueva versión

1. Cambia `Version` en `src/Program.cs` (y `AssemblyVersion`/`AssemblyFileVersion`).
2. Escribe las notas en `docs/releases/vX.Y.Z.md`.
3. Crea y sube la etiqueta:
   ```powershell
   git tag v1.1.0
   git push origin v1.1.0
   ```
GitHub Actions compila el `.exe` y lo publica en Releases junto con su SHA-256. Si la etiqueta no coincide con la versión del código, la publicación se detiene.

## Notas

- El color viaja con la carpeta (el `desktop.ini` va dentro), pero en otra PC solo se ve si allí también está instalado Folder Kolor.
- En Windows 11 la opción aparece en "Mostrar más opciones"; el menú compacto nuevo requiere una app empaquetada y firmada (MSIX).

## Licencia

[MIT](LICENSE): libre para usar, copiar, modificar y compartir.
