using System;
using System.Windows;
using System.Windows.Threading;

namespace Dreamine.Logging.Wpf.Services
{
    /// <summary>
    /// \if KO
    /// <para>WPF 로그 View용 UI 스레드 디스패치를 제공합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Provides UI-thread dispatching for WPF log Views.</para>
    /// \endif
    /// </summary>
    public sealed class WpfLogUiDispatcher : ILogUiDispatcher
    {
        /// <summary>
        /// \if KO
        /// <para>dispatcher 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the dispatcher value.</para>
        /// \endif
        /// </summary>
        private readonly Dispatcher _dispatcher;

        /// <summary>
        /// \if KO
        /// <para>기본 WPF <see cref="P:Dreamine.Logging.Wpf.Services.WpfLogUiDispatcher.Dispatcher" />를 가져옵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets the underlying WPF <see cref="P:Dreamine.Logging.Wpf.Services.WpfLogUiDispatcher.Dispatcher" />.</para>
        /// \endif
        /// </summary>
        public Dispatcher Dispatcher => _dispatcher;

        /// <summary>
        /// \if KO
        /// <para>현재 애플리케이션 또는 스레드 디스패처로 <see cref="WpfLogUiDispatcher"/>를 초기화합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Initializes <see cref="WpfLogUiDispatcher"/> with the current application or thread dispatcher.</para>
        /// \endif
        /// </summary>
        public WpfLogUiDispatcher()
            : this(Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher)
        {
        }

        /// <summary>
        /// \if KO
        /// <para>지정한 WPF 디스패처로 <see cref="T:Dreamine.Logging.Wpf.Services.WpfLogUiDispatcher" />를 초기화합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Initializes <see cref="T:Dreamine.Logging.Wpf.Services.WpfLogUiDispatcher" /> with the specified WPF dispatcher.</para>
        /// \endif
        /// </summary>
        /// <param name="dispatcher">
        /// \if KO
        /// <para>사용할 WPF 디스패처입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The WPF dispatcher to use.</para>
        /// \endif
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// \if KO
        /// <para><paramref name="dispatcher"/>가 <see langword="null"/>인 경우 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Thrown when <paramref name="dispatcher"/> is <see langword="null"/>.</para>
        /// \endif
        /// </exception>
        public WpfLogUiDispatcher(Dispatcher dispatcher)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
        }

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
        /// <exception cref="ArgumentNullException">
        /// \if KO
        /// <para><paramref name="action"/>이 <see langword="null"/>인 경우 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Thrown when <paramref name="action"/> is <see langword="null"/>.</para>
        /// \endif
        /// </exception>
        public void Invoke(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);

            if (_dispatcher.CheckAccess())
            {
                action();
                return;
            }

            _dispatcher.Invoke(action);
        }

        /// <summary>
        /// \if KO
        /// <para>지정한 작업을 UI 스레드의 <see cref="DispatcherPriority.Background"/> 우선순위로 비동기 실행합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Executes the action asynchronously on the UI thread at <see cref="DispatcherPriority.Background"/> priority.</para>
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
        /// <exception cref="ArgumentNullException">
        /// \if KO
        /// <para><paramref name="action"/>이 <see langword="null"/>인 경우 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Thrown when <paramref name="action"/> is <see langword="null"/>.</para>
        /// \endif
        /// </exception>
        public void BeginInvoke(Action action)
        {
            ArgumentNullException.ThrowIfNull(action);

            if (_dispatcher.CheckAccess())
            {
                action();
                return;
            }

            _dispatcher.BeginInvoke(action, DispatcherPriority.Background);
        }
    }
}
