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

    public Story? Current { get; private set; }

    public IReadOnlyList<Publication> Publications { get; private set; } = [];
    public IReadOnlyList<Character> Characters { get; private set; } = [];
    public Publication? SelectedPublication { get; private set; }
    public PostClipping? Clipping { get; private set; }
    public bool HasClippingReply { get; private set; }

    [TempData]
    public string? ClippingMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(string? postSlug, CancellationToken ct)
    {
        if (!string.Equals(RouteData.Values["section"] as string, "recortes", StringComparison.OrdinalIgnoreCase))
        {
            await LoadAsync(ct);
            return Page();
        }

        await LoadClippingsAsync(postSlug, ct);
        return postSlug is not null && SelectedPublication is null ? NotFound() : Page();
    }

    public async Task<IActionResult> OnPostPublishAsync(string? character, string? text, DateTime narrativeAt, CancellationToken ct)
    {
        var slug = Story.Slug;
        var result = await EditAsync(story =>
        {
            if (character is null || !Characters.Any(person => person.Id == character))
                throw new StoryRuleException("Selecciona un personaje de la lista.");

            var now = DateTimeOffset.UtcNow;
            var startsLibrary = story is null && character == Character.ThomasId;
            var post = new CharacterPost(character, text ?? "", narrativeAt, now, startsLibrary ? Story.Slug : null);
            if (startsLibrary)
                db.Stories.Add(new Story(character, text ?? "", narrativeAt, now));

            db.CharacterPosts.Add(post);
            slug = post.Slug;
        }, ct);

        if (result is RedirectToPageResult) PublishedSlug = slug;
        return result;
    }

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

    private async Task LoadAsync(CancellationToken ct)
    {
        Current = await db.Stories.SingleOrDefaultAsync(story => story.Id == Story.FirstStory, ct);
        Characters = await db.Characters.AsNoTracking().OrderBy(person => person.Name).ThenBy(person => person.Id).ToListAsync(ct);
        await LoadPublicationsAsync(ct);
    }

    private async Task LoadPublicationsAsync(CancellationToken ct)
    {
        Publications = await db.CharacterPosts.AsNoTracking()
            .OrderByDescending(post => post.NarrativeAt).ThenBy(post => post.Slug)
            .Select(post => new Publication(post.Slug, post.Author.Name, post.Text, post.NarrativeAt)).ToListAsync(ct);
    }

    private async Task LoadClippingsAsync(string? postSlug, CancellationToken ct)
    {
        await LoadPublicationsAsync(ct);
        SelectedPublication = postSlug is null
            ? Publications.FirstOrDefault(post => post.Slug == Story.Slug) ?? Publications.FirstOrDefault()
            : Publications.SingleOrDefault(post => post.Slug == postSlug);
        if (SelectedPublication is not { } post) return;

        Clipping = await db.PostClippings.SingleOrDefaultAsync(item => item.PostSlug == post.Slug, ct);
        HasClippingReply = post.Slug == Story.Slug && await db.CharacterReplies.AnyAsync(reply =>
            reply.PostSlug == post.Slug && reply.CharacterId == Character.CharlotteId, ct);
    }

    public sealed record Publication(string Slug, string Author, string Text, DateTime NarrativeAt);

    private static bool IsConcurrentChange(DbUpdateException error) => error is DbUpdateConcurrencyException ||
        error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private async Task<IActionResult> EditAsync(Action<Story?> edit, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (!ModelState.IsValid) return Page();

        try
        {
            edit(Current);
            await db.SaveChangesAsync(ct);
            return RedirectToPage(new { section = RouteData.Values["section"] });
        }
        catch (StoryRuleException error)
        {
            ModelState.AddModelError("", error.Message);
        }
        catch (DbUpdateException error) when (IsConcurrentChange(error))
        {
            db.ChangeTracker.Clear();
            await LoadAsync(ct);
            ModelState.AddModelError("", "Otro cambio se guardó primero. Revisa el estado e inténtalo de nuevo.");
        }

        return Page();
    }
}
