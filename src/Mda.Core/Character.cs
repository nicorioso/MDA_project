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
    public DateTimeOffset? PublishedAt { get; private set; }
    public uint Version { get; private set; }

    public ICollection<CharacterReply> Replies { get; } = new List<CharacterReply>();
    public ICollection<PostLike> Likes { get; } = new List<PostLike>();

    private CharacterPost() { }

    public CharacterPost(string characterId, string text, DateTime narrativeAt)
    {
        Slug = Guid.NewGuid().ToString("N");
        EditDraft(characterId, text, narrativeAt);
    }

    public void EditDraft(string characterId, string text, DateTime narrativeAt)
    {
        if (PublishedAt is not null)
            throw new StoryRuleException("Solo puedes corregir el texto de una publicación.");

        var date = Story.October(narrativeAt);
        EditText(text);
        CharacterId = characterId;
        NarrativeAt = date;
    }

    public void EditText(string text) => Text = Story.RequiredText(text, 1000);

    public CharacterReply? ClippingReply => Replies.Where(reply => reply.CharacterId == Character.CharlotteId)
        .OrderBy(reply => reply.PublishedAt).ThenBy(reply => reply.Id).FirstOrDefault();

    public ThreadView ToPublicThread(ClippingLink? clipping)
    {
        var clippingReply = clipping is not null && Slug == Story.Slug ? ClippingReply : null;
        return new(Slug, Author.ToPublic(), Text, NarrativeAt,
            Likes.OrderBy(like => like.PublishedAt).ThenBy(like => like.CharacterId)
                .Select(like => like.Character.ToPublic()).ToArray(),
            Replies.OrderBy(reply => reply.NarrativeAt).ThenBy(reply => reply.PublishedAt).ThenBy(reply => reply.Id)
                .Select(reply => new ReplyView(reply.Id, reply.Author.ToPublic(), reply.Text, reply.NarrativeAt,
                    reply == clippingReply ? clipping?.Slug : null,
                    reply == clippingReply ? clipping?.Title : null)).ToArray(),
            Slug == Story.Slug ? null : clipping);
    }
}

public sealed record CharacterView(string Id, string Name);
public sealed record CharacterProfile(string Id, string Name, string Biography);
