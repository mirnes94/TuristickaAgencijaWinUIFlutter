using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace TuristickaAgencija.Model.Request
{
    public class PopunjenostIzvjestajRequest : IValidatableObject
    {
        [Required(ErrorMessage = "Odaberite početni datum.")]
        public DateTime? DatumOd { get; set; }

        [Required(ErrorMessage = "Odaberite krajnji datum.")]
        public DateTime? DatumDo { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DatumOd > DatumDo)
            {
                yield return new ValidationResult("Početni datum ne može biti nakon krajnjeg.", new[] { nameof(DatumOd) });
            }
        }
    }
}
