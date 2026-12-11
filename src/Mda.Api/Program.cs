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
    var clippings = await db.RevealedClippings
        .Select(item => new { item.PostSlug, Link = new ClippingLink(item.Slug, item.Title) })
        .ToDictionaryAsync(item => item.PostSlug, item => item.Link, ct);
    return posts.Select(post => post.ToPublicThread(clippings.GetValueOrDefault(post.Slug)))
        .OrderByDescending(item => item.NarrativeAt)
        .ThenBy(item => item.Slug, StringComparer.Ordinal).ToArray();
});
app.MapGet("/threads/{slug}", async (string slug, StoryDb db, CancellationToken ct) =>
{
    var post = await db.Threads.SingleOrDefaultAsync(item => item.Slug == slug, ct);
    if (post is null) return Results.NotFound();

    var clipping = await db.RevealedClippings.Where(item => item.PostSlug == slug)
        .Select(item => new ClippingLink(item.Slug, item.Title)).SingleOrDefaultAsync(ct);
    return Results.Ok(post.ToPublicThread(clipping));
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
    var clipping = await db.RevealedClippings.Where(item => item.Slug == slug)
        .Select(item => new { item.Title, item.Text, item.PostSlug, item.Post.NarrativeAt })
        .SingleOrDefaultAsync(ct);
    if (clipping is null) return Results.NotFound();

    var date = clipping.NarrativeAt;
    if (clipping.PostSlug == Story.Slug)
    {
        var replyDate = await db.CharacterReplies
            .Where(reply => reply.PostSlug == Story.Slug && reply.CharacterId == Character.CharlotteId)
            .OrderBy(reply => reply.PublishedAt).ThenBy(reply => reply.Id)
            .Select(reply => (DateTime?)reply.NarrativeAt).FirstOrDefaultAsync(ct);
        if (replyDate is null) return Results.NotFound();
        date = replyDate.Value;
    }

    return Results.Ok(new ClippingView(clipping.Title, clipping.Text, DateOnly.FromDateTime(date), clipping.PostSlug));
});
app.Run();
