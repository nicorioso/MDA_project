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
    public string CharlotteName => Characters.Single(person => person.Id == Character.CharlotteId).Name;

    public async Task OnGetAsync(CancellationToken ct) => await LoadAsync(ct);

    public async Task<IActionResult> OnPostPublishAsync(string? character, string? text, DateTime narrativeAt, CancellationToken ct)
    {
        var slug = Story.Slug;
        var result = await EditAsync(story =>
        {
            if (character is null || !Characters.Any(person => person.Id == character))
                throw new StoryRuleException("Selecciona un personaje de la lista.");

            var now = DateTimeOffset.UtcNow;
            if (story is null && character == Character.ThomasId)
                db.Stories.Add(new Story(character, text ?? "", narrativeAt, now));
            else
            {
                var post = new CharacterPost(character, text ?? "", narrativeAt, now);
                db.CharacterPosts.Add(post);
                slug = post.Slug;
            }
        }, ct);

        if (result is RedirectToPageResult) PublishedSlug = slug;
        return result;
    }

    public Task<IActionResult> OnPostReplyAsync(string? character, string? text, DateTime narrativeAt, CancellationToken ct) =>
        EditAsync(story => Required(story).Reply(character ?? "", text ?? "", narrativeAt, DateTimeOffset.UtcNow), ct);

    public Task<IActionResult> OnPostLikeAsync(string? character, CancellationToken ct) =>
        EditAsync(story => Required(story).Like(character ?? "", DateTimeOffset.UtcNow), ct);

    public Task<IActionResult> OnPostSaveClippingAsync(string? text, CancellationToken ct) =>
        EditAsync(story => Required(story).SaveClipping(text ?? ""), ct);

    public Task<IActionResult> OnPostRevealAsync(CancellationToken ct) =>
        EditAsync(story => Required(story).Reveal(DateTimeOffset.UtcNow), ct);

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync();
        return RedirectToPage("/Login");
    }

    public Uri PublicThreadUrl(string slug) =>
        new(new Uri(configuration["PublicSiteUrl"] ?? "http://127.0.0.1:5100"), $"/hilos/{slug}");

    private async Task LoadAsync(CancellationToken ct)
    {
        Current = await db.Stories.SingleOrDefaultAsync(story => story.Id == Story.FirstStory, ct);
        Characters = await db.Characters.AsNoTracking().OrderBy(person => person.Name).ThenBy(person => person.Id).ToListAsync(ct);
        var publications = await db.CharacterPosts.AsNoTracking()
            .Select(post => new Publication(post.Slug, post.Author.Name, post.Text, post.NarrativeAt)).ToListAsync(ct);
        if (Current is { } story)
        {
            var thomas = Characters.Single(person => person.Id == Character.ThomasId);
            publications.Add(new Publication(Story.Slug, thomas.Name, story.ThreadText, story.NarrativeAt));
        }

        Publications = publications.OrderByDescending(post => post.NarrativeAt)
            .ThenBy(post => post.Slug, StringComparer.Ordinal).ToArray();
    }

    public sealed record Publication(string Slug, string Author, string Text, DateTime NarrativeAt);

    private static Story Required(Story? story) =>
        story ?? throw new StoryRuleException("Publica el hilo primero.");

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
        catch (DbUpdateException error) when (error is DbUpdateConcurrencyException ||
            error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            await LoadAsync(ct);
            ModelState.AddModelError("", "Otro cambio se guardó primero. Revisa el estado e inténtalo de nuevo.");
        }

        return Page();
    }
}
