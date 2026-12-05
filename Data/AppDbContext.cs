using Microsoft.EntityFrameworkCore;

namespace MediRed.Data;

public class AppUser
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public string Specialty { get; set; } = "";
    public string Initials { get; set; } = "";
    public string PasswordHash { get; set; } = "";
}

public class MedicalRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public AppUser Patient { get; set; } = null!;
    public string Title { get; set; } = "";
    public string Category { get; set; } = "";
    public DateTime ExamDate { get; set; }
    public string Facility { get; set; } = "";
    public string Professional { get; set; } = "";
    public string Summary { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<ResultValue> Results { get; set; } = [];
    public List<RecordPermission> Permissions { get; set; } = [];
}

public class ResultValue
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public string Name { get; set; } = "";
    public string Value { get; set; } = "";
    public string Reference { get; set; } = "";
}

public class RecordPermission
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord MedicalRecord { get; set; } = null!;
    public int DoctorId { get; set; }
    public AppUser Doctor { get; set; } = null!;
    public DateTime GrantedAtUtc { get; set; }
    public DateTime? RevokedAtUtc { get; set; }
}

public class ActivityEntry
{
    public int Id { get; set; }
    public int MedicalRecordId { get; set; }
    public MedicalRecord MedicalRecord { get; set; } = null!;
    public int ActorId { get; set; }
    public AppUser Actor { get; set; } = null!;
    public string Action { get; set; } = "";
    public DateTime OccurredAtUtc { get; set; }
}

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<MedicalRecord> Records => Set<MedicalRecord>();
    public DbSet<ResultValue> Results => Set<ResultValue>();
    public DbSet<RecordPermission> Permissions => Set<RecordPermission>();
    public DbSet<ActivityEntry> Activities => Set<ActivityEntry>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        model.Entity<MedicalRecord>().HasOne(x => x.Patient).WithMany().HasForeignKey(x => x.PatientId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<MedicalRecord>().HasMany(x => x.Results).WithOne().HasForeignKey(x => x.MedicalRecordId);
        model.Entity<RecordPermission>().HasIndex(x => new { x.MedicalRecordId, x.DoctorId }).IsUnique();
        model.Entity<RecordPermission>().HasOne(x => x.MedicalRecord).WithMany(x => x.Permissions).HasForeignKey(x => x.MedicalRecordId);
        model.Entity<RecordPermission>().HasOne(x => x.Doctor).WithMany().HasForeignKey(x => x.DoctorId).OnDelete(DeleteBehavior.Restrict);
        model.Entity<ActivityEntry>().HasOne(x => x.MedicalRecord).WithMany().HasForeignKey(x => x.MedicalRecordId);
        model.Entity<ActivityEntry>().HasOne(x => x.Actor).WithMany().HasForeignKey(x => x.ActorId).OnDelete(DeleteBehavior.Restrict);
    }
}
