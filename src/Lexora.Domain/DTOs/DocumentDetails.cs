namespace Lexora.Domain.DTOs;

public class DocumentDetails
{
    public Guid Id { get; set; }
    public int Version { get; set; }
    public string Name { get; set; } = "";
    public int Size { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}

public class DocumentPage
{
    public List<DocumentDetails> Items { get; set; } = [];
    public bool HasNext { get; set; }
}

public class PdfContent
{
    public byte[] Bytes { get; set; } = [];
    public string? DownloadName { get; set; }
}
