using System.ComponentModel.DataAnnotations;
using Mda.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Mda.Panel.Pages;

[Authorize(Policy = "Editor")]
public sealed class CharactersModel(StoryDb db) : PageModel
{
    public IReadOnlyList<Character> Characters { get; private set; } = [];
    public string? EditingId { get; private set; }

    [BindProperty]
    public CharacterInput Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync([FromRoute] string? id, CancellationToken ct)
    {
        await LoadAsync(ct);
        if (id is null) return Page();

        var character = Characters.SingleOrDefault(person => person.Id == id);
        if (character is null) return NotFound();

        EditingId = character.Id;
        Input = new() { Name = character.Name, Biography = character.Biography };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromRoute] string? id, CancellationToken ct)
    {
        Character? character = null;
        if (id is not null)
        {
            character = await db.Characters.SingleOrDefaultAsync(person => person.Id == id, ct);
            if (character is null) return NotFound();
            EditingId = character.Id;
        }

        if (!ModelState.IsValid)
        {
            await LoadAsync(ct);
            return Page();
        }

        if (character is null)
        {
            character = new Character(Input.Name, Input.Biography);
            db.Characters.Add(character);
        }
        else
        {
            character.Edit(Input.Name, Input.Biography);
        }

        await db.SaveChangesAsync(ct);
        return RedirectToPage(new { id = character.Id });
    }

    private async Task LoadAsync(CancellationToken ct) =>
        Characters = await db.Characters.AsNoTracking().OrderBy(person => person.Name).ThenBy(person => person.Id).ToListAsync(ct);

    public sealed class CharacterInput
    {
        [Required(ErrorMessage = "Escribe el nombre visible.")]
        [StringLength(Character.NameLimit, ErrorMessage = "El nombre debe tener máximo 80 caracteres.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Escribe una biografía breve.")]
        [StringLength(Character.BiographyLimit, ErrorMessage = "La biografía debe tener máximo 500 caracteres.")]
        public string Biography { get; set; } = "";
    }
}
