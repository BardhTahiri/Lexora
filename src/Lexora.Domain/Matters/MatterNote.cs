namespace Lexora.Domain.Matters;

public class MatterNote
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid MatterId { get; private set; }
    public Guid AuthorId { get; private set; }
    public string AuthorName { get; private set; } = "";
    public string Body { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }

    private MatterNote() { }

    public MatterNote(Guid matterId, Guid authorId, string authorName, string body, DateTimeOffset createdAt)
    {
        if (matterId == Guid.Empty || authorId == Guid.Empty)
            throw new ArgumentException("A matter and author are required.");
        if (string.IsNullOrWhiteSpace(authorName) || authorName.Length > 120)
            throw new ArgumentException("A valid author name is required.", nameof(authorName));
        if (string.IsNullOrWhiteSpace(body) || body.Length > 4000)
            throw new ArgumentException("A note of up to 4000 characters is required.", nameof(body));
        MatterId = matterId;
        AuthorId = authorId;
        AuthorName = authorName;
        Body = body.Trim();
        CreatedAt = createdAt;
    }
}
