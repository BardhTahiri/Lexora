namespace Lexora.Domain.Matters;

public sealed class Client
{
    private Client() { }

    public Client(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name.Trim();
        if (Name.Length > 160) throw new ArgumentOutOfRangeException(nameof(name));
    }

    public Guid Id { get; private set; } = Guid.NewGuid();
    public string Name { get; private set; } = null!;
}
