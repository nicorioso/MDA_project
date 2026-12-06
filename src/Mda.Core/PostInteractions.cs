namespace Mda.Core;

public sealed class CharacterReply
{
    public Guid Id { get; private set; }
    public string PostSlug { get; private set; } = "";
    public string CharacterId { get; private set; } = "";
    public Character Author { get; private set; } = null!;
    public string Text { get; private set; } = "";
    public DateTime NarrativeAt { get; private set; }
    public DateTimeOffset PublishedAt { get; private set; }

    private CharacterReply() { }

    public CharacterReply(CharacterPost post, string characterId, string text, DateTime narrativeAt, DateTimeOffset now)
    {
        Id = Guid.NewGuid();
        PostSlug = post.Slug;
        CharacterId = characterId;
        Text = Story.RequiredText(text, 1000);
        NarrativeAt = Story.October(narrativeAt);
        if (NarrativeAt < post.NarrativeAt)
            throw new StoryRuleException("La respuesta debe ocurrir después del inicio del hilo o a la misma hora.");
        PublishedAt = now;
    }
}

public sealed class PostLike
{
    public string PostSlug { get; private set; } = "";
    public string CharacterId { get; private set; } = "";
    public Character Character { get; private set; } = null!;
    public DateTimeOffset PublishedAt { get; private set; }
}
