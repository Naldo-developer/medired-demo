using MediRed.Data;
using MediRed.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Pages.Doctor;
public class CompartidosModel(AppDbContext db) : PageModel
{
    public List<RecordPermission> Permissions { get; set; } = [];
    public async Task OnGetAsync() => Permissions = await db.Permissions.AsNoTracking()
        .Include(x => x.MedicalRecord).ThenInclude(x => x.Patient)
        .Where(x => x.DoctorId == User.UserId() && x.RevokedAtUtc == null)
        .OrderByDescending(x => x.MedicalRecord.ExamDate).ToListAsync();
}
