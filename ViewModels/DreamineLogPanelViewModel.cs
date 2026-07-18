using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Threading;
using Dreamine.Logging.Interfaces;
using Dreamine.Logging.Models;
using Dreamine.Logging.Wpf.Services;

namespace Dreamine.Logging.Wpf.ViewModels
{
    /// <summary>
    /// \if KO
    /// <para>Dreamine 로그 패널용 ViewModel을 제공합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Provides the ViewModel for the Dreamine log panel.</para>
    /// \endif
    /// </summary>
    /// <remarks>
    /// \if KO
    /// <para>표시 항목 수를 제한하고 모든 스레드의 새 로그를 UI 배치로 합쳐 디스패처 적체를 방지합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Bounds visible entries and batches logs from any thread to prevent WPF dispatcher backlog.</para>
    /// \endif
    /// </remarks>
    public sealed class DreamineLogPanelViewModel : INotifyPropertyChanged, IDisposable
    {
        /// <summary>
        /// \if KO
        /// <para><see cref="P:Dreamine.Logging.Wpf.ViewModels.DreamineLogPanelViewModel.Entries" />에 유지할 기본 최대 항목 수입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The default maximum number of entries kept in <see cref="P:Dreamine.Logging.Wpf.ViewModels.DreamineLogPanelViewModel.Entries" />.</para>
        /// \endif
        /// </summary>
        public const int DefaultDisplayCapacity = 1000;

        /// <summary>
        /// \if KO
        /// <para>log Store 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the log store value.</para>
        /// \endif
        /// </summary>
        private readonly IDreamineLogStore _logStore;
        /// <summary>
        /// \if KO
        /// <para>ui Dispatcher 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the ui dispatcher value.</para>
        /// \endif
        /// </summary>
        private readonly BatchedDispatcher<DreamineLogEntry?> _uiDispatcher;
        /// <summary>
        /// \if KO
        /// <para>display Capacity 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the display capacity value.</para>
        /// \endif
        /// </summary>
        private readonly int _displayCapacity;
        /// <summary>
        /// \if KO
        /// <para>selected Entry 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the selected entry value.</para>
        /// \endif
        /// </summary>
        private DreamineLogEntry? _selectedEntry;
        /// <summary>
        /// \if KO
        /// <para>auto Scroll 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the auto scroll value.</para>
        /// \endif
        /// </summary>
        private bool _autoScroll = true;
        /// <summary>
        /// \if KO
        /// <para>disposed 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the disposed value.</para>
        /// \endif
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// \if KO
        /// <para>속성 값이 변경될 때 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Occurs when a property value changes.</para>
        /// \endif
        /// </summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// \if KO
        /// <para>배치가 추가된 후 가장 최근 항목과 함께 UI 스레드에서 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Occurs on the UI thread with the most recent entry after a batch is appended.</para>
        /// \endif
        /// </summary>
        public event EventHandler<DreamineLogEntry>? EntryAppended;

        /// <summary>
        /// \if KO
        /// <para>로그 패널에 표시되는 로그 항목을 가져옵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets the log entries displayed by the log panel.</para>
        /// \endif
        /// </summary>
        public ObservableCollection<DreamineLogEntry> Entries { get; } = new LogEntryCollection();

        /// <summary>
        /// \if KO
        /// <para>가장 최근 항목을 자동 선택할지 여부를 가져오거나 설정합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets or sets whether the most recent entry is selected automatically.</para>
        /// \endif
        /// </summary>
        /// <remarks>
        /// \if KO
        /// <para>가장 최근 항목을 자동 선택할지 여부를 가져오거나 설정합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets or sets whether the most recent entry is selected automatically.</para>
        /// \endif
        /// </remarks>
        public bool AutoScroll
        {
            get => _autoScroll;
            set
            {
                if (_autoScroll == value)
                {
                    return;
                }

                _autoScroll = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// \if KO
        /// <para>선택된 로그 항목을 가져오거나 설정합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets or sets the selected log entry.</para>
        /// \endif
        /// </summary>
        public DreamineLogEntry? SelectedEntry
        {
            get => _selectedEntry;
            set
            {
                if (ReferenceEquals(_selectedEntry, value))
                {
                    return;
                }

                _selectedEntry = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedDetailText));
            }
        }

