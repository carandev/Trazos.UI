using System.Text;

namespace Trazos.UI.Internal;

/// <summary>Date patterns shared by the culture-aware components.</summary>
internal static class DatePatterns
{
    /// <summary>Writes the day and the month of a .NET date pattern with two digits and the year with four, as the culture reads them.</summary>
    public static string TwoDigits(string pattern)
    {
        var builder = new StringBuilder();
        var index = 0;

        while (index < pattern.Length)
        {
            var current = pattern[index];
            if (current is 'd' or 'M' or 'y')
            {
                while (index < pattern.Length && pattern[index] == current)
                {
                    index++;
                }

                builder.Append(current switch
                {
                    'd' => "dd",
                    'M' => "MM",
                    _ => "yyyy",
                });
            }
            else
            {
                builder.Append(current);
                index++;
            }
        }

        return builder.ToString();
    }
}
