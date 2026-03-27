# ConversionVideo

Aplicación web ASP.NET Core (.NET 10) para subir, analizar y comprimir archivos de imagen y vídeo.

## Funcionalidad

- **Drag & drop** o botón de búsqueda para seleccionar el archivo
- Detección automática del tipo de archivo (imagen / vídeo) mediante la librería `MimeTypes`
- Si el archivo **no es imagen ni vídeo** → muestra un mensaje de error
- Si el archivo **pesa ≤ 40 MB** → muestra información del archivo (nombre, tipo MIME, tamaño)
- Si el archivo **pesa > 40 MB** → lo comprime automáticamente con ffmpeg y ofrece descarga del resultado

## Requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [ffmpeg](https://ffmpeg.org/download.html) instalado y accesible

## Configuración de ffmpeg

Por defecto la app busca `ffmpeg.exe` en el PATH del sistema. Si lo tienes en una ruta concreta, edita `appsettings.json`:

```json
"FFmpegPath": "C:\\ruta\\a\\ffmpeg\\bin"
```

En este proyecto está configurado en `C:\ffmpeg\bin`.

## Ejecución

```bash
dotnet run
```

La app arranca en `http://localhost:5263`.

## Stack

| Paquete | Versión | Uso |
|---|---|---|
| `MimeTypes` | 2.5.2 | Detección de tipo MIME por extensión |
| `Xabe.FFmpeg` | 6.0.2 | Wrapper de ffmpeg para compresión |
| Bootstrap | 5.x | UI |
