using MirrorsEdgeTweaks.Helpers;
using AvaloniaDispatcher = Avalonia.Threading.Dispatcher;
using AvaloniaPriority = Avalonia.Threading.DispatcherPriority;

namespace System.Windows.Threading
{
    // Fork: WPF's dispatcher on top of Avalonia's UI thread (see Compat/README.md).
    // Without a running Avalonia application, such as in unit tests, work runs inline on the calling thread, as UiThread does.
    public sealed class Dispatcher
    {
        private static AvaloniaDispatcher? UIThread =>
            Avalonia.Application.Current is null ? null : AvaloniaDispatcher.UIThread;

        public bool CheckAccess() => UiThread.CheckAccess();

        public void Invoke(Action callback) => UiThread.Invoke(callback);

        public TResult Invoke<TResult>(Func<TResult> callback) => UiThread.Invoke(callback);

        // As in WPF, the work is queued even when called from the UI thread.
        public Task InvokeAsync(Action callback, DispatcherPriority priority = DispatcherPriority.Normal)
        {
            if (UIThread is not { } dispatcher)
            {
                callback();
                return Task.CompletedTask;
            }
            return dispatcher.InvokeAsync(callback, priority.ToAvalonia()).GetTask();
        }

        public Task<TResult> InvokeAsync<TResult>(Func<TResult> callback, DispatcherPriority priority = DispatcherPriority.Normal)
        {
            if (UIThread is not { } dispatcher)
                return Task.FromResult(callback());
            return dispatcher.InvokeAsync(callback, priority.ToAvalonia()).GetTask();
        }
    }

    // WPF's priorities, in its order. Each maps to the Avalonia priority of the same name, except the deprecated DataBind.
    public enum DispatcherPriority
    {
        Inactive,
        SystemIdle,
        ApplicationIdle,
        ContextIdle,
        Background,
        Input,
        Loaded,
        Render,
        DataBind,
        Normal,
        Send,
    }

    internal static class DispatcherPriorityExtensions
    {
        public static AvaloniaPriority ToAvalonia(this DispatcherPriority priority) => priority switch
        {
            DispatcherPriority.Inactive => AvaloniaPriority.Inactive,
            DispatcherPriority.SystemIdle => AvaloniaPriority.SystemIdle,
            DispatcherPriority.ApplicationIdle => AvaloniaPriority.ApplicationIdle,
            DispatcherPriority.ContextIdle => AvaloniaPriority.ContextIdle,
            DispatcherPriority.Background => AvaloniaPriority.Background,
            DispatcherPriority.Input => AvaloniaPriority.Input,
            DispatcherPriority.Loaded => AvaloniaPriority.Loaded,
            DispatcherPriority.Render => AvaloniaPriority.Render,
            DispatcherPriority.DataBind => AvaloniaPriority.Render, // Avalonia has deprecated its DataBind priority.
            DispatcherPriority.Send => AvaloniaPriority.Send,
            _ => AvaloniaPriority.Normal,
        };
    }

    // Avalonia's timer has the same members that upstream uses: Interval, Tick, Start and Stop.
    public class DispatcherTimer : Avalonia.Threading.DispatcherTimer
    {
    }
}
