using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Pages.Terms;

[Authorize]
public class EditModel : PageModel
{
    private readonly AppDbContext _context;

    public EditModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public Term Term { get; set; } = default!;

    public SelectList SubjectList { get; set; } = default!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var term = await _context.Terms.FindAsync(id);
        if (term == null)
        {
            return NotFound();
        }

        Term = term;
        SubjectList = new SelectList(await _context.Subjects.ToListAsync(), "Id", "Name");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            SubjectList = new SelectList(await _context.Subjects.ToListAsync(), "Id", "Name");
            return Page();
        }

        _context.Terms.Update(Term);
        await _context.SaveChangesAsync();

        return RedirectToPage("Index");
    }
}
