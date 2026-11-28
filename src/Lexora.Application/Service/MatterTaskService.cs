using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class MatterTaskService : IMatterTaskService
{
    private readonly IMatterTaskStore store;
    private readonly TimeProvider clock;

    public MatterTaskService(IMatterTaskStore store, TimeProvider clock)
    {
        this.store = store;
        this.clock = clock;
    }

    public async Task<ApiResponse> ListAsync(Guid matterId, int page, CancellationToken ct)
    {
        if (page < 1 || page > 85000000) return new ErrorResponse("Invalid page number.");
        var rows = await store.ListAsync(matterId, (page - 1) * 25, 26, ct);
        if (rows is null) return new ErrorResponse("Matter not found or archived.", 404);
        var hasNext = rows.Count > 25;
        if (hasNext) rows.RemoveAt(25);
        return new SuccessfulResponse(new MatterTaskPage { Items = rows, HasNext = hasNext });
    }

    public async Task<ApiResponse> CreateAsync(Guid matterId, MatterTaskInput input, CancellationToken ct)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return new ErrorResponse(string.Join(" ", errors.Select(e => e.ErrorMessage)));
        if (matterId == Guid.Empty) return new ErrorResponse("Matter not found or archived.", 404);
        var task = new MatterTask(matterId, input.Title, input.DueDate, clock.GetUtcNow());
        if (!await store.AddAsync(task, ct)) return new ErrorResponse("Matter not found or archived.", 404);
        return new SuccessfulResponse(new MatterTaskDetails
            { Id = task.Id, Title = task.Title, DueDate = task.DueDate }, 201);
    }

    public async Task<ApiResponse> SetCompletedAsync(Guid matterId, Guid id, TaskCompletionInput input, CancellationToken ct)
    {
        if (input.Completed is null) return new ErrorResponse("Completed is required.");
        if (!await store.SetCompletedAsync(matterId, id, input.Completed.Value, clock.GetUtcNow(), ct))
            return new ErrorResponse("Task or active matter not found.", 404);
        return new SuccessfulResponse(statusCode: 204);
    }
}
