using MediRed.Data;
using MediRed.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Pages.Paciente;
public class ActividadModel(AppDbContext db) : PageModel
{
    public List<ActivityEntry> Entries { get; set; } = [];
    public async Task OnGetAsync() => Entries = await db.Activities.AsNoTracking()
        .Include(x => x.Actor).Include(x => x.MedicalRecord)
        .Where(x => x.MedicalRecord.PatientId == User.UserId())
        .OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.Id).ToListAsync();
}
