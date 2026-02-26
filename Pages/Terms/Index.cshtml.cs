using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Pages.Terms;

[Authorize]
public class IndexModel : PageModel
{
    private readonly AppDbContext _context;

    public IndexModel(AppDbContext context)
    {
        _context = context;
    }

    public List<Term> Terms { get; set; } = [];
    public List<Subject> Subjects { get; set; } = [];

    [BindProperty(SupportsGet = true)]
    public int? SubjectId { get; set; }

    public async Task OnGetAsync()
    {
        Subjects = await _context.Subjects.OrderBy(s => s.Name).ToListAsync();

        var query = _context.Terms.Include(t => t.Subject).AsQueryable();

        if (SubjectId.HasValue)
        {
            query = query.Where(t => t.SubjectId == SubjectId);
        }

        Terms = await query.OrderBy(t => t.Name).ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var term = await _context.Terms.FindAsync(id);
        if (term != null)
        {
            _context.Terms.Remove(term);
            await _context.SaveChangesAsync();
        }
        return RedirectToPage();
    }
}
