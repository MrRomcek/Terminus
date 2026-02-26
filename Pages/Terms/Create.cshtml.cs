using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Pages.Terms;

[Authorize]
public class CreateModel : PageModel
{
    private readonly AppDbContext _context;

    public CreateModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public Term Term { get; set; } = default!;

    public SelectList SubjectList { get; set; } = default!;

    public async Task OnGetAsync()
    {
        SubjectList = new SelectList(await _context.Subjects.ToListAsync(), "Id", "Name");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            SubjectList = new SelectList(await _context.Subjects.ToListAsync(), "Id", "Name");
            return Page();
        }

        _context.Terms.Add(Term);
        await _context.SaveChangesAsync();

        return RedirectToPage("Index");
    }
}
