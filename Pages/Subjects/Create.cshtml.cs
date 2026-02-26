using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Pages.Subjects;

[Authorize]
public class CreateModel : PageModel
{
    private readonly AppDbContext _context;

    public CreateModel(AppDbContext context)
    {
        _context = context;
    }

    [BindProperty]
    public Subject Subject { get; set; } = default!;

    public string[] AvailableColors { get; } = ["#6366f1", "#10b981", "#f59e0b", "#ef4444", "#8b5cf6", "#ec4899", "#06b6d4"];
    public string[] AvailableIcons { get; } = ["📚", "💻", "🌐", "🗄️", "🔬", "📐", "🎨", "🎵", "⚙️", "📊"];

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        _context.Subjects.Add(Subject);
        await _context.SaveChangesAsync();

        return RedirectToPage("Index");
    }
}
