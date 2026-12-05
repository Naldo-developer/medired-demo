using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MediRed.Data;

public static class DemoData
{
    public const string DemoPassword = "MediRed2026!";

    public static async Task SeedAsync(AppDbContext db, PasswordHasher<AppUser> hasher)
    {
        // Only a truly empty database is seeded. Restarts never restore revoked permissions.
        if (await db.Users.AnyAsync()) return;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var users = new[]
        {
            User(1, "Lucía Torres", "lucia@medired.demo", "Paciente", "", "LT"),
            User(2, "Mateo Rivas", "mateo@medired.demo", "Paciente", "", "MR"),
            User(3, "Valeria Mendoza", "valeria@medired.demo", "Paciente", "", "VM"),
            User(4, "Diego Salazar", "diego@medired.demo", "Paciente", "", "DS"),
            User(5, "Dra. Camila Flores", "camila@medired.demo", "Doctor", "Medicina interna", "CF"),
            User(6, "Dr. Andrés Vega", "andres@medired.demo", "Doctor", "Cardiología", "AV"),
            User(7, "Dra. Elena Ruiz", "elena@medired.demo", "Doctor", "Medicina familiar", "ER")
        };
        foreach (var user in users) user.PasswordHash = hasher.HashPassword(user, DemoPassword);
        db.Users.AddRange(users);
        await db.SaveChangesAsync();
        db.Records.AddRange(
            Record(1, 1, "Hemograma de control", "Laboratorio", new(2026, 11, 24), "Clínica Los Olivos · Lima", "Lic. Mariana Paredes · Laboratorio clínico", "Control hematológico de rutina.", "Muestra de sangre venosa. Resultados simulados para la demostración académica; no corresponden a una persona real.",
                Value("Hemoglobina", "13,2 g/dL", "12,0 – 16,0 g/dL"), Value("Hematocrito", "39,5 %", "36,0 – 46,0 %"), Value("Leucocitos", "6 800 /µL", "4 000 – 10 000 /µL"), Value("Plaquetas", "245 000 /µL", "150 000 – 400 000 /µL")),
            Record(2, 1, "Consulta de medicina general", "Consulta", new(2026, 10, 16), "Centro Médico San Borja · Lima", "Dra. Elena Ruiz · Medicina familiar", "Consulta preventiva y revisión de antecedentes.", "Registro ficticio: consulta preventiva sin molestias referidas. Se acordó realizar un hemograma de control en noviembre."),
            Record(3, 1, "Perfil lipídico", "Laboratorio", new(2026, 8, 5), "Clínica Los Olivos · Lima", "Lic. Mariana Paredes · Laboratorio clínico", "Evaluación de rutina del perfil lipídico.", "Registro simulado de control preventivo. Muestra obtenida en ayunas.", Value("Colesterol total", "178 mg/dL", "Menor de 200 mg/dL"), Value("HDL", "56 mg/dL", "Mayor de 50 mg/dL"), Value("Triglicéridos", "110 mg/dL", "Menor de 150 mg/dL")),
            Record(4, 2, "Control de glucosa", "Laboratorio", new(2026, 11, 20), "Policlínico Miraflores · Lima", "Dra. Camila Flores · Medicina interna", "Seguimiento preventivo de glucosa en ayunas.", "Registro ficticio autorizado por Mateo para revisión en su próxima consulta.", Value("Glucosa en ayunas", "92 mg/dL", "70 – 99 mg/dL")),
            Record(5, 2, "Consulta de seguimiento", "Consulta", new(2026, 10, 10), "Policlínico Miraflores · Lima", "Dra. Camila Flores · Medicina interna", "Revisión preventiva de hábitos y antecedentes.", "Registro ficticio: se solicitó control de glucosa para la siguiente consulta."),
            Record(6, 3, "Electrocardiograma de control", "Cardiología", new(2026, 11, 12), "Centro Cardiológico del Sur · Lima", "Dr. Andrés Vega · Cardiología", "Control cardiológico preventivo.", "Informe ficticio: ritmo sinusal de 72 latidos por minuto. Registro creado únicamente para esta demo."),
            Record(7, 4, "Consulta de medicina familiar", "Consulta", new(2026, 11, 8), "Centro Médico San Borja · Lima", "Dra. Elena Ruiz · Medicina familiar", "Evaluación de rutina y antecedentes personales.", "Registro ficticio: revisión preventiva anual y orientación sobre hábitos de descanso.")
        );
        await db.SaveChangesAsync();
        db.Permissions.Add(new RecordPermission { MedicalRecordId = 4, DoctorId = 5, GrantedAtUtc = new DateTime(2026, 11, 21, 15, 0, 0, DateTimeKind.Utc) });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
    }

    public static async Task ResetAsync(AppDbContext db, PasswordHasher<AppUser> hasher)
    {
        // This explicit CLI command is the only destructive reset path; it is never exposed on the web.
        await using (var transaction = await db.Database.BeginTransactionAsync())
        {
            await db.Activities.ExecuteDeleteAsync();
            await db.Permissions.ExecuteDeleteAsync();
            await db.Results.ExecuteDeleteAsync();
            await db.Records.ExecuteDeleteAsync();
            await db.Users.ExecuteDeleteAsync();
            await transaction.CommitAsync();
        }
        await SeedAsync(db, hasher);
    }

    private static AppUser User(int id, string name, string email, string role, string specialty, string initials) =>
        new() { Id = id, Name = name, Email = email, Role = role, Specialty = specialty, Initials = initials };
    private static ResultValue Value(string name, string value, string reference) => new() { Name = name, Value = value, Reference = reference };
    private static MedicalRecord Record(int id, int patient, string title, string category, DateTime date, string facility, string professional, string summary, string notes, params ResultValue[] results) =>
        new() { Id = id, PatientId = patient, Title = title, Category = category, ExamDate = date, Facility = facility, Professional = professional, Summary = summary, Notes = notes, Results = [.. results] };
}
