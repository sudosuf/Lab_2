namespace Audio;

public class AudioUploadRequest
{
    public IFormFile? Audio { get; set; }
    public string? Author { get; set; }
}

public record AudioInfo(long Id, string FileName, string ContentType, long SizeBytes, string UploadedAt, string Author);
