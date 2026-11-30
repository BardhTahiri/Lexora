using Lexora.Domain.ApiResponse;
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
        var rows = await matters.SearchAsync(query, (query.Page - 1) * size, size + 1, ct);
        bool hasNext = rows.Count > size;
        if (hasNext) rows.RemoveAt(size);
        return new MatterPage { Items = rows, HasNext = hasNext };
    }

    public async Task<ApiResponse> GetAsync(Guid id, CancellationToken ct)
    {
        var matter = await matters.GetSummaryAsync(id, ct);
        return matter is null
            ? new ErrorResponse("The requested record was not found.", 404)
            : new SuccessfulResponse(matter);
    }

    public async Task<ApiResponse> OpenAsync(Guid clientId, OpenMatterInput input, CancellationToken ct)
    {
        var client = await clients.FindAsync(clientId, ct);
        if (client is null) return new ErrorResponse("The requested record was not found.", 404);

        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return new ErrorResponse(string.Join(" ", errors.Select(error => error.ErrorMessage)));
        var opened = clock.GetUtcNow();
        if (input.Deadline < DateOnly.FromDateTime(opened.UtcDateTime))
            return new ErrorResponse("Deadline cannot precede the opening date (UTC).");

        var suffix = Guid.NewGuid().ToString("N")[..16].ToUpperInvariant();
        var matter = new Matter(client, $"LX-{opened.Year}-{suffix}", input.Title, input.Practice,
            input.Summary, MatterStatus.Open, input.Priority, opened, input.Deadline);
        await matters.AddAsync(matter, ct);
        return new SuccessfulResponse(matter.Id, 201);
    }

    public async Task<ApiResponse> EditAsync(Guid id, EditMatterInput input, CancellationToken ct)
    {
        var matter = await matters.FindAsync(id, ct);
        if (matter is null) return new ErrorResponse("The requested record was not found.", 404);
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return new ErrorResponse(string.Join(" ", errors.Select(error => error.ErrorMessage)));
        if (input.Deadline < DateOnly.FromDateTime(matter.OpenedAt.UtcDateTime))
            return new ErrorResponse("Deadline cannot precede the opening date (UTC).");
        matter.Edit(input.Title, input.Practice, input.Summary, input.Status!.Value, input.Priority, input.Deadline);
        if (!await matters.SaveAsync(ct))
            return new ErrorResponse("The requested record was not found.", 404);
        return new SuccessfulResponse(statusCode: 204);
    }

    public async Task<ApiResponse> ArchiveAsync(Guid id, CancellationToken ct)
    {
        if (!await matters.ArchiveAsync(id, clock.GetUtcNow(), ct))
            return new ErrorResponse("The requested record was not found.", 404);
        return new SuccessfulResponse(statusCode: 204);
    }
}