        /// <summary>
        /// \if KO
        /// <para>선택된 로그 항목의 상세 텍스트를 가져옵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Gets the detail text of the selected log entry.</para>
        /// \endif
        /// </summary>
        public string SelectedDetailText => SelectedEntry?.DisplayText ?? string.Empty;

        /// <summary>
        /// \if KO
        /// <para>기본 표시 용량으로 <see cref="T:Dreamine.Logging.Wpf.ViewModels.DreamineLogPanelViewModel" />을 초기화합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Initializes <see cref="T:Dreamine.Logging.Wpf.ViewModels.DreamineLogPanelViewModel" /> with the default display capacity.</para>
        /// \endif
        /// </summary>
        /// <param name="logStore">
        /// \if KO
        /// <para>로그 저장소입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The log store.</para>
        /// \endif
        /// </param>
        /// <param name="dispatcher">
        /// \if KO
        /// <para>WPF UI 디스패처 래퍼입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The WPF UI dispatcher wrapper.</para>
        /// \endif
        /// </param>
        public DreamineLogPanelViewModel(
            IDreamineLogStore logStore,
            ILogUiDispatcher dispatcher)
            : this(logStore, dispatcher, DefaultDisplayCapacity)
        {
        }

        /// <summary>
        /// \if KO
        /// <para>지정한 표시 용량으로 <see cref="T:Dreamine.Logging.Wpf.ViewModels.DreamineLogPanelViewModel" />을 초기화합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Initializes <see cref="T:Dreamine.Logging.Wpf.ViewModels.DreamineLogPanelViewModel" /> with the specified display capacity.</para>
        /// \endif
        /// </summary>
        /// <param name="logStore">
        /// \if KO
        /// <para>로그 저장소입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The log store.</para>
        /// \endif
        /// </param>
        /// <param name="dispatcher">
        /// \if KO
        /// <para>WPF UI 디스패처 래퍼입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The WPF UI dispatcher wrapper.</para>
        /// \endif
        /// </param>
        /// <param name="displayCapacity">
        /// \if KO
        /// <para>유지할 최대 표시 항목 수이며 0 이하면 기본값을 사용합니다.</para>
        /// \endif
        /// \if EN
        /// <para>The maximum displayed entry count; the default is used when non-positive.</para>
        /// \endif
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// \if KO
        /// <para>저장소 또는 디스패처가 <see langword="null"/>인 경우 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Thrown when the store or dispatcher is <see langword="null"/>.</para>
        /// \endif
        /// </exception>
        public DreamineLogPanelViewModel(
            IDreamineLogStore logStore,
            ILogUiDispatcher dispatcher,
            int displayCapacity)
        {
            _logStore = logStore ?? throw new ArgumentNullException(nameof(logStore));
            ArgumentNullException.ThrowIfNull(dispatcher);

            _displayCapacity = displayCapacity > 0 ? displayCapacity : DefaultDisplayCapacity;

            _uiDispatcher = new BatchedDispatcher<DreamineLogEntry?>(
                dispatcher.Dispatcher,
                OnEntriesBatch,
                DispatcherPriority.Background);

            // Seed with whatever the store already has, capped to display capacity.
            var existing = _logStore.GetEntries();
            var skip = Math.Max(0, existing.Count - _displayCapacity);
            for (var i = skip; i < existing.Count; i++)
            {
                Entries.Add(existing[i]);
            }

            _logStore.LogAdded += OnLogAdded;
        }

        /// <summary>
        /// \if KO
        /// <para>표시된 로그 항목과 기본 저장소를 모두 지웁니다.</para>
        /// \endif
        /// \if EN
        /// <para>Clears all displayed log entries and the underlying store.</para>
        /// \endif
        /// </summary>
        /// <remarks>
        /// \if KO
        /// <para>표시된 로그 항목과 기본 저장소를 모두 지웁니다.</para>
        /// \endif
        /// \if EN
        /// <para>Clears all displayed log entries and the underlying store.</para>
        /// \endif
        /// </remarks>
        public void Clear()
        {
            _logStore.Clear();

            // Sentinel: null indicates "clear" within the batch stream.
            _uiDispatcher.Enqueue(null);
        }

