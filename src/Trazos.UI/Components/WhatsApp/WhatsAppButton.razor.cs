using System;
using System.Linq;
using Microsoft.AspNetCore.Components;

namespace Trazos.UI.Components;

public partial class WhatsAppButton
{

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private TrazosLocalization Texts => _texts ??= TrazosLocalization.Resolve(TrazosServices);

    private TrazosLocalization? _texts;
    [Parameter]
    public required string PhoneNumber { get; set; }

    [Parameter]
    public string DefaultCountryCode { get; set; } = "57";

    [Parameter]
    public bool ShowPhone { get; set; }

    private string WhatsAppUrl
    {
        get
        {
            var number = new string(PhoneNumber.Where(char.IsDigit).ToArray());
            if (number.StartsWith("0"))
            {
                number = number[1..];
            }
            if (!number.StartsWith(DefaultCountryCode) && !number.StartsWith($"+{DefaultCountryCode}"))
            {
                number = DefaultCountryCode + number;
            }
            return $"https://wa.me/{number}";
        }
    }
}
