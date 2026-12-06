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
    var story = await ReadStory(db, ct);
    return story is null ? Array.Empty<ThreadView>() : new[] { story.ToPublicThread() };
});
app.MapGet("/threads/{slug}", async (string slug, StoryDb db, CancellationToken ct) =>
{
    var story = slug == Story.Slug ? await ReadStory(db, ct) : null;
    return story is null ? Results.NotFound() : Results.Ok(story.ToPublicThread());
});
app.MapGet("/characters", () => Character.All);
app.MapGet("/characters/{id}", (string id) =>
{
    var character = Character.All.SingleOrDefault(person => person.Id == id);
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
