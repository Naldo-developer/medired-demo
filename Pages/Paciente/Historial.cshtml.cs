using MediRed.Data;
using MediRed.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Pages.Paciente;
public class HistorialModel(AppDbContext db) : PageModel
{
    public List<MedicalRecord> Records { get; set; } = [];
    public string? Tipo { get; set; }
    public async Task OnGetAsync(string? tipo)
    {
        Tipo = tipo is "Laboratorio" or "Consulta" ? tipo : null;
        var query = db.Records.AsNoTracking().Include(x => x.Permissions).Where(x => x.PatientId == User.UserId());
        if (Tipo is not null) query = query.Where(x => x.Category == Tipo);
        Records = await query.OrderByDescending(x => x.ExamDate).ThenByDescending(x => x.Id).ToListAsync();
    }
}
