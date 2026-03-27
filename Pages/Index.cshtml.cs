using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Xabe.FFmpeg;

namespace ConversionVideo.Pages;

[RequestSizeLimit(500_000_000)]
[RequestFormLimits(MultipartBodyLengthLimit = 500_000_000)]
public class IndexModel : PageModel
{
    private const long MaxSizeBytes = 40L * 1024 * 1024; // 40 MB
    private readonly IConfiguration _config;

    public IndexModel(IConfiguration config) => _config = config;

    public void OnGet() { }

    public async Task<IActionResult> OnPostUploadAsync(IFormFile file)
    {
        if (file is null || file.Length == 0)
            return Json(false, "No se ha seleccionado ningún archivo.");

        string fileName = Path.GetFileName(file.FileName);
        string mimeType = MimeTypes.GetMimeType(fileName);
        bool isImage = mimeType.StartsWith("image/");
        bool isVideo = mimeType.StartsWith("video/");

        if (!isImage && !isVideo)
            return Json(false, $"El archivo «{fileName}» no es ni imagen ni vídeo (tipo detectado: {mimeType}).");

        string fileType = isImage ? "imagen" : "vídeo";
        long fileSize = file.Length;

        if (fileSize <= MaxSizeBytes)
        {
            return new JsonResult(new
            {
                ok = true,
                name = fileName,
                size = FormatSize(fileSize),
                type = fileType,
                mime = mimeType,
                compressed = false
            });
        }

        // Comprimir con ffmpeg
        var uploadsDir = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
        Directory.CreateDirectory(uploadsDir);

        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var inputPath = Path.Combine(uploadsDir, $"in_{Guid.NewGuid():N}{ext}");
        var outputExt = isVideo ? ".mp4" : ".jpg";
        var outputName = $"out_{Guid.NewGuid():N}{outputExt}";
        var outputPath = Path.Combine(uploadsDir, outputName);

        try
        {
            await using (var fs = System.IO.File.Create(inputPath))
                await file.CopyToAsync(fs);

            var ffmpegPath = _config["FFmpegPath"];
            if (string.IsNullOrWhiteSpace(ffmpegPath))
                ffmpegPath = FindFfmpegInPath();
            if (!string.IsNullOrWhiteSpace(ffmpegPath))
                FFmpeg.SetExecutablesPath(ffmpegPath);

            if (isVideo)
                await CompressVideoAsync(inputPath, outputPath);
            else
                await CompressImageAsync(inputPath, outputPath);

            var outputInfo = new FileInfo(outputPath);
            return new JsonResult(new
            {
                ok = true,
                name = fileName,
                size = FormatSize(fileSize),
                type = fileType,
                mime = mimeType,
                compressed = true,
                originalSize = FormatSize(fileSize),
                newSize = FormatSize(outputInfo.Length),
                downloadUrl = $"/uploads/{outputName}"
            });
        }
        catch (Exception ex)
        {
            if (System.IO.File.Exists(outputPath))
                System.IO.File.Delete(outputPath);
            return Json(false, $"Error al comprimir: {ex.Message}");
        }
        finally
        {
            if (System.IO.File.Exists(inputPath))
                System.IO.File.Delete(inputPath);
        }
    }

    private static async Task CompressVideoAsync(string inputPath, string outputPath)
    {
        var info = await FFmpeg.GetMediaInfo(inputPath);
        double duration = info.Duration.TotalSeconds;
        if (duration <= 0) duration = 1;

        long targetBits = MaxSizeBytes * 8;
        long audioBps = 128_000L;
        long videoBps = Math.Max(100_000L, (long)(targetBits / duration) - audioBps);

        var videoStream = info.VideoStreams.First()
            .SetCodec(VideoCodec.h264)
            .SetBitrate(videoBps);

        var conversion = FFmpeg.Conversions.New()
            .AddStream(videoStream)
            .SetOutput(outputPath);

        var audioStream = info.AudioStreams.FirstOrDefault();
        if (audioStream != null)
            conversion.AddStream(audioStream.SetCodec(AudioCodec.aac));

        await conversion.Start();
    }

    private static async Task CompressImageAsync(string inputPath, string outputPath)
    {
        var info = await FFmpeg.GetMediaInfo(inputPath);
        var imageStream = info.VideoStreams.First()
            .SetCodec(VideoCodec.mjpeg);

        await FFmpeg.Conversions.New()
            .AddStream(imageStream)
            .AddParameter("-q:v 8")
            .SetOutput(outputPath)
            .Start();
    }

    private static string? FindFfmpegInPath()
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            if (System.IO.File.Exists(Path.Combine(dir, "ffmpeg.exe")))
                return dir;
        }
        return null;
    }

    private static JsonResult Json(bool ok, string error) =>
        new JsonResult(new { ok, error });

    private static string FormatSize(long bytes) => bytes switch
    {
        >= 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024 * 1024):F2} GB",
        >= 1024 * 1024 => $"{bytes / (1024.0 * 1024):F2} MB",
        >= 1024 => $"{bytes / 1024.0:F2} KB",
        _ => $"{bytes} B"
    };
}
