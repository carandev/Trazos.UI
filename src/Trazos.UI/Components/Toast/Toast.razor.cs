using Microsoft.AspNetCore.Components;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Trazos.UI.Services;

namespace Trazos.UI.Components;

/// <summary>
/// Shows the notifications of <see cref="IToastService"/>, or of the static methods of this class.
/// Render it once, at the root of the app.
/// </summary>
public partial class Toast : IDisposable
{

    [Inject]
    private IServiceProvider TrazosServices { get; set; } = default!;

    private TrazosLocalization Texts => _texts ??= TrazosLocalization.Resolve(TrazosServices);

    private TrazosLocalization? _texts;
    private readonly List<ToastItem> _toasts = [];
    private static Toast? _instance;
    private IToastService? _service;

    protected override void OnInitialized()
    {
        _instance = this;
        _service = TrazosServices.GetService<IToastService>();
        if (_service is not null)
        {
            _service.Shown += HandleShown;
        }
    }

    private void HandleShown(ToastNotification notification) =>
        _ = InvokeAsync(() => AddToast(notification.Message, notification.Type, notification.Title));

    public void Dispose()
    {
        if (_service is not null)
        {
            _service.Shown -= HandleShown;
        }

        if (_instance == this)
        {
            _instance = null;
        }
    }

    public static void ShowSuccess(string message, string? title = null)
        => Show(message, ToastType.Success, title);

    public static void ShowError(string message, string? title = null)
        => Show(message, ToastType.Error, title);

    public static void ShowWarning(string message, string? title = null)
        => Show(message, ToastType.Warning, title);

    public static void ShowInfo(string message, string? title = null)
        => Show(message, ToastType.Info, title);

    private static void Show(string message, ToastType type, string? title = null)
    {
        if (_instance is not { } instance)
        {
            return;
        }

        // Through the service when there is one, so the history has these too.
        if (instance._service is { } service)
        {
            service.Show(type, message, title);
        }
        else
        {
            instance.AddToast(message, type, title);
        }
    }

    /// <summary>What the live region reads for a toast: its title, when it has one, then its message.</summary>
    private static string Announcement(ToastItem toast) =>
        string.IsNullOrEmpty(toast.Title) ? toast.Message : $"{toast.Title}. {toast.Message}";

    private void AddToast(string message, ToastType type, string? title)
    {
        var toast = new ToastItem
        {
            Id = Guid.NewGuid(),
            Message = message,
            Type = type,
            Title = title
        };

        _toasts.Add(toast);
        StateHasChanged();

        _ = Task.Delay(5000).ContinueWith(_ =>
        {
            InvokeAsync(() => RemoveToast(toast.Id));
        });
    }

    private void RemoveToast(Guid id)
    {
        var toast = _toasts.FirstOrDefault(t => t.Id == id);
        if (toast != null)
        {
            toast.IsExiting = true;
            StateHasChanged();

            _ = Task.Delay(300).ContinueWith(_ =>
            {
                InvokeAsync(() =>
                {
                    _toasts.Remove(toast);
                    StateHasChanged();
                });
            });
        }
    }

    public class ToastItem
    {
        public Guid Id { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Title { get; set; }
        public ToastType Type { get; set; }
        public bool IsExiting { get; set; }
    }

    public enum ToastType
    {
        Success,
        Error,
        Warning,
        Info
    }
}
