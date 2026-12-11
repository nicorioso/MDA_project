using Mda.Core;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Mda.Panel.Pages;

public sealed class IndexModel(StoryDb db, IConfiguration configuration) : PageModel
{
    [TempData]
    public string? PublishedSlug { get; set; }

    [TempData]
    public string? PublicationMessage { get; set; }

    public CharacterPost? Editing { get; private set; }

    public IReadOnlyList<Publication> Publications { get; private set; } = [];
    public IReadOnlyList<Character> Characters { get; private set; } = [];
    public Publication? SelectedPublication { get; private set; }
    public PostClipping? Clipping { get; private set; }
    public bool HasClippingReply { get; private set; }

    [TempData]
    public string? ClippingMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string? postSlug, string? edit, CancellationToken ct)
    {
        if (!string.Equals(RouteData.Values["section"] as string, "recortes", StringComparison.OrdinalIgnoreCase))
        {
            await LoadEditorAsync(edit, ct);
            return edit is not null && Editing is null ? NotFound() : Page();
        }

        await LoadClippingsAsync(postSlug, ct);
        return postSlug is not null && SelectedPublication is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostSaveDraftAsync(
        string? postSlug, string? character, string? text, DateTime narrativeAt, CancellationToken ct)
    {
        await LoadEditorAsync(postSlug, ct);
        if (postSlug is not null && Editing is null) return NotFound();
        if (Editing?.PublishedAt is not null) return ConflictResult();
        if (!ModelState.IsValid) return Page();

        try
        {
            if (character is null || !Characters.Any(person => person.Id == character))
                throw new StoryRuleException("Selecciona un personaje de la lista.");

            if (Editing is null)
            {
                Editing = new CharacterPost(character, text ?? "", narrativeAt);
                db.CharacterPosts.Add(Editing);
            }
            else
            {
                Editing.EditDraft(character, text ?? "", narrativeAt);
            }

            await db.SaveChangesAsync(ct);
            PublicationMessage = "Borrador guardado.";
            return RedirectToPage("/Index", new { edit = Editing.Slug });
        }
        catch (StoryRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            return Page();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConflictResult();
        }
    }

    public async Task<IActionResult> OnPostPublishAsync(string? postSlug, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(postSlug)) return BadRequest();

        var now = DateTimeOffset.UtcNow;
        var published = await db.CharacterPosts
            .Where(post => post.Slug == postSlug && post.PublishedAt == null)
            .ExecuteUpdateAsync(update => update.SetProperty(post => post.PublishedAt, now), ct);

        if (published == 0 && !await db.PublishedPosts.AnyAsync(post => post.Slug == postSlug, ct))
            return NotFound();

        PublishedSlug = postSlug;
        return RedirectToPage("/Index", new { edit = postSlug });
    }

    public async Task<IActionResult> OnPostEditTextAsync(string? postSlug, string? text, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(postSlug)) return BadRequest();

        await LoadEditorAsync(postSlug, ct);
        if (Editing?.PublishedAt is null) return NotFound();
        if (!ModelState.IsValid) return Page();

        try
        {
            Editing.EditText(text ?? "");
            await db.SaveChangesAsync(ct);
            PublicationMessage = "Corrección guardada.";
            return RedirectToPage("/Index", new { edit = postSlug });
        }
        catch (StoryRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            return Page();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ConflictResult();
        }
    }

    private IActionResult ConflictResult() =>
        StatusCode(StatusCodes.Status409Conflict, "La publicación cambió. Vuelve a abrirla desde el listado editorial.");

    public Task<IActionResult> OnPostSaveClippingAsync(string? postSlug, string? title, string? text, CancellationToken ct) =>
        EditClippingAsync(postSlug, () =>
        {
            if (Clipping is null)
                db.PostClippings.Add(new PostClipping(SelectedPublication!.Slug, title ?? "", text ?? ""));
            else
                Clipping.SaveDraft(title ?? "", text ?? "");
        }, "Borrador guardado.", ct);

    public Task<IActionResult> OnPostRevealAsync(string? postSlug, CancellationToken ct) =>
        EditClippingAsync(postSlug, () =>
        {
            if (Clipping is null)
                throw new StoryRuleException("Guarda el borrador primero.");

            Clipping.Reveal(HasClippingReply, DateTimeOffset.UtcNow);
        }, "Recorte habilitado.", ct);

    private async Task<IActionResult> EditClippingAsync(string? postSlug, Action edit, string message, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(postSlug)) return BadRequest();

        await LoadClippingsAsync(postSlug, ct);
        if (SelectedPublication is null) return NotFound();

        try
        {
            edit();
            await db.SaveChangesAsync(ct);
            ClippingMessage = message;
            return RedirectToPage("/Index", new { section = "recortes", postSlug });
        }
        catch (StoryRuleException error)
        {
            ModelState.AddModelError("", error.Message);
        }
        catch (DbUpdateException error) when (IsConcurrentChange(error))
        {
            db.ChangeTracker.Clear();
            await LoadClippingsAsync(postSlug, ct);
            ModelState.AddModelError("", "Otro cambio se guardó primero. Revisa el estado e inténtalo de nuevo.");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }

    public Uri PublicThreadUrl(string slug) =>
        new(new Uri(configuration["PublicSiteUrl"] ?? "http://127.0.0.1:5100"), $"/hilos/{slug}");

    public Uri PublicClippingUrl(string slug) =>
        new(new Uri(configuration["PublicSiteUrl"] ?? "http://127.0.0.1:5100"), $"/recortes/{slug}");

    private async Task LoadEditorAsync(string? slug, CancellationToken ct)
    {
        if (slug is not null)
            Editing = await db.CharacterPosts.Include(post => post.Author)
                .SingleOrDefaultAsync(post => post.Slug == slug, ct);

        Characters = await db.Characters.AsNoTracking().OrderBy(person => person.Name).ThenBy(person => person.Id).ToListAsync(ct);
        await LoadPublicationsAsync(db.CharacterPosts, ct);
    }

    private async Task LoadPublicationsAsync(IQueryable<CharacterPost> posts, CancellationToken ct)
    {
        Publications = await posts.AsNoTracking()
            .OrderByDescending(post => post.NarrativeAt).ThenBy(post => post.Slug)
            .Select(post => new Publication(post.Slug, post.Author.Name, post.Text, post.NarrativeAt, post.PublishedAt))
            .ToListAsync(ct);
    }

    private async Task LoadClippingsAsync(string? postSlug, CancellationToken ct)
    {
        await LoadPublicationsAsync(db.PublishedPosts, ct);
        SelectedPublication = postSlug is null
            ? Publications.FirstOrDefault(post => post.Slug == Story.Slug) ?? Publications.FirstOrDefault()
            : Publications.SingleOrDefault(post => post.Slug == postSlug);
        if (SelectedPublication is not { } post) return;

        Clipping = await db.PostClippings.SingleOrDefaultAsync(item => item.PostSlug == post.Slug, ct);
        HasClippingReply = post.Slug == Story.Slug && await db.CharacterReplies.AnyAsync(reply =>
            reply.PostSlug == post.Slug && reply.CharacterId == Character.CharlotteId, ct);
    }

    public sealed record Publication(string Slug, string Author, string Text, DateTime NarrativeAt, DateTimeOffset? PublishedAt);

    private static bool IsConcurrentChange(DbUpdateException error) => error is DbUpdateConcurrencyException ||
        error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
}
