using Microsoft.EntityFrameworkCore;

namespace Mda.Core;

// The library story keeps its clipping and the original data used by the migration.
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

    public void SaveClipping(string text)
    {
        Require(RevealedAt is null, "El recorte ya está habilitado.");
        ClippingText = RequiredText(text, 5000);
    }

    public void Reveal(CharacterReply? reply, DateTimeOffset now)
    {
        Require(reply is not null && ClippingText is not null, "Publica la respuesta y guarda el borrador del recorte primero.");
        RevealedAt ??= now;
    }

    public ClippingView? ToPublicClipping(CharacterReply? reply) => RevealedAt.HasValue && reply is not null
        ? new(ClippingTitle, ClippingText!, DateOnly.FromDateTime(reply.NarrativeAt))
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

public sealed record ThreadView(string Slug, CharacterView Author, string Text, DateTime NarrativeAt, IReadOnlyList<CharacterView> Likes, IReadOnlyList<ReplyView> Replies)
{
    public int LikeCount => Likes.Count;
    public CharacterView? LikedBy => Likes.FirstOrDefault();
    public ReplyView? Reply => Replies.FirstOrDefault();
}
public sealed record ReplyView(Guid Id, CharacterView Author, string Text, DateTime NarrativeAt, string? ClippingSlug);
public sealed record ClippingView(string Title, string Text, DateOnly NarrativeDate);

public sealed class StoryDb(DbContextOptions<StoryDb> options) : DbContext(options)
{
    public DbSet<Story> Stories => Set<Story>();

    public DbSet<Character> Characters => Set<Character>();
    public DbSet<CharacterPost> CharacterPosts => Set<CharacterPost>();

    public DbSet<CharacterReply> CharacterReplies => Set<CharacterReply>();
    public DbSet<PostLike> PostLikes => Set<PostLike>();

    public IQueryable<CharacterPost> Threads => CharacterPosts.AsNoTracking()
        .Include(post => post.Author)
        .Include(post => post.Replies).ThenInclude(reply => reply.Author)
        .Include(post => post.Likes).ThenInclude(like => like.Character)
        .AsSplitQuery();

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
        post.Ignore(item => item.ClippingReply);
        post.Property(item => item.Slug).HasMaxLength(32).ValueGeneratedNever();
        post.Property(item => item.Text).HasMaxLength(1000);
        post.Property(item => item.NarrativeAt).HasColumnType("timestamp without time zone");
        post.HasOne(item => item.Author).WithMany().HasForeignKey(item => item.CharacterId)
            .OnDelete(DeleteBehavior.Restrict);

        var reply = model.Entity<CharacterReply>();
        reply.Property(item => item.Id).ValueGeneratedNever();
        reply.Property(item => item.Text).HasMaxLength(1000);
        reply.Property(item => item.NarrativeAt).HasColumnType("timestamp without time zone");
        reply.HasOne<CharacterPost>().WithMany(item => item.Replies).HasForeignKey(item => item.PostSlug);
        reply.HasOne(item => item.Author).WithMany().HasForeignKey(item => item.CharacterId)
            .OnDelete(DeleteBehavior.Restrict);

        var like = model.Entity<PostLike>();
        like.HasKey(item => new { item.PostSlug, item.CharacterId });
        like.HasOne<CharacterPost>().WithMany(item => item.Likes).HasForeignKey(item => item.PostSlug);
        like.HasOne(item => item.Character).WithMany().HasForeignKey(item => item.CharacterId)
            .OnDelete(DeleteBehavior.Restrict);

        var story = model.Entity<Story>();
        story.Property(item => item.Id).ValueGeneratedNever();
        story.Property(item => item.Version).IsRowVersion();
        story.Property(item => item.NarrativeAt).HasColumnType("timestamp without time zone");
        story.Property(item => item.ReplyNarrativeAt).HasColumnType("timestamp without time zone");
    }
}
