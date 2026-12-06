using Mda.Core;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Mda.Panel.Pages;

public sealed class IndexModel(StoryDb db) : PageModel
{
    public Story? Current { get; private set; }

    public async Task OnGetAsync(CancellationToken ct) => Current = await LoadAsync(ct);

    public Task<IActionResult> OnPostPublishAsync(string? character, string? text, DateTime narrativeAt, CancellationToken ct) =>
        EditAsync(story =>
        {
            if (story is not null) throw new StoryRuleException("El hilo ya está publicado.");
            db.Stories.Add(new Story(character ?? "", text ?? "", narrativeAt, DateTimeOffset.UtcNow));
        }, ct);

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

    private Task<Story?> LoadAsync(CancellationToken ct) =>
        db.Stories.SingleOrDefaultAsync(story => story.Id == Story.FirstStory, ct);

    private static Story Required(Story? story) =>
        story ?? throw new StoryRuleException("Publica el hilo primero.");

    private async Task<IActionResult> EditAsync(Action<Story?> edit, CancellationToken ct)
    {
        Current = await LoadAsync(ct);
        if (!ModelState.IsValid) return Page();

        try
        {
            edit(Current);
            await db.SaveChangesAsync(ct);
            return RedirectToPage();
        }
        catch (StoryRuleException error)
        {
            ModelState.AddModelError("", error.Message);
        }
        catch (DbUpdateException error) when (error is DbUpdateConcurrencyException ||
            error.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.ChangeTracker.Clear();
            Current = await LoadAsync(ct);
            ModelState.AddModelError("", "Otro cambio se guardó primero. Revisa el estado e inténtalo de nuevo.");
        }

        return Page();
    }
}
