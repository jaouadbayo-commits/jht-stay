using System.ComponentModel.DataAnnotations;

namespace JHTStay.Web.Models;

public class AvailabilitySearchViewModel
{
    [Required(ErrorMessage = "La date d'arrivée est obligatoire.")]
    [DataType(DataType.Date)]
    public DateTime? CheckIn { get; set; }

    [Required(ErrorMessage = "La date de départ est obligatoire.")]
    [DataType(DataType.Date)]
    public DateTime? CheckOut { get; set; }

    [Required(ErrorMessage = "Choisissez un type de chambre.")]
    public int? RoomTypeId { get; set; }

    [Range(1, 20, ErrorMessage = "Entre 1 et 20 personnes.")]
    public int Guests { get; set; } = 1;
}
