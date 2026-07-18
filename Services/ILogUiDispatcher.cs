using System;
using System.Windows.Threading;

namespace Dreamine.Logging.Wpf.Services
{
    /// <summary>
    /// \if KO
    /// <para>로그 ViewModel용 UI 스레드 디스패치를 추상화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Abstracts UI-thread dispatching for log ViewModels.</para>
    /// \endif
    /// </summary>
    public interface ILogUiDispatcher
    {
        /// <summary>
        /// \if KO
        /// <para>일괄 UI 갱신에 사용하는 기본 디스패처를 가져옵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets the underlying dispatcher used by batched UI updates.</para>
        /// \endif
        /// </summary>
        Dispatcher Dispatcher { get; }

        /// <summary>
        /// \if KO
        /// <para>지정한 작업을 UI 스레드에서 동기 실행합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Executes the specified action synchronously on the UI thread.</para>
        /// \endif
        /// </summary>
        /// <param name="action">
        /// \if KO
        /// <para>실행할 작업입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The action to execute.</para>
        /// \endif
        /// </param>
        void Invoke(Action action);

        /// <summary>
        /// \if KO
        /// <para>지정한 작업을 UI 스레드에서 비동기 실행합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Executes the specified action asynchronously on the UI thread.</para>
        /// \endif
        /// </summary>
        /// <param name="action">
        /// \if KO
        /// <para>실행할 작업입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The action to execute.</para>
        /// \endif
        /// </param>
        void BeginInvoke(Action action);
    }
}
