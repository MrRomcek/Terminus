using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Pages.Subjects;

[Authorize]
public class IndexModel : PageModel
{
    private readonly AppDbContext _context;

    public IndexModel(AppDbContext context)
    {
        _context = context;
    }

    public List<SubjectWithCount> Subjects { get; set; } = [];

    public async Task OnGetAsync()
    {
        Subjects = await _context.Subjects
            .Select(s => new SubjectWithCount
            {
                Subject = s,
                TermCount = s.Terms.Count
            })
            .ToListAsync();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var subject = await _context.Subjects.FindAsync(id);
        if (subject != null)
        {
            _context.Subjects.Remove(subject);
            await _context.SaveChangesAsync();
        }
        return RedirectToPage();
    }

    public class SubjectWithCount
    {
        public required Subject Subject { get; set; }
        public int TermCount { get; set; }
    }
}
