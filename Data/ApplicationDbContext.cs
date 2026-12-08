using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data;

public class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options)
{
    // Veritabani tablolari
    public DbSet<Clinic> Clinics => Set<Clinic>();

    public DbSet<ClinicWorkingHour> ClinicWorkingHours
        => Set<ClinicWorkingHour>();

    public DbSet<Service> Services => Set<Service>();

    public DbSet<Veterinarian> Veterinarians
        => Set<Veterinarian>();

    public DbSet<Specialty> Specialties => Set<Specialty>();

    public DbSet<VeterinarianSpecialty> VeterinarianSpecialties
        => Set<VeterinarianSpecialty>();

    public DbSet<VeterinarianService> VeterinarianServices
        => Set<VeterinarianService>();

    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities
        => Set<VeterinarianAvailability>();

    public DbSet<Pet> Pets => Set<Pet>();

    public DbSet<Vaccination> Vaccinations
        => Set<Vaccination>();

    public DbSet<Appointment> Appointments
        => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Klinik - Calisma saatleri
        builder.Entity<ClinicWorkingHour>()
            .HasOne(x => x.Clinic)
            .WithMany(x => x.WorkingHours)
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<ClinicWorkingHour>()
            .HasIndex(x => new { x.ClinicId, x.DayOfWeek })
            .IsUnique();

        // Klinik - Hizmet
        builder.Entity<Service>()
            .HasOne(x => x.Clinic)
            .WithMany(x => x.Services)
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Service>()
            .HasIndex(x => new { x.ClinicId, x.Name })
            .IsUnique();

        // Klinik - Veteriner
        builder.Entity<Veterinarian>()
            .HasOne(x => x.Clinic)
            .WithMany()
            .HasForeignKey(x => x.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner - Kullanici hesabi
        builder.Entity<Veterinarian>()
            .HasOne(x => x.User)
            .WithOne()
            .HasForeignKey<Veterinarian>(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Uzmanlik adlari benzersiz olmali
        builder.Entity<Specialty>()
            .HasIndex(x => x.Name)
            .IsUnique();

        // Veteriner - Uzmanlik ara tablosu
        builder.Entity<VeterinarianSpecialty>()
            .HasKey(x => new
            {
                x.VeterinarianId,
                x.SpecialtyId
            });

        builder.Entity<VeterinarianSpecialty>()
            .HasOne(x => x.Veterinarian)
            .WithMany(x => x.VeterinarianSpecialties)
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianSpecialty>()
            .HasOne(x => x.Specialty)
            .WithMany(x => x.VeterinarianSpecialties)
            .HasForeignKey(x => x.SpecialtyId)
            .OnDelete(DeleteBehavior.Cascade);

        // Veteriner - Hizmet ara tablosu
        builder.Entity<VeterinarianService>()
            .HasKey(x => new
            {
                x.VeterinarianId,
                x.ServiceId
            });

        builder.Entity<VeterinarianService>()
            .HasOne(x => x.Veterinarian)
            .WithMany(x => x.VeterinarianServices)
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianService>()
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        // Veteriner - Musaitlik saatleri
        builder.Entity<VeterinarianAvailability>()
            .HasOne(x => x.Veterinarian)
            .WithMany(x => x.Availabilities)
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinarianAvailability>()
            .HasIndex(x => new
            {
                x.VeterinarianId,
                x.DayOfWeek,
                x.StartTime,
                x.EndTime
            })
            .IsUnique();

        // Hayvan sahibi - Evcil hayvan
        builder.Entity<Pet>()
            .HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Evcil hayvan - Asi kayitlari
        builder.Entity<Vaccination>()
            .HasOne(x => x.Pet)
            .WithMany(x => x.Vaccinations)
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Vaccination>()
            .HasIndex(x => new
            {
                x.PetId,
                x.NextDoseDate
            });

        // Evcil hayvan - Randevu
        builder.Entity<Appointment>()
            .HasOne(x => x.Pet)
            .WithMany(x => x.Appointments)
            .HasForeignKey(x => x.PetId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner - Randevu
        builder.Entity<Appointment>()
            .HasOne(x => x.Veterinarian)
            .WithMany()
            .HasForeignKey(x => x.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        // Hizmet - Randevu
        builder.Entity<Appointment>()
            .HasOne(x => x.Service)
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Randevu sorgularini hizlandiran indeksler
        builder.Entity<Appointment>()
            .HasIndex(x => new
            {
                x.VeterinarianId,
                x.StartTime
            });

        builder.Entity<Appointment>()
            .HasIndex(x => new
            {
                x.PetId,
                x.StartTime
            });
    }
}