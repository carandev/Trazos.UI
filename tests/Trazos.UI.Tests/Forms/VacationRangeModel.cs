using System.ComponentModel.DataAnnotations;

namespace Trazos.UI.Tests.Forms;

/// <summary>Model of a period of vacations, the case of a date range.</summary>
public sealed class VacationRangeModel
{
    [Required(ErrorMessage = "Enter the period.")]
    public DateOnly? Start { get; set; }

    [Required(ErrorMessage = "Enter the period.")]
    public DateOnly? End { get; set; }
}

/// <summary>Model of a period whose two dates carry a different message each.</summary>
public sealed class DifferentMessageRangeModel
{
    [Required(ErrorMessage = "Enter the start date.")]
    public DateOnly? Start { get; set; }

    [Required(ErrorMessage = "Enter the end date.")]
    public DateOnly? End { get; set; }
}
