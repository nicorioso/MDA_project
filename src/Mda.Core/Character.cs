namespace Mda.Core;

public sealed class Character
{
    public const string ThomasId = "thomas";
    public const string CharlotteId = "charlotte";
    public const int NameLimit = 80;
    public const int BiographyLimit = 500;

    public string Id { get; private set; } = "";
    public string Name { get; private set; } = "";
    public string Biography { get; private set; } = "";

    private Character() { }

    public Character(string name, string biography)
    {
        Id = Guid.NewGuid().ToString("N");
        Edit(name, biography);
    }

    public CharacterView ToPublic() => new(Id, Name);

    public void Edit(string name, string biography)
    {
        Name = name.Trim();
        Biography = biography.Trim();
    }
}

public sealed class CharacterPost
{
    public string Slug { get; private set; } = "";
    public string CharacterId { get; private set; } = "";
    public Character Author { get; private set; } = null!;
    public string Text { get; private set; } = "";
    public DateTime NarrativeAt { get; private set; }
    public DateTimeOffset PublishedAt { get; private set; }

    private CharacterPost() { }

    public CharacterPost(string characterId, string text, DateTime narrativeAt, DateTimeOffset now)
    {
        Slug = Guid.NewGuid().ToString("N");
        CharacterId = characterId;
        Text = Story.RequiredText(text, 1000);
        NarrativeAt = Story.October(narrativeAt);
        PublishedAt = now;
    }

    public ThreadView ToPublicThread() => new(Slug, Author.ToPublic(), Text, NarrativeAt, null, null);
}

public sealed record CharacterView(string Id, string Name);
public sealed record CharacterProfile(string Id, string Name, string Biography);
