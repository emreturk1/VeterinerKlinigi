using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.DTOs;

public class CreateAppointmentDto
{
    [Required(ErrorMessage = "Evcil hayvan seçilmelidir.")]
    [Range(1, int.MaxValue)]
    public int? PetId { get; set; }

    [Required(ErrorMessage = "Hizmet seçilmelidir.")]
    [Range(1, int.MaxValue)]
    public int? ServiceId { get; set; }

    [Required(ErrorMessage = "Veteriner seçilmelidir.")]
    [Range(1, int.MaxValue)]
    public int? VeterinarianId { get; set; }

    [Required(ErrorMessage = "Tarih seçilmelidir.")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Randevu saati seçilmelidir.")]
    public TimeOnly? StartTime { get; set; }

    [StringLength(
        500,
        ErrorMessage = "Randevu notu en fazla 500 karakter olabilir.")]
    public string? OwnerNote { get; set; }
}