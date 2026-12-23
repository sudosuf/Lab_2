namespace Audio;

public class AudioFile
{
    public long Id { get; set; }
    public string UserId { get; set; } = null!;
    public string FileName { get; set; } = null!;
    public string ContentType { get; set; } = null!;
    public byte[] Content { get; set; } = null!;
    public string UploadedAt { get; set; } = null!;
    public string? UpdatedAt { get; set; }
    public string Author { get; set; } = null!;
}
