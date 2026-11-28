namespace Lexora.Domain.Matters;

public class Client
{
    private Client() { }

    public Client(string name)
    {
        Rename(name);
    }

    public void Rename(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        var trimmed = name.Trim();
        if (trimmed.Length > 160) throw new ArgumentOutOfRangeException(nameof(name));
        Name = trimmed;
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
}
