using Mda.Core;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<StoryDb>(options => options.UseNpgsql(
    builder.Configuration.GetConnectionString("Mda") ?? throw new InvalidOperationException("Configura ConnectionStrings__Mda.")));
var app = builder.Build();

app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    await next();
});

app.MapGet("/wall", async (StoryDb db, CancellationToken ct) =>
{
    var posts = await db.Threads.ToListAsync(ct);
    var clippingRevealed = (await ReadStory(db, ct))?.RevealedAt is not null;
    return posts.Select(post => post.ToPublicThread(clippingRevealed))
        .OrderByDescending(item => item.NarrativeAt)
        .ThenBy(item => item.Slug, StringComparer.Ordinal).ToArray();
});
app.MapGet("/threads/{slug}", async (string slug, StoryDb db, CancellationToken ct) =>
{
    var post = await db.Threads.SingleOrDefaultAsync(item => item.Slug == slug, ct);
    if (post is null) return Results.NotFound();

    var clippingRevealed = slug == Story.Slug && (await ReadStory(db, ct))?.RevealedAt is not null;
    return Results.Ok(post.ToPublicThread(clippingRevealed));
});
app.MapGet("/characters", async (StoryDb db, CancellationToken ct) =>
    await db.Characters.OrderBy(person => person.Id == Character.ThomasId ? 0 :
            person.Id == Character.CharlotteId ? 1 : 2).ThenBy(person => person.Name).ThenBy(person => person.Id)
        .Select(person => new CharacterView(person.Id, person.Name)).ToListAsync(ct));
app.MapGet("/characters/{id}", async (string id, StoryDb db, CancellationToken ct) =>
{
    var character = await db.Characters.Where(person => person.Id == id)
        .Select(person => new CharacterProfile(person.Id, person.Name, person.Biography)).SingleOrDefaultAsync(ct);
    return character is null ? Results.NotFound() : Results.Ok(character);
});
app.MapGet("/clippings/{slug}", async (string slug, StoryDb db, CancellationToken ct) =>
{
    var story = slug == Story.ClippingSlug ? await ReadStory(db, ct) : null;
    if (story?.RevealedAt is null) return Results.NotFound();

    var post = await db.Threads.SingleAsync(item => item.Slug == Story.Slug, ct);
    var clipping = story.ToPublicClipping(post.ClippingReply);
    return clipping is null ? Results.NotFound() : Results.Ok(clipping);
});
app.Run();

static Task<Story?> ReadStory(StoryDb db, CancellationToken ct) =>
    db.Stories.AsNoTracking().SingleOrDefaultAsync(story => story.Id == Story.FirstStory, ct);
