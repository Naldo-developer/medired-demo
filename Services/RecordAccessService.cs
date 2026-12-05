using System.Security.Claims;
using MediRed.Data;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Services;

public class RecordAccessService(AppDbContext db)
{
    public async Task<MedicalRecord?> ReadAsync(ClaimsPrincipal user, int id)
    {
        var userId = user.UserId();
        // Filter in SQL before materializing any clinical data, on every request.
        return await db.Records.AsNoTracking().Include(x => x.Patient).Include(x => x.Results)
            .Where(x => x.Id == id &&
                ((user.IsInRole("Paciente") && x.PatientId == userId) ||
                 (user.IsInRole("Doctor") && x.Permissions.Any(p => p.DoctorId == userId && p.RevokedAtUtc == null))))
            .SingleOrDefaultAsync();
    }
}

public static class UserExtensions
{
    public static int UserId(this ClaimsPrincipal user) => int.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}

public static class LocalDate
{
    private static readonly System.Globalization.CultureInfo Spanish = System.Globalization.CultureInfo.GetCultureInfo("es-PE");
    private static readonly TimeZoneInfo Lima = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows() ? "SA Pacific Standard Time" : "America/Lima");
    public static string Date(DateTime date) => date.ToString("dd 'de' MMMM 'de' yyyy", Spanish);
    public static string ShortDate(DateTime date) => date.ToString("dd MMM yyyy", Spanish);
    public static string Time(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Lima).ToString("dd MMM yyyy · HH:mm:ss", Spanish);
}
