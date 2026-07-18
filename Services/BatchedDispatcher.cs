using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Threading;

namespace Dreamine.Logging.Wpf.Services
{
    /// <summary>
    /// \if KO
    /// <para>빈번한 UI 갱신을 WPF UI 스레드에서 처리할 배치로 합칩니다.</para>
    /// \endif
    /// \if EN
    /// <para>Coalesces high-frequency UI updates into batches dispatched on the WPF UI thread.</para>
    /// \endif
    /// </summary>
    /// <remarks>
    /// \if KO
    /// <para>모든 스레드에서 항목을 추가할 수 있으며 한 번에 하나의 디스패처 작업만 예약하고 배치 크기를 제한합니다.</para>
    /// \endif
    /// \if EN
    /// <para>Items may be enqueued from any thread; only one dispatcher operation is scheduled and each batch is bounded.</para>
    /// \endif
    /// </remarks>
    /// <typeparam name="T">
    /// \if KO
    /// <para>전달할 항목 타입입니다.</para>
    /// \endif
    /// \if EN
    /// <para>The item type.</para>
    /// \endif
    /// </typeparam>
    public sealed class BatchedDispatcher<T>
    {
        /// <summary>
        /// \if KO
        /// <para>한 UI 스레드 배치에서 처리할 최대 항목 수입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The maximum number of items processed in one UI-thread batch.</para>
        /// \endif
        /// </summary>
        public const int MaxBatchSize = 256;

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
        /// <para>on Batch 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the on batch value.</para>
        /// \endif
        /// </summary>
        private readonly Action<IReadOnlyList<T>> _onBatch;
        /// <summary>
        /// \if KO
        /// <para>priority 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the priority value.</para>
        /// \endif
        /// </summary>
        private readonly DispatcherPriority _priority;
        /// <summary>
        /// \if KO
        /// <para>pending 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the pending value.</para>
        /// \endif
        /// </summary>
        private readonly ConcurrentQueue<T> _pending = new();
        /// <summary>
        /// \if KO
        /// <para>scheduled 값을 보관합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Stores the scheduled value.</para>
        /// \endif
        /// </summary>
        private int _scheduled;

        /// <summary>
        /// \if KO
        /// <para>디스패처, 배치 콜백 및 우선순위로 <see cref="T:Dreamine.Logging.Wpf.Services.BatchedDispatcher`1" />를 초기화합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Initializes <see cref="T:Dreamine.Logging.Wpf.Services.BatchedDispatcher`1" /> with a dispatcher, batch callback, and priority.</para>
        /// \endif
        /// </summary>
        /// <param name="dispatcher">
        /// \if KO
        /// <para>대상 WPF 디스패처입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The target WPF dispatcher.</para>
        /// \endif
        /// </param>
        /// <param name="onBatch">
        /// \if KO
        /// <para>UI 스레드에서 배치와 함께 호출할 콜백입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The callback invoked on the UI thread with a batch.</para>
        /// \endif
        /// </param>
        /// <param name="priority">
        /// \if KO
        /// <para>디스패처 우선순위입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The dispatcher priority.</para>
        /// \endif
        /// </param>
        /// <exception cref="ArgumentNullException">
        /// \if KO
        /// <para>디스패처 또는 콜백이 <see langword="null"/>인 경우 발생합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Thrown when the dispatcher or callback is <see langword="null"/>.</para>
        /// \endif
        /// </exception>
        public BatchedDispatcher(
            Dispatcher dispatcher,
            Action<IReadOnlyList<T>> onBatch,
            DispatcherPriority priority = DispatcherPriority.Background)
        {
            _dispatcher = dispatcher ?? throw new ArgumentNullException(nameof(dispatcher));
            _onBatch = onBatch ?? throw new ArgumentNullException(nameof(onBatch));
            _priority = priority;
        }

        /// <summary>
        /// \if KO
        /// <para>UI 배치 전달을 위해 항목을 큐에 추가합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Enqueues an item for batched UI delivery.</para>
        /// \endif
        /// </summary>
        /// <param name="item">
        /// \if KO
        /// <para>전달할 항목입니다.</para>
        /// \endif
        /// \if EN
        /// <para>The item to deliver.</para>
        /// \endif
        /// </param>
        public void Enqueue(T item)
        {
            _pending.Enqueue(item);
            ScheduleFlushIfNeeded();
        }

        /// <summary>
        /// \if KO
        /// <para>예약된 작업이 없으면 UI 큐 비우기 작업을 예약합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Schedules a UI flush operation when none is already pending.</para>
        /// \endif
        /// </summary>
        private void ScheduleFlushIfNeeded()
        {
            // Ensure only one DispatcherOperation is pending at any time.
            if (Interlocked.CompareExchange(ref _scheduled, 1, 0) != 0)
            {
                return;
            }

            _dispatcher.BeginInvoke(_priority, new Action(Flush));
        }

        /// <summary>
        /// \if KO
        /// <para>대기 항목을 제한 크기 배치로 꺼내 콜백에 전달하고 남은 작업을 다시 예약합니다.</para>
        /// \endif
        /// \if EN
        /// <para>Drains pending items into a bounded batch, invokes the callback, and reschedules remaining work.</para>
        /// \endif
        /// </summary>
        private void Flush()
        {
            try
            {
                var buffer = new List<T>(Math.Min(_pending.Count, MaxBatchSize));

                while (buffer.Count < MaxBatchSize && _pending.TryDequeue(out var item))
                {
                    buffer.Add(item);
                }

                if (buffer.Count > 0)
                {
                    _onBatch(buffer);
                }
            }
            finally
            {
                Volatile.Write(ref _scheduled, 0);

                // Re-arm if producers added more while we were running.
                if (!_pending.IsEmpty)
                {
                    ScheduleFlushIfNeeded();
                }
            }
        }
    }
}
