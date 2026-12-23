namespace Audio;

public record AudioUploadResult(long Id, string FileName, string UploadedAt);
public record AudioUploadRequest(IFormFile? Audio, string? Author, string? Name);

public class AudioUpdateRequest
{
    public string? Name { get; set; }
    public IFormFile? Audio { get; set; }
}

public record AudioInfo(long Id, string FileName, string ContentType, long SizeBytes, string UploadedAt, string Author, string UpdatedAt);
public record UserFileInfo(string Username, string FileName);
public record UserFileCount(string Username, long FileCount);
