namespace Lexora.Domain.DTOs;

public class MatterNoteDetails
{
    public Guid Id { get; set; }
    public string AuthorName { get; set; } = "";
    public string Body { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
}

public class MatterNotePage
{
    public List<MatterNoteDetails> Items { get; set; } = [];
    public bool HasNext { get; set; }
}
