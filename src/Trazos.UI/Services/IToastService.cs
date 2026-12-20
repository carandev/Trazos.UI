using System;
using System.Collections.Generic;
using Trazos.UI.Components;

namespace Trazos.UI.Services;

/// <summary>A notification that was shown to the user.</summary>
/// <param name="Id">Unique id.</param>
/// <param name="Type">Success, error, warning or information.</param>
/// <param name="Message">Text of the notification.</param>
/// <param name="Title">Optional title.</param>
/// <param name="CreatedAt">When it was shown.</param>
public sealed record ToastNotification(Guid Id, Toast.ToastType Type, string Message, string? Title, DateTimeOffset CreatedAt);

/// <summary>
/// Shows toasts to the current user and remembers the recent ones of the session.
/// <para>
/// Prefer it to the static methods of <see cref="Toast"/>: those reach the last <see cref="Toast"/>
/// rendered by the process, which on Blazor Server can belong to another user.
/// </para>
/// </summary>
public interface IToastService
{
    /// <summary>The recent notifications, newest first.</summary>
    IReadOnlyList<ToastNotification> History { get; }

    /// <summary>Raised when a notification is shown.</summary>
    event Action<ToastNotification>? Shown;

    /// <summary>Raised when <see cref="History"/> changes.</summary>
    event Action? HistoryChanged;

    /// <summary>Shows a notification.</summary>
    void Show(Toast.ToastType type, string message, string? title = null);

    /// <summary>Shows a success notification.</summary>
    void ShowSuccess(string message, string? title = null) => Show(Toast.ToastType.Success, message, title);

    /// <summary>Shows an error notification.</summary>
    void ShowError(string message, string? title = null) => Show(Toast.ToastType.Error, message, title);

    /// <summary>Shows a warning notification.</summary>
    void ShowWarning(string message, string? title = null) => Show(Toast.ToastType.Warning, message, title);

    /// <summary>Shows an information notification.</summary>
    void ShowInfo(string message, string? title = null) => Show(Toast.ToastType.Info, message, title);

    /// <summary>Empties <see cref="History"/>.</summary>
    void ClearHistory();
}
