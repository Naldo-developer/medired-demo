using MediRed.Data;
using MediRed.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Pages.Registros;
public class DetalleModel(AppDbContext db, RecordAccessService access) : PageModel
{
    public MedicalRecord Record { get; set; } = null!;
    public List<AppUser> Doctors { get; set; } = [];
    public List<RecordPermission> Permissions { get; set; } = [];
    public bool Denied { get; set; }
    public bool IsDoctor => User.IsInRole("Doctor");
    [TempData] public string? Message { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        // Keep permission check and audit in the same SQLite transaction.
        await using var transaction = await db.Database.BeginTransactionAsync();
        var record = await access.ReadAsync(User, id);
        if (record is null) return Deny();
        Record = record;
        if (IsDoctor)
        {
            db.Activities.Add(new ActivityEntry { MedicalRecordId = id, ActorId = User.UserId(), Action = "Lectura", OccurredAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        else await LoadSharingAsync(id);
        await transaction.CommitAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCompartirAsync(int id, int doctorId)
    {
        if (!User.IsInRole("Paciente")) return Deny();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.Records.AnyAsync(x => x.Id == id && x.PatientId == User.UserId())) return Deny();
        var doctor = await db.Users.SingleOrDefaultAsync(x => x.Id == doctorId && x.Role == "Doctor");
        if (doctor is null)
        {
            Message = "Selecciona un profesional válido para compartir este registro.";
            return RedirectToPage(new { id });
        }
        var permission = await db.Permissions.SingleOrDefaultAsync(x => x.MedicalRecordId == id && x.DoctorId == doctorId);
        if (permission is { RevokedAtUtc: null })
        {
            Message = $"Este registro ya está compartido con {doctor.Name}. El permiso sigue activo, sin duplicarse.";
        }
        else
        {
            if (permission is null)
                db.Permissions.Add(new RecordPermission { MedicalRecordId = id, DoctorId = doctorId, GrantedAtUtc = DateTime.UtcNow });
            else
            {
                permission.GrantedAtUtc = DateTime.UtcNow;
                permission.RevokedAtUtc = null;
            }
            db.Activities.Add(new ActivityEntry { MedicalRecordId = id, ActorId = User.UserId(), Action = $"Compartido con {doctor.Name}", OccurredAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
            Message = $"Registro compartido con {doctor.Name}. Solo puede consultar este registro; el resto de tu historial sigue privado.";
        }
        await transaction.CommitAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostRevocarAsync(int id, int doctorId)
    {
        if (!User.IsInRole("Paciente")) return Deny();
        await using var transaction = await db.Database.BeginTransactionAsync();
        if (!await db.Records.AnyAsync(x => x.Id == id && x.PatientId == User.UserId())) return Deny();
        var permission = await db.Permissions.Include(x => x.Doctor).SingleOrDefaultAsync(x => x.MedicalRecordId == id && x.DoctorId == doctorId);
        if (permission is not null && permission.RevokedAtUtc is null)
        {
            permission.RevokedAtUtc = DateTime.UtcNow;
            db.Activities.Add(new ActivityEntry { MedicalRecordId = id, ActorId = User.UserId(), Action = $"Acceso revocado a {permission.Doctor.Name}", OccurredAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();
        }
        await transaction.CommitAsync();
        Message = "Acceso revocado. El profesional ya no puede abrir este registro, incluso con el enlace anterior.";
        return RedirectToPage(new { id });
    }

    private async Task LoadSharingAsync(int id)
    {
        Doctors = await db.Users.AsNoTracking().Where(x => x.Role == "Doctor").OrderBy(x => x.Id).ToListAsync();
        Permissions = await db.Permissions.AsNoTracking().Include(x => x.Doctor).Where(x => x.MedicalRecordId == id).OrderBy(x => x.Id).ToListAsync();
    }
    private PageResult Deny()
    {
        Denied = true;
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return Page();
    }
}
