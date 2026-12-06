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
    var posts = await db.CharacterPosts.AsNoTracking().Include(item => item.Author).ToListAsync(ct);
    var threads = posts.Select(item => item.ToPublicThread()).ToList();
    var story = await ReadStory(db, ct);
    if (story is not null) threads.Add(await ProjectStory(db, story, ct));
    return threads.OrderByDescending(item => item.NarrativeAt)
        .ThenBy(item => item.Slug, StringComparer.Ordinal).ToArray();
});
app.MapGet("/threads/{slug}", async (string slug, StoryDb db, CancellationToken ct) =>
{
    if (slug == Story.Slug)
    {
        var story = await ReadStory(db, ct);
        return story is null ? Results.NotFound() : Results.Ok(await ProjectStory(db, story, ct));
    }

    var post = await db.CharacterPosts.AsNoTracking().Include(item => item.Author)
        .SingleOrDefaultAsync(item => item.Slug == slug, ct);
    return post is null ? Results.NotFound() : Results.Ok(post.ToPublicThread());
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
    var clipping = story?.ToPublicClipping();
    return clipping is null ? Results.NotFound() : Results.Ok(clipping);
});
app.Run();

static Task<Story?> ReadStory(StoryDb db, CancellationToken ct) =>
    db.Stories.AsNoTracking().SingleOrDefaultAsync(story => story.Id == Story.FirstStory, ct);


static async Task<ThreadView> ProjectStory(StoryDb db, Story story, CancellationToken ct)
{
    var cast = await db.Characters.Where(person => person.Id == Character.ThomasId || person.Id == Character.CharlotteId)
        .ToDictionaryAsync(person => person.Id, person => person.ToPublic(), ct);
    return story.ToPublicThread(cast[Character.ThomasId], cast[Character.CharlotteId]);
}
