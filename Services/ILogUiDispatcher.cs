using System;
using System.Windows.Threading;

namespace Dreamine.Logging.Wpf.Services
{
    /// <summary>
    /// Abstracts UI thread dispatching for log view models.
    /// </summary>
    public interface ILogUiDispatcher
    {
        /// <summary>
        /// Gets the underlying dispatcher used by batched UI updates.
        /// </summary>
        Dispatcher Dispatcher { get; }

        /// <summary>
        /// Executes the specified action on the UI thread.
        /// </summary>
        /// <param name="action">The action to execute.</param>
        void Invoke(Action action);

        /// <summary>
        /// Executes the specified action asynchronously on the UI thread.
        /// </summary>
        /// <param name="action">The action to execute.</param>
        void BeginInvoke(Action action);
    }
}
