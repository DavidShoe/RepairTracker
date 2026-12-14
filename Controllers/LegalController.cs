using Markdig;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace RepairTracker.Controllers;

[AllowAnonymous]
public sealed class LegalController : Controller
{
    private static readonly MarkdownPipeline MarkdownPipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .Build();

    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<LegalController> _logger;

    public LegalController(IWebHostEnvironment environment, ILogger<LegalController> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    [HttpGet("/privacy")]
    public Task<IActionResult> Privacy(CancellationToken cancellationToken) =>
        RenderDocumentAsync("PrivacyPolicy.md", "Privacy Policy", cancellationToken);

    [HttpGet("/terms")]
    public Task<IActionResult> Terms(CancellationToken cancellationToken) =>
        RenderDocumentAsync("TermsOfService.md", "Terms of Service", cancellationToken);

    [HttpGet("/data-deletion")]
    public Task<IActionResult> DataDeletion(CancellationToken cancellationToken) =>
        RenderDocumentAsync("DataDeletion.md", "Data Deletion Instructions", cancellationToken);

    [HttpGet("/datadeletion")]
    public Task<IActionResult> DataDeletionAlias(CancellationToken cancellationToken) =>
        RenderDocumentAsync("DataDeletion.md", "Data Deletion Instructions", cancellationToken);

    [HttpGet("/about")]
    public IActionResult About() => View("~/Views/Legal/About.cshtml");

    private async Task<IActionResult> RenderDocumentAsync(
        string fileName,
        string title,
        CancellationToken cancellationToken)
    {
        var documentPath = Path.Combine(_environment.ContentRootPath, "TOS Documents", fileName);
        if (!System.IO.File.Exists(documentPath))
        {
            _logger.LogError("Legal document {DocumentName} was not found at {DocumentPath}.", fileName, documentPath);
            return NotFound();
        }

        var markdown = await System.IO.File.ReadAllTextAsync(documentPath, cancellationToken);
        ViewData["Title"] = title;
        return View("~/Views/Legal/Document.cshtml", Markdown.ToHtml(markdown, MarkdownPipeline));
    }
}
