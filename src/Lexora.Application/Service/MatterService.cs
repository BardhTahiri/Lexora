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
        await matters.SaveAsync(ct);
        return new SuccessfulResponse(statusCode: 204);
    }
}
