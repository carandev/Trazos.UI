namespace Trazos.UI;

/// <summary>
/// Configuration options for the Trazos.UI library.
/// </summary>
public class TrazosUIOptions
{
    /// <summary>
    /// Gets or sets whether the application is currently running in a development environment.
    /// When true, development indicators (e.g., environment badge) and diagnostic aids can be active.
    /// </summary>
    public bool IsDevelopment { get; set; }

    /// <summary>
    /// Gets or sets the display name of the environment (e.g., "DEV", "STAGING", "LOCAL", "PROD").
    /// </summary>
    public string? EnvironmentName { get; set; }

    /// <summary>
    /// Gets or sets whether to display an environment badge in the AppShell when IsDevelopment is true.
    /// Defaults to true.
    /// </summary>
    public bool ShowEnvironmentBadge { get; set; } = true;

    /// <summary>
    /// Gets or sets the <c>localStorage</c> key that holds the user's theme. If you change it,
    /// also set <c>data-storage-key</c> on the <c>trazos-theme.js</c> script tag.
    /// </summary>
    public string ThemeStorageKey { get; set; } = "trazos-theme";

    /// <summary>Gets or sets the <c>theme-color</c> meta value in the light theme.</summary>
    public string ThemeLightColor { get; set; } = "#FAF7F2";

    /// <summary>Gets or sets the <c>theme-color</c> meta value in the dark theme.</summary>
    public string ThemeDarkColor { get; set; } = "#1A1512";

    /// <summary>Gets or sets how many recent notifications <c>IToastService.History</c> keeps. Defaults to 50.</summary>
    public int NotificationHistoryLimit { get; set; } = 50;

    /// <summary>
    /// Default texts of every component and the culture for dates and numbers. Use
    /// <see cref="TrazosLocalization.Spanish"/> or <see cref="TrazosLocalization.English"/>, or adjust any
    /// text. Unset, components keep the texts they shipped with.
    /// </summary>
    public TrazosLocalization Localization { get; set; } = TrazosLocalization.Default();

    /// <summary>
    /// How every <see cref="Components.DataTable{TItem}"/> stacks its rows into cards when it is narrow,
    /// unless the table sets <c>Stacked</c> itself. <see cref="Components.TableStackedMode.Auto"/> turns the rows
    /// into cards on phones and in narrow panels. Defaults to <see cref="Components.TableStackedMode.Never"/>.
    /// </summary>
    public Components.TableStackedMode TableStacked { get; set; } = Components.TableStackedMode.Never;

    /// <summary>
    /// What the row of buttons of every <see cref="Components.Tabs"/> does when it does not fit, unless the
    /// tabs set <c>Overflow</c> themselves. <see cref="Components.TabsOverflow.Scroll"/> keeps one row that
    /// scrolls sideways on phones. Defaults to <see cref="Components.TabsOverflow.Wrap"/>.
    /// </summary>
    public Components.TabsOverflow TabsOverflow { get; set; } = Components.TabsOverflow.Wrap;
}
