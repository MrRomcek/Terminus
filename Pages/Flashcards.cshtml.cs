using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Terminus.Data;
using Terminus.Models;

namespace Terminus.Pages;

public class FlashcardsModel : PageModel
{
    private readonly AppDbContext _context;

    public FlashcardsModel(AppDbContext context)
    {
        _context = context;
    }

    public List<Term> Terms { get; set; } = [];
    public List<Subject> Subjects { get; set; } = [];
    public Subject? CurrentSubject { get; set; }
    public int CurrentIndex { get; set; }
    public int CorrectCount { get; set; }
    public int TotalAnswered { get; set; }
    public bool IsComplete { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? SubjectId { get; set; }

    [BindProperty(SupportsGet = true)]
    public bool StartTraining { get; set; }

    public bool ShowSubjectSelection { get; set; }
    public int TotalTermsCount { get; set; }

    public async Task OnGetAsync()
    {
        // Load all subjects with term counts
        Subjects = await _context.Subjects
            .Include(s => s.Terms)
            .OrderBy(s => s.Name)
            .ToListAsync();

        TotalTermsCount = await _context.Terms.CountAsync();

        // Show subject selection if no subject chosen and not starting training
        if (!SubjectId.HasValue && !StartTraining)
        {
            ShowSubjectSelection = true;
            return;
        }

        IQueryable<Term> query = _context.Terms;

        if (SubjectId.HasValue)
        {
            query = query.Where(t => t.SubjectId == SubjectId);
            CurrentSubject = await _context.Subjects.FindAsync(SubjectId);
        }

        var allTerms = await query.ToListAsync();
        Terms = allTerms.OrderBy(_ => Random.Shared.Next()).ToList();

        // Save to session
        HttpContext.Session.SetString("TermIds", string.Join(",", Terms.Select(t => t.Id)));
        HttpContext.Session.SetInt32("CurrentIndex", 0);
        HttpContext.Session.SetInt32("CorrectCount", 0);
        HttpContext.Session.SetInt32("TotalAnswered", 0);
        if (SubjectId.HasValue)
        {
            HttpContext.Session.SetInt32("SubjectId", SubjectId.Value);
        }
        else
        {
            HttpContext.Session.Remove("SubjectId");
        }

        CurrentIndex = 0;
        CorrectCount = 0;
        TotalAnswered = 0;
        IsComplete = false;
    }

    public async Task<IActionResult> OnPostNextAsync(bool knew)
    {
        // Load from session
        CurrentIndex = HttpContext.Session.GetInt32("CurrentIndex") ?? 0;
        CorrectCount = HttpContext.Session.GetInt32("CorrectCount") ?? 0;
        TotalAnswered = HttpContext.Session.GetInt32("TotalAnswered") ?? 0;
        SubjectId = HttpContext.Session.GetInt32("SubjectId");

        if (SubjectId.HasValue)
        {
            CurrentSubject = await _context.Subjects.FindAsync(SubjectId);
        }

        await LoadTermsFromSessionAsync();

        if (knew)
        {
            CorrectCount++;
        }
        TotalAnswered++;
        CurrentIndex++;

        // Save to session
        HttpContext.Session.SetInt32("CurrentIndex", CurrentIndex);
        HttpContext.Session.SetInt32("CorrectCount", CorrectCount);
        HttpContext.Session.SetInt32("TotalAnswered", TotalAnswered);

        if (CurrentIndex >= Terms.Count)
        {
            IsComplete = true;
        }

        return Page();
    }

    public IActionResult OnPostRestart()
    {
        var subjectId = HttpContext.Session.GetInt32("SubjectId");
        HttpContext.Session.Clear();

        if (subjectId.HasValue)
        {
            return RedirectToPage(new { subjectId, startTraining = true });
        }
        return RedirectToPage(new { startTraining = true });
    }

    public IActionResult OnPostSelectSubject()
    {
        HttpContext.Session.Clear();
        return RedirectToPage();
    }

    private async Task LoadTermsFromSessionAsync()
    {
        var termIds = HttpContext.Session.GetString("TermIds");

        if (string.IsNullOrEmpty(termIds))
        {
            Terms = await _context.Terms.ToListAsync();
            return;
        }

        var ids = termIds.Split(',').Select(int.Parse).ToList();
        var termsDict = await _context.Terms.Where(t => ids.Contains(t.Id)).ToDictionaryAsync(t => t.Id);
        Terms = ids.Where(id => termsDict.ContainsKey(id)).Select(id => termsDict[id]).ToList();
    }
}
