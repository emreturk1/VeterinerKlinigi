using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.ViewModels;

public class PatientDetailsViewModel
{
    public Pet Pet { get; set; } = null!;

    public List<Appointment> Appointments { get; set; } = new();
}