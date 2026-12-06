using Microsoft.EntityFrameworkCore;

namespace Mda.Core;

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
        Require(character == Character.ThomasId, "El hilo corresponde a Thomas.");
        ThreadText = RequiredText(text, 1000);
        NarrativeAt = October(narrativeAt);
        PublishedAt = now;
    }

    public void Reply(string character, string text, DateTime narrativeAt, DateTimeOffset now)
    {
        Require(character == Character.CharlotteId, "La respuesta corresponde a Charlotte.");
        Require(ReplyPublishedAt is null, "La respuesta ya está publicada.");
        var date = October(narrativeAt);
        Require(date >= NarrativeAt, "La respuesta debe ocurrir después del inicio del hilo o a la misma hora.");
        ReplyText = RequiredText(text, 1000);
        ReplyNarrativeAt = date;
        ReplyPublishedAt = now;
    }

    public void Like(string character, DateTimeOffset now)
    {
        Require(character == Character.CharlotteId, "El Me gusta corresponde a Charlotte.");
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

    public ThreadView ToPublicThread(CharacterView thomas, CharacterView charlotte)
    {
        ReplyView? reply = ReplyPublishedAt.HasValue
            ? new(charlotte, ReplyText!, ReplyNarrativeAt!.Value, RevealedAt.HasValue ? ClippingSlug : null)
            : null;
        return new(Slug, thomas, ThreadText, NarrativeAt, LikedAt.HasValue ? charlotte : null, reply);
    }

    public ClippingView? ToPublicClipping() => RevealedAt.HasValue
        ? new(ClippingTitle, ClippingText!, DateOnly.FromDateTime(ReplyNarrativeAt!.Value))
        : null;

    internal static DateTime October(DateTime date)
    {
        Require(date is { Year: 2007, Month: 10 }, "La fecha narrativa debe estar en octubre de 2007.");
        return DateTime.SpecifyKind(date, DateTimeKind.Unspecified);
    }

    internal static string RequiredText(string text, int limit)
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

public sealed record ThreadView(string Slug, CharacterView Author, string Text, DateTime NarrativeAt, CharacterView? LikedBy, ReplyView? Reply);
public sealed record ReplyView(CharacterView Author, string Text, DateTime NarrativeAt, string? ClippingSlug);
public sealed record ClippingView(string Title, string Text, DateOnly NarrativeDate);

public sealed class StoryDb(DbContextOptions<StoryDb> options) : DbContext(options)
{
    public DbSet<Story> Stories => Set<Story>();

    public DbSet<Character> Characters => Set<Character>();
    public DbSet<CharacterPost> CharacterPosts => Set<CharacterPost>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var character = model.Entity<Character>();
        character.Property(item => item.Id).HasMaxLength(32).ValueGeneratedNever();
        character.Property(item => item.Name).HasMaxLength(Character.NameLimit);
        character.Property(item => item.Biography).HasMaxLength(Character.BiographyLimit);
        character.HasData(
            new { Id = Character.ThomasId, Name = "Thomas Thompson", Biography = "" },
            new { Id = Character.CharlotteId, Name = "Charlotte Collins", Biography = "" });

        var post = model.Entity<CharacterPost>();
        post.HasKey(item => item.Slug);
        post.Property(item => item.Slug).HasMaxLength(32).ValueGeneratedNever();
        post.Property(item => item.Text).HasMaxLength(1000);
        post.Property(item => item.NarrativeAt).HasColumnType("timestamp without time zone");
        post.HasOne(item => item.Author).WithMany().HasForeignKey(item => item.CharacterId)
            .OnDelete(DeleteBehavior.Restrict);

        var story = model.Entity<Story>();
        story.Property(item => item.Id).ValueGeneratedNever();
        story.Property(item => item.Version).IsRowVersion();
        story.Property(item => item.NarrativeAt).HasColumnType("timestamp without time zone");
        story.Property(item => item.ReplyNarrativeAt).HasColumnType("timestamp without time zone");
    }
}
