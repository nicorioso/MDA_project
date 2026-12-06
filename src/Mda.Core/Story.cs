using Microsoft.EntityFrameworkCore;

namespace Mda.Core;

public sealed record Character(string Id, string Name)
{
    public static readonly Character Thomas = new("thomas", "Thomas Thompson");
    public static readonly Character Charlotte = new("charlotte", "Charlotte Collins");
    public static Character[] All => [Thomas, Charlotte];
}

// This first story intentionally has one thread, one reply and one revelation.
public sealed class Story
{
    public const int FirstStory = 1;
    public const string Slug = "biblioteca";
    public const string ClippingSlug = "recorte-del-jueves";
    public const string ClippingTitle = "Recorte del jueves";

    public int Id { get; private set; } = FirstStory;
    public uint Version { get; private set; }
    public string ThreadText { get; private set; } = "";
    public DateTime NarrativeAt { get; private set; }
    public DateTimeOffset PublishedAt { get; private set; }
    public string? ReplyText { get; private set; }
    public DateTime? ReplyNarrativeAt { get; private set; }
    public DateTimeOffset? ReplyPublishedAt { get; private set; }
    public DateTimeOffset? LikedAt { get; private set; }
    public string? ClippingText { get; private set; }
    public DateTimeOffset? RevealedAt { get; private set; }

    private Story() { }

    public Story(string character, string text, DateTime narrativeAt, DateTimeOffset now)
    {
        Require(character == Character.Thomas.Id, "El hilo corresponde a Thomas.");
        ThreadText = RequiredText(text, 1000);
        NarrativeAt = October(narrativeAt);
        PublishedAt = now;
    }

    public void Reply(string character, string text, DateTime narrativeAt, DateTimeOffset now)
    {
        Require(character == Character.Charlotte.Id, "La respuesta corresponde a Charlotte.");
        Require(ReplyPublishedAt is null, "La respuesta ya está publicada.");
        var date = October(narrativeAt);
        Require(date >= NarrativeAt, "La respuesta debe ocurrir después del inicio del hilo o a la misma hora.");
        ReplyText = RequiredText(text, 1000);
        ReplyNarrativeAt = date;
        ReplyPublishedAt = now;
    }

    public void Like(string character, DateTimeOffset now)
    {
        Require(character == Character.Charlotte.Id, "El Me gusta corresponde a Charlotte.");
        LikedAt ??= now;
    }

    public void SaveClipping(string text)
    {
        Require(RevealedAt is null, "El recorte ya está habilitado.");
        ClippingText = RequiredText(text, 5000);
    }

    public void Reveal(DateTimeOffset now)
    {
        Require(ReplyPublishedAt.HasValue && ClippingText is not null, "Publica la respuesta y guarda el borrador del recorte primero.");
        RevealedAt ??= now;
    }

    public ThreadView ToPublicThread()
    {
        ReplyView? reply = ReplyPublishedAt.HasValue
            ? new(Character.Charlotte, ReplyText!, ReplyNarrativeAt!.Value, RevealedAt.HasValue ? ClippingSlug : null)
            : null;
        return new(Slug, Character.Thomas, ThreadText, NarrativeAt, LikedAt.HasValue ? Character.Charlotte : null, reply);
    }

    public ClippingView? ToPublicClipping() => RevealedAt.HasValue
        ? new(ClippingTitle, ClippingText!, DateOnly.FromDateTime(ReplyNarrativeAt!.Value))
        : null;

    private static DateTime October(DateTime date)
    {
        Require(date is { Year: 2007, Month: 10 }, "La fecha narrativa debe estar en octubre de 2007.");
        return DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
    }

    private static string RequiredText(string text, int limit)
    {
        var trimmed = text.Trim();
        Require(trimmed.Length > 0 && trimmed.Length <= limit, $"El texto debe tener entre 1 y {limit} caracteres.");
        return trimmed;
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new StoryRuleException(message);
    }
}

public sealed class StoryRuleException(string message) : Exception(message);

public sealed record ThreadView(string Slug, Character Author, string Text, DateTime NarrativeAt, Character? LikedBy, ReplyView? Reply);
public sealed record ReplyView(Character Author, string Text, DateTime NarrativeAt, string? ClippingSlug);
public sealed record ClippingView(string Title, string Text, DateOnly NarrativeDate);

public sealed class StoryDb(DbContextOptions<StoryDb> options) : DbContext(options)
{
    public DbSet<Story> Stories => Set<Story>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var story = model.Entity<Story>();
        story.Property(item => item.Id).ValueGeneratedNever();
        story.Property(item => item.Version).IsRowVersion();
        story.Property(item => item.NarrativeAt).HasColumnType("timestamp without time zone");
        story.Property(item => item.ReplyNarrativeAt).HasColumnType("timestamp without time zone");
    }
}
