# Publicar Folder Kolor en la Microsoft Store

En la Store, Microsoft firma el paquete: la gente lo instala con un clic, sin el aviso de SmartScreen,
sin permiso de administrador y con actualizaciones automáticas.

## 1. Crear la cuenta de desarrollador (una sola vez)

1. Entra en <https://storedeveloper.microsoft.com> y elige **cuenta individual** (gratis).
2. Verifica tu identidad (te pedirá un documento y una selfie).

## 2. Reservar el nombre

En **Partner Center → Aplicaciones y juegos → Nueva aplicación**, reserva el nombre **Folder Kolor**
(o el que prefieras, si ya está ocupado).

## 3. Copiar la identidad del producto

En la aplicación → **Administración de productos → Identidad del producto**, copia estos tres valores:

| Partner Center | Variable |
|---|---|
| Package/Identity/Name | `FK_STORE_IDENTITY_NAME` |
| Package/Identity/Publisher | `FK_STORE_PUBLISHER` |
| Package/Properties/PublisherDisplayName | `FK_STORE_PUBLISHER_DISPLAY_NAME` |

## 4. Generar el paquete

**En tu PC:**

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1 `
  -StoreIdentityName "12345Edgar.FolderKolor" `
  -StorePublisher "CN=XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX" `
  -StorePublisherDisplayName "Edgar"
```

Resultado: `dist\store\FolderKolor_<versión>.msixbundle` (sin firmar: la Store lo firma).

**O en GitHub:** guarda los tres valores en *Settings → Secrets and variables → Actions → Variables*.
Cada versión que publiques dejará el paquete para la Store como *artifact* de la ejecución.

## 5. Crear el envío

| Sección | Qué poner |
|---|---|
| Precio y disponibilidad | Gratis |
| Propiedades | Categoría **Productividad**. Política de privacidad: enlace a `PRIVACY.md` del repositorio. |
| Clasificación por edades | Cuestionario: la app no tiene contenido sensible ni recoge datos |
| Paquetes | Sube el `.msixbundle` |
| Descripción de la Store | Usa el texto de abajo, más capturas del menú y de carpetas coloreadas |

### Justificación de `runFullTrust`

Partner Center la pide porque es una capacidad restringida. Puedes pegar esto:

> Folder Kolor es una extensión del menú contextual del Explorador de archivos (IExplorerCommand).
> Necesita runFullTrust para registrar el controlador COM del menú y para escribir el archivo
> desktop.ini en las carpetas que el usuario elige, que es como Windows asigna un icono a una carpeta.
> No accede a la red ni recoge datos.

### Descripción sugerida

> Colorea tus carpetas según su prioridad, directo desde el clic derecho.
>
> • 7 colores: Urgente, Alta, Media, Baja, Información, Ideas y En pausa
> • Clic derecho sobre una o varias carpetas → Color de carpeta
> • "Quitar color" deja la carpeta exactamente como estaba
> • Ligera, gratis y sin anuncios

## Antes de desinstalar

Windows no deja que la app haga limpieza al desinstalarse. Indícalo en la descripción:
*"Antes de desinstalar, abre Folder Kolor y pulsa «Quitar todos los colores»"*.
