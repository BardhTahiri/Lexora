namespace Lexora.Domain.Matters;

public class MatterDocument
{
    public MatterDocument() { RootId = Id; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid MatterId { get; set; }
    public Guid RootId { get; set; }
    public int Version { get; set; } = 1;
    public string Name { get; set; } = "";
    public byte[] Content { get; set; } = [];
    public string Sha256 { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}
