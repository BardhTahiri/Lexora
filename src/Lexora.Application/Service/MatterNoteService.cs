using System.ComponentModel.DataAnnotations;
using Lexora.Application.Interfaces;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;

namespace Lexora.Application.Service;

public class MatterNoteService : IMatterNoteService
{
    private readonly IMatterNoteStore store;
    private readonly TimeProvider clock;

    public MatterNoteService(IMatterNoteStore store, TimeProvider clock)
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
        return new SuccessfulResponse(new MatterNotePage { Items = rows, HasNext = hasNext });
    }

    public async Task<ApiResponse> CreateAsync(Guid matterId, MatterNoteInput input, string? authorId, string? authorName, CancellationToken ct)
    {
        if (!Guid.TryParse(authorId, out var userId) || userId == Guid.Empty ||
            string.IsNullOrWhiteSpace(authorName) || authorName.Length > 120)
            return new ErrorResponse("Please sign in again.", 401);
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return new ErrorResponse(string.Join(" ", errors.Select(e => e.ErrorMessage)));
        if (matterId == Guid.Empty) return new ErrorResponse("Matter not found or archived.", 404);
        var note = new MatterNote(matterId, userId, authorName, input.Body, clock.GetUtcNow());
        if (!await store.AddAsync(note, ct)) return new ErrorResponse("Matter not found or archived.", 404);
        return new SuccessfulResponse(new MatterNoteDetails
            { Id = note.Id, AuthorName = note.AuthorName, Body = note.Body, CreatedAt = note.CreatedAt }, 201);
    }
}
