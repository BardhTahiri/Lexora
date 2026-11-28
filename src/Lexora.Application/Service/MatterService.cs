using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class MatterService : IMatterService
{
    private readonly IClientStore clients;
    private readonly IMatterStore matters;
    private readonly TimeProvider clock;

    public MatterService(IClientStore clients, IMatterStore matters, TimeProvider clock)
    {
        this.clients = clients;
        this.matters = matters;
        this.clock = clock;
    }

    public async Task<MatterPage> SearchAsync(MatterSearch query, CancellationToken ct)
    {
        const int size = 25;
        Validator.ValidateObject(query, new ValidationContext(query), true);
        var rows = await matters.SearchAsync(query.Search?.Trim() ?? "", query.Status,
            (query.Page - 1) * size, size + 1, ct);
        bool hasNext = rows.Count > size;
        if (hasNext) rows.RemoveAt(size);
        return new MatterPage { Items = rows, HasNext = hasNext };
    }

    public async Task<Guid?> OpenAsync(Guid clientId, OpenMatterInput input, CancellationToken ct)
    {
        var client = await clients.FindAsync(clientId, ct);
        if (client is null) return null;

        var opened = clock.GetUtcNow();
        if (input.Deadline < DateOnly.FromDateTime(opened.UtcDateTime))
            throw new ValidationException("Deadline cannot precede the opening date (UTC).");

        var suffix = Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        var matter = new Matter(client, $"LX-{opened.Year}-{suffix}", input.Title, input.Practice,
            input.Summary, MatterStatus.Open, input.Priority, opened, input.Deadline);
        await matters.AddAsync(matter, ct);
        return matter.Id;
    }

    public async Task<bool> EditAsync(Guid id, EditMatterInput input, CancellationToken ct)
    {
        var matter = await matters.FindAsync(id, ct);
        if (matter is null) return false;
        Validator.ValidateObject(input, new ValidationContext(input), true);
        if (input.Deadline < DateOnly.FromDateTime(matter.OpenedAt.UtcDateTime))
            throw new ValidationException("Deadline cannot precede the opening date (UTC).");
        matter.Edit(input.Title, input.Practice, input.Summary, input.Status!.Value, input.Priority, input.Deadline);
        return await matters.SaveAsync(ct);
    }

    public Task<bool> ArchiveAsync(Guid id, CancellationToken ct) =>
        matters.ArchiveAsync(id, clock.GetUtcNow(), ct);
}
