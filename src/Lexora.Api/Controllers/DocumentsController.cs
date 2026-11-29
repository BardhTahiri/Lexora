using Lexora.Application.Interfaces;
using Lexora.Domain.DTOs;
using Lexora.Infrastructure.Hosting;
using Microsoft.AspNetCore.Mvc;
namespace Lexora.Api.Controllers;

[ApiController, Route("api/matters/{matterId:guid}/documents")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class DocumentsController : ControllerBase
{
    private readonly IDocumentService documents;
    public DocumentsController(IDocumentService documents) { this.documents = documents; }
    [HttpPut("{id:guid}/name")]
    public async Task<IActionResult> Rename(Guid matterId, Guid id, RenameDocumentInput input, CancellationToken ct) =>
        (await documents.RenameAsync(matterId, id, input.Name, ct)).ToActionResult();
    [HttpGet]
    public async Task<IActionResult> List(Guid matterId, CancellationToken ct, [FromQuery] int page = 1, [FromQuery] string? search = null) =>
        (await documents.ListAsync(matterId, page, search, ct)).ToActionResult();
    [HttpPost, RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> Upload(Guid matterId, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return (await documents.UploadAsync(matterId, file.FileName, stream, ct)).ToActionResult();
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Read(Guid matterId, Guid id, CancellationToken ct, [FromQuery] bool download = false)
    {
        Response.Headers["Content-Security-Policy"] = "sandbox; default-src 'none'";
        return (await documents.ReadAsync(matterId, id, download, ct)).ToActionResult();
    }
    [HttpGet("{id:guid}/versions")]
    public async Task<IActionResult> History(Guid matterId, Guid id, CancellationToken ct, [FromQuery] int page = 1) =>
        (await documents.HistoryAsync(matterId, id, page, ct)).ToActionResult();

    [HttpPost("{id:guid}/versions"), RequestSizeLimit(6 * 1024 * 1024), RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
    public async Task<IActionResult> UploadVersion(Guid matterId, Guid id, IFormFile file, CancellationToken ct)
    {
        await using var stream = file.OpenReadStream();
        return (await documents.UploadAsync(matterId, file.FileName, stream, ct, id)).ToActionResult();
    }
}
