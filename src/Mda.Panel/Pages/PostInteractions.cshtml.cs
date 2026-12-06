using Mda.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Mda.Panel.Pages;

[Authorize(Policy = "Editor")]
public sealed class PostInteractionsModel(StoryDb db, IConfiguration configuration) : PageModel
{
    [TempData]
    public string? Confirmation { get; set; }

    [BindProperty]
    public string? CharacterId { get; set; }

    [BindProperty]
    public DateTime? NarrativeAt { get; set; }

    [BindProperty]
    public string? Text { get; set; }

    public ThreadView Thread { get; private set; } = null!;
    public IReadOnlyList<Character> Characters { get; private set; } = [];

    public Uri PublicThreadUrl =>
        new(new Uri(configuration["PublicSiteUrl"] ?? "http://127.0.0.1:5100"), $"/hilos/{Thread.Slug}");

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken ct) =>
        await LoadAsync(slug, ct) is null ? NotFound() : Page();

    public async Task<IActionResult> OnPostReplyAsync(string slug, CancellationToken ct)
    {
        var post = await LoadAsync(slug, ct);
        if (post is null) return NotFound();

        ValidateCharacter(CharacterId);
        if (NarrativeAt is null) ModelState.AddModelError("", "Ingresa la fecha narrativa de la respuesta.");
        if (!ModelState.IsValid) return Page();

        try
        {
            db.CharacterReplies.Add(new CharacterReply(post, CharacterId!, Text ?? "", NarrativeAt!.Value, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync(ct);
        }
        catch (StoryRuleException error)
        {
            ModelState.AddModelError("", error.Message);
            return Page();
        }

        Confirmation = "Respuesta publicada.";
        return RedirectToPage(new { slug });
    }

    public async Task<IActionResult> OnPostLikeAsync(string slug, string? likeCharacterId, CancellationToken ct)
    {
        if (await LoadAsync(slug, ct) is null) return NotFound();

        ValidateCharacter(likeCharacterId);
        if (!ModelState.IsValid) return Page();

        var added = await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO "PostLikes" ("PostSlug", "CharacterId", "PublishedAt")
            VALUES ({slug}, {likeCharacterId!}, {DateTimeOffset.UtcNow})
            ON CONFLICT ("PostSlug", "CharacterId") DO NOTHING
            """, ct);
        Confirmation = added == 0 ? "El personaje ya había dado Me gusta." : "Me gusta añadido.";
        return RedirectToPage(new { slug });
    }

    public async Task<IActionResult> OnPostUnlikeAsync(string slug, string? likeCharacterId, CancellationToken ct)
    {
        if (await LoadAsync(slug, ct) is null) return NotFound();

        ValidateCharacter(likeCharacterId);
        if (!ModelState.IsValid) return Page();

        var removed = await db.PostLikes
            .Where(like => like.PostSlug == slug && like.CharacterId == likeCharacterId)
            .ExecuteDeleteAsync(ct);
        Confirmation = removed == 0 ? "El personaje ya no tenía un Me gusta." : "Me gusta retirado.";
        return RedirectToPage(new { slug });
    }

    private void ValidateCharacter(string? id)
    {
        if (!Characters.Any(character => character.Id == id))
            ModelState.AddModelError("", "Selecciona un personaje de la lista.");
    }

    private async Task<CharacterPost?> LoadAsync(string slug, CancellationToken ct)
    {
        var post = await db.Threads.SingleOrDefaultAsync(item => item.Slug == slug, ct);
        if (post is null) return null;

        Thread = post.ToPublicThread(clippingRevealed: false);
        Characters = await db.Characters.AsNoTracking().OrderBy(person => person.Name)
            .ThenBy(person => person.Id).ToListAsync(ct);
        return post;
    }
}
