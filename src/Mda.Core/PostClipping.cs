namespace Mda.Core;

public sealed class PostClipping
{
    public const int TitleLimit = 120;
    public const int TextLimit = 5000;

    public string PostSlug { get; private set; } = "";
    public CharacterPost Post { get; private set; } = null!;
    public string Slug { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Text { get; private set; } = "";
    public DateTimeOffset? RevealedAt { get; private set; }
    public uint Version { get; private set; }

    private PostClipping() { }

    public PostClipping(string postSlug, string title, string text)
    {
        PostSlug = postSlug;
        Slug = postSlug == Story.Slug ? Story.ClippingSlug : Guid.NewGuid().ToString("N");
        SaveDraft(title, text);
    }

    public void SaveDraft(string title, string text)
    {
        if (RevealedAt.HasValue)
            throw new StoryRuleException("El recorte ya está habilitado.");

        var cleanTitle = title.Trim();
        if (cleanTitle.Length is 0 or > TitleLimit)
            throw new StoryRuleException($"El título debe tener entre 1 y {TitleLimit} caracteres.");

        Text = Story.RequiredText(text, TextLimit);
        Title = cleanTitle;
    }

    public void Reveal(bool hasClippingReply, DateTimeOffset now)
    {
        if (PostSlug == Story.Slug && !hasClippingReply)
            throw new StoryRuleException("Publica la respuesta de Charlotte para habilitar el recorte de Biblioteca.");

        RevealedAt ??= now;
    }
}
