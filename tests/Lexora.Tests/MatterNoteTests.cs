using Lexora.Application.Interfaces;
using Lexora.Application.Service;
using Lexora.Domain.ApiResponse;
using Lexora.Domain.DTOs;
using Lexora.Domain.Matters;
using Xunit;

namespace Lexora.Tests;

public class MatterNoteTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" \n\t ")]
    public async Task Blank_notes_do_not_reach_storage(string body)
    {
        var store = new NoteStore();
        var service = new MatterNoteService(store, TimeProvider.System);
        var response = await service.CreateAsync(Guid.NewGuid(), new MatterNoteInput { Body = body }, Guid.NewGuid().ToString(), "Admin", default);
        Assert.Equal(400, Assert.IsType<ErrorResponse>(response).StatusCode);
        Assert.Null(store.Saved);
    }

    [Fact]
    public async Task Invalid_identity_is_rejected_and_oversized_notes_are_invalid()
    {
        var store = new NoteStore();
        var service = new MatterNoteService(store, TimeProvider.System);
        var response = await service.CreateAsync(Guid.NewGuid(), new MatterNoteInput { Body = "Review" }, null, null, default);
        Assert.Equal(401, response.StatusCode);
        response = await service.CreateAsync(Guid.NewGuid(), new MatterNoteInput { Body = new string('x', 4001) }, Guid.NewGuid().ToString(), "Admin", default);
        Assert.Equal(400, response.StatusCode);
        Assert.Null(store.Saved);
    }

    [Fact]
    public void Note_preserves_plain_text_and_trims_only_outer_whitespace()
    {
        var note = new MatterNote(Guid.NewGuid(), Guid.NewGuid(), "Admin", "  Line one\n<script>text</script>  ", DateTimeOffset.UtcNow);
        Assert.Equal("Line one\n<script>text</script>", note.Body);
        Assert.Throws<ArgumentException>(() => new MatterNote(Guid.NewGuid(), Guid.NewGuid(), "Admin", new string('x', 4001), DateTimeOffset.UtcNow));
    }

    private class NoteStore : IMatterNoteStore
    {
        public MatterNote? Saved { get; private set; }
        public Task<bool> AddAsync(MatterNote note, CancellationToken ct) { Saved = note; return Task.FromResult(true); }
        public Task<List<MatterNoteDetails>?> ListAsync(Guid matterId, int offset, int limit, CancellationToken ct) =>
            Task.FromResult<List<MatterNoteDetails>?>([]);
    }
}
