using Avalonia.Threading;

namespace MirrorsEdgeTweaks.Helpers
{
    // Marshals work onto the Avalonia UI thread.
    // Without a running Avalonia application, such as in unit tests, the work runs inline on the calling thread,
    // because nothing would ever pump a queued dispatcher operation.
    internal static class UiThread
    {
        private static Dispatcher? Dispatcher =>
            Avalonia.Application.Current is null ? null : Avalonia.Threading.Dispatcher.UIThread;

        public static bool CheckAccess() => Dispatcher?.CheckAccess() ?? true;

        // Runs the action and waits for it to finish.
        public static void Invoke(Action action)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess()) action();
            else dispatcher.Invoke(action);
        }

        public static T Invoke<T>(Func<T> func)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess()) return func();
            return dispatcher.Invoke(func);
        }

        // Runs the action without waiting when called from another thread.
        public static void Post(Action action)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess()) action();
            else dispatcher.Post(action);
        }

        // Always queues the action, so it runs after the work at the given priority has finished.
        public static void PostAt(Action action, DispatcherPriority priority)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null) action();
            else dispatcher.Post(action, priority);
        }

        public static Task InvokeAsync(Action action)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess())
            {
                action();
                return Task.CompletedTask;
            }
            return dispatcher.InvokeAsync(action).GetTask();
        }

        public static Task<T> InvokeAsync<T>(Func<Task<T>> func)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess()) return func();
            return dispatcher.InvokeAsync(func);
        }

        public static Task InvokeAsync(Func<Task> func)
        {
            var dispatcher = Dispatcher;
            if (dispatcher == null || dispatcher.CheckAccess()) return func();
            return dispatcher.InvokeAsync(func);
        }
    }
}
