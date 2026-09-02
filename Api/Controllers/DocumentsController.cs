using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using DID.Application.DTOs;
using DID.Application.Interfaces;

namespace DID.Api.Controllers;

[ApiController]
[Route("api/documents")]
[Authorize]
public sealed class DocumentsController(IDocumentService documents) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<ActionResult<DocumentResponse>> Upload([FromForm] IFormFile file, [FromForm] string documentType, CancellationToken cancellationToken)
    {
        if (file is null) return BadRequest(new { error = "A document file is required." });
        await using var stream = file.OpenReadStream();
        var result = await documents.UploadAsync(User.UserId(), stream, file.FileName, file.ContentType, file.Length, documentType, this.CorrelationId(), cancellationToken);
        return CreatedAtAction(nameof(List), result);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DocumentResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await documents.ListAsync(User.UserId(), cancellationToken));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await documents.DeleteAsync(User.UserId(), id, this.CorrelationId(), cancellationToken);
        return NoContent();
    }
}
