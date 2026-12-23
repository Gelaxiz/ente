using Ente.Auth.Core.Sync;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace Ente.Auth.App.Services;

public sealed class RemovedAccountPrompt : IRemovedAccountPrompt
{
    public static Window? Window { get; set; }

    public Task<RemovedAccountChoice> ChooseAsync(RemovedAccountNotice notice, TimeSpan limit, CancellationToken cancellationToken = default)
    {
        var window = Window;
        var queue = window?.DispatcherQueue;
        if (window is null || queue is null) return Task.FromResult(RemovedAccountChoice.KeepOnDevice);
        var done = new TaskCompletionSource<RemovedAccountChoice>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!queue.TryEnqueue(() => _ = ShowAsync(window, notice, limit, done, cancellationToken)))
            return Task.FromResult(RemovedAccountChoice.KeepOnDevice);
        return done.Task;
    }

    private static async Task ShowAsync(Window window, RemovedAccountNotice notice, TimeSpan limit, TaskCompletionSource<RemovedAccountChoice> done, CancellationToken cancellationToken)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling(limit.TotalSeconds));
        var dialog = new ContentDialog
        {
            XamlRoot = window.Content.XamlRoot,
            Title = $"Removed from Ente · {seconds}",
            Content = $"{notice.DisplayName} is still on this PC. Keep it here, sync it back, or delete it here too?",
            PrimaryButtonText = "Keep on this PC",
            SecondaryButtonText = "Sync back to Ente",
            CloseButtonText = "Delete from this PC",
            DefaultButton = ContentDialogButton.Primary
        };
        using var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) =>
        {
            seconds--;
            dialog.Title = seconds > 0 ? $"Removed from Ente · {seconds}" : "Removed from Ente";
            if (seconds > 0) return;
            timer.Stop();
            dialog.Hide();
            done.TrySetResult(RemovedAccountChoice.KeepOnDevice);
        };
        timer.Start();
        using var registration = cancellationToken.Register(() => window.DispatcherQueue.TryEnqueue(() =>
        {
            timer.Stop();
            dialog.Hide();
            done.TrySetResult(RemovedAccountChoice.KeepOnDevice);
        }));
        var result = await dialog.ShowAsync();
        timer.Stop();
        done.TrySetResult(result switch
        {
            ContentDialogResult.Primary => RemovedAccountChoice.KeepOnDevice,
            ContentDialogResult.Secondary => RemovedAccountChoice.SyncBack,
            _ => done.Task.IsCompleted ? RemovedAccountChoice.KeepOnDevice : RemovedAccountChoice.DeleteFromDevice
        });
    }
}
