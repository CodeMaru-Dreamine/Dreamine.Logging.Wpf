using System;
using System.Windows;
using Dreamine.Logging.Options;
using Dreamine.Logging.Registration;
using Dreamine.Logging.Wpf.Services;
using Dreamine.Logging.Wpf.ViewModels;
using Dreamine.MVVM.Core;

namespace Dreamine.Logging.Wpf.Registration;

/// <summary>
/// \if KO
/// <para>Dreamine WPF 로깅 서비스 등록 도우미를 제공합니다.</para>
/// \endif
/// \if EN
/// <para>Provides registration helpers for Dreamine WPF logging services.</para>
/// \endif
/// </summary>
public static class DreamineLoggingWpfRegistration
{
    /// <summary>
    /// \if KO
    /// <para>Sync Root 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the sync root value.</para>
    /// \endif
    /// </summary>
    private static readonly object SyncRoot = new();
    /// <summary>
    /// \if KO
    /// <para>is Exit Handler Registered 값을 보관합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Stores the is exit handler registered value.</para>
    /// \endif
    /// </summary>
    private static bool _isExitHandlerRegistered;

    /// <summary>
    /// \if KO
    /// <para>Dreamine 핵심 로깅 및 WPF UI 로깅 서비스를 등록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Registers Dreamine core logging and WPF UI logging services.</para>
    /// \endif
    /// </summary>
    /// <param name="configure">
    /// \if KO
    /// <para>선택적 로깅 구성 작업입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The optional logging configuration action.</para>
    /// \endif
    /// </param>
    public static void Register(Action<DreamineLoggingOptions>? configure = null)
    {
        var options = new DreamineLoggingOptions();
        configure?.Invoke(options);

        IAsyncDisposable shutdownHandle = DreamineLoggingRegistration.Register(options);

        DMContainer.RegisterSingleton<WpfLogUiDispatcher>(
            new WpfLogUiDispatcher());
        DMContainer.RegisterSingleton<ILogUiDispatcher>(
            DMContainer.Resolve<WpfLogUiDispatcher>());

        DMContainer.Register<DreamineLogPanelViewModel>(() =>
            new DreamineLogPanelViewModel(
                DMContainer.Resolve<Dreamine.Logging.Interfaces.IDreamineLogStore>(),
                DMContainer.Resolve<ILogUiDispatcher>()));

        RegisterShutdownHandler(shutdownHandle);
    }

    /// <summary>
    /// \if KO
    /// <para>테스트를 위해 정적 등록 상태를 초기화합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Resets static registration state for tests.</para>
    /// \endif
    /// </summary>
    public static void Reset()
    {
        lock (SyncRoot)
        {
            _isExitHandlerRegistered = false;
        }
    }

    /// <summary>
    /// \if KO
    /// <para>WPF 애플리케이션 종료 시 로그 파이프라인을 해제하는 처리기를 한 번 등록합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Registers once an application-exit handler that disposes the logging pipeline.</para>
    /// \endif
    /// </summary>
    /// <param name="shutdownHandle">
    /// \if KO
    /// <para>종료할 로깅 핸들입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The logging handle to shut down.</para>
    /// \endif
    /// </param>
    private static void RegisterShutdownHandler(IAsyncDisposable shutdownHandle)
    {
        var app = Application.Current;
        if (app is null)
        {
            return;
        }

        lock (SyncRoot)
        {
            if (_isExitHandlerRegistered)
            {
                return;
            }

            _isExitHandlerRegistered = true;
        }

        app.Exit += (_, _) =>
        {
            try
            {
                shutdownHandle.DisposeAsync().AsTask().GetAwaiter().GetResult();
            }
            catch
            {
                // Shutdown errors must not prevent process exit.
            }
        };
    }
}