        /// <summary>
        /// \if KO
        /// <para>로그 저장소 이벤트 구독을 해제합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Releases the log-store event subscription.</para>
        /// \endif
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _logStore.LogAdded -= OnLogAdded;
        }

        /// <summary>
        /// \if KO
        /// <para>모든 스레드에서 수신한 새 로그 항목을 UI 배치 큐에 추가합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Enqueues a new log entry received on any thread for UI batching.</para>
        /// \endif
        /// </summary>
        /// <param name="sender">
        /// \if KO
        /// <para>이벤트 발생 원본입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The event source.</para>
        /// \endif
        /// </param>
        /// <param name="entry">
        /// \if KO
        /// <para>추가된 로그 항목입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The added log entry.</para>
        /// \endif
        /// </param>
        private void OnLogAdded(object? sender, DreamineLogEntry entry)
        {
            if (_disposed)
            {
                return;
            }

            // Producer side: any thread. Just enqueue.
            _uiDispatcher.Enqueue(entry);
        }

        /// <summary>
        /// \if KO
        /// <para>UI 스레드에서 로그 배치 또는 지우기 신호를 적용하고 표시 용량을 제한합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Applies a log batch or clear sentinel on the UI thread and enforces display capacity.</para>
        /// \endif
        /// </summary>
        /// <param name="batch">
        /// \if KO
        /// <para>적용할 로그 항목 및 지우기 신호 배치입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The batch of log entries and clear sentinels to apply.</para>
        /// \endif
        /// </param>
        private void OnEntriesBatch(IReadOnlyList<DreamineLogEntry?> batch)
        {
            // UI thread.
            if (_disposed)
            {
                return;
            }

            DreamineLogEntry? lastAppended = null;

            foreach (var entry in batch)
            {
                if (entry is null)
                {
                    // Clear sentinel.
                    Entries.Clear();
                    SelectedEntry = null;
                    lastAppended = null;
                    continue;
                }

                Entries.Add(entry);
                lastAppended = entry;
            }

            // Enforce display cap. Trim from the front in one reset notification.
            var overflow = Entries.Count - _displayCapacity;
            if (overflow > 0 && Entries is LogEntryCollection logEntries)
            {
                logEntries.TrimStart(overflow);
            }

            if (lastAppended is not null)
            {
                if (_autoScroll)
                {
                    SelectedEntry = lastAppended;
                }

                EntryAppended?.Invoke(this, lastAppended);
            }
        }

        /// <summary>
        /// \if KO
        /// <para>지정한 속성에 대한 변경 알림을 발생시킵니다.</para>
        /// \endif
        /// \if EN
        /// <para>Raises a change notification for the specified property.</para>
        /// \endif
        /// </summary>
        /// <param name="propertyName">
        /// \if KO
        /// <para>변경된 속성 이름입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The changed property name.</para>
        /// \endif
        /// </param>
        private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// \if KO
        /// <para>앞쪽 항목을 한 번의 재설정 알림으로 제거할 수 있는 로그 컬렉션입니다.</para>
        /// \endif
        /// \if EN
        /// <para>Represents a log collection that trims leading items with one reset notification.</para>
        /// \endif
        /// </summary>
        private sealed class LogEntryCollection : ObservableCollection<DreamineLogEntry>
        {
            /// <summary>
            /// \if KO
            /// <para>컬렉션 시작에서 지정한 수만큼 항목을 제거합니다.</para>
            /// \endif
            /// \if EN
            /// <para>Removes up to the specified number of items from the start.</para>
            /// \endif
            /// </summary>
            /// <param name="count">
            /// \if KO
            /// <para>제거할 최대 항목 수입니다.</para>
            /// \endif
            /// \if EN
            /// <para>The maximum number of items to remove.</para>
            /// \endif
            /// </param>
            public void TrimStart(int count)
            {
                if (count <= 0)
                {
                    return;
                }

                int removeCount = Math.Min(count, Items.Count);
                for (var i = 0; i < removeCount; i++)
                {
                    Items.RemoveAt(0);
                }

                OnPropertyChanged(new PropertyChangedEventArgs(nameof(Count)));
                OnPropertyChanged(new PropertyChangedEventArgs("Item[]"));
                OnCollectionChanged(new NotifyCollectionChangedEventArgs(NotifyCollectionChangedAction.Reset));
            }
        }
    }
}
