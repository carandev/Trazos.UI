using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Trazos.UI.Tests.Forms;

public sealed class PeriodCreateLikeModel : IValidatableObject
{
    [Required(ErrorMessage = "Escribe la fecha de inicio del período.")]
    public DateOnly? StartDate { get; set; } = new DateOnly(2026, 9, 1);

    [Required(ErrorMessage = "Escribe la fecha de finalización del período.")]
    public DateOnly? EndDate { get; set; } = new DateOnly(2026, 9, 30);

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate is { } start && EndDate is { } end && end < start)
        {
            yield return new ValidationResult(
                "La fecha de finalización no puede ser anterior a la fecha de inicio.",
                [nameof(EndDate)]);
        }
    }
}
