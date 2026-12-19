using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Trazos.UI.Components;

namespace Trazos.UI.Services;

/// <inheritdoc cref="IToastService" />
public sealed class ToastService(TrazosUIOptions options) : IToastService
{
    private readonly Lock _lock = new();

    // Replaced on every change, so a reader always sees a complete list.
    private ToastNotification[] _history = [];

    /// <inheritdoc />
    public IReadOnlyList<ToastNotification> History => _history;

    /// <inheritdoc />
    public event Action<ToastNotification>? Shown;

    /// <inheritdoc />
    public event Action? HistoryChanged;

    /// <inheritdoc />
    public void Show(Toast.ToastType type, string message, string? title = null)
    {
        var notification = new ToastNotification(Guid.NewGuid(), type, message, title, DateTimeOffset.Now);
        lock (_lock)
        {
            _history = [.. _history.Prepend(notification).Take(Math.Max(0, options.NotificationHistoryLimit))];
        }

        Shown?.Invoke(notification);
        HistoryChanged?.Invoke();
    }

    /// <inheritdoc />
    public void ClearHistory()
    {
        lock (_lock)
        {
            _history = [];
        }

        HistoryChanged?.Invoke();
    }
}
