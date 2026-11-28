using System.ComponentModel.DataAnnotations;
using Lexora.Domain.ApiResponse;
using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class ClientService : IClientService
{
    private readonly IClientStore store;

    public ClientService(IClientStore store)
    {
        this.store = store;
    }

    public Task<List<ClientDetails>> SearchAsync(string? search, int page, CancellationToken ct)
    {
        const int pageSize = 25;
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        return store.SearchAsync(search?.Trim() ?? "", checked((page - 1) * pageSize), pageSize, ct);
    }

    public async Task<ApiResponse> CreateAsync(ClientInput input, CancellationToken ct)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return new ErrorResponse(string.Join(" ", errors.Select(error => error.ErrorMessage)));
        var client = new Client(input.Name);
        await store.AddAsync(client, ct);
        return new SuccessfulResponse(new ClientDetails { Id = client.Id, Name = client.Name }, 201);
    }

    public async Task<ApiResponse> RenameAsync(Guid id, ClientInput input, CancellationToken ct)
    {
        var client = await store.FindAsync(id, ct);
        if (client is null) return new ErrorResponse("The requested record was not found.", 404);
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return new ErrorResponse(string.Join(" ", errors.Select(error => error.ErrorMessage)));
        client.Rename(input.Name);
        await store.SaveAsync(ct);
        return new SuccessfulResponse(statusCode: 204);
    }
}
