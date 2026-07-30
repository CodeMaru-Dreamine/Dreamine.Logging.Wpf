using System.Windows.Threading;
using Dreamine.Logging.Interfaces;
using Dreamine.Logging.Models;
using Dreamine.Logging.Wpf.Services;
using Dreamine.Logging.Wpf.ViewModels;
using Xunit;

namespace Dreamine.Logging.Wpf.Tests;

public sealed class LoggingWpfTests
{
    [Fact]
    public void Dispatcher_RejectsNullDependencies()
    {
        Assert.Throws<ArgumentNullException>(() => new WpfLogUiDispatcher(null!));
        Assert.Throws<ArgumentNullException>(() => new BatchedDispatcher<int>(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => new BatchedDispatcher<int>(
            Dispatcher.CurrentDispatcher,
            null!));
    }

    [Fact]
    public void WpfDispatcher_ExecutesActionsImmediatelyOnOwningThread()
    {
        var dispatcher = new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher);
        var count = 0;

        dispatcher.Invoke(() => count++);
        dispatcher.BeginInvoke(() => count++);

        Assert.Equal(2, count);
        Assert.Throws<ArgumentNullException>(() => dispatcher.Invoke(null!));
        Assert.Throws<ArgumentNullException>(() => dispatcher.BeginInvoke(null!));
    }

    [Fact]
    public void ViewModel_SeedsOnlyNewestEntriesWithinCapacity()
    {
        var store = new TestLogStore(
            Enumerable.Range(1, 5).Select(CreateEntry).ToArray());

        using var viewModel = new DreamineLogPanelViewModel(
            store,
            new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher),
            displayCapacity: 3);

        Assert.Equal(new[] { "3", "4", "5" }, viewModel.Entries.Select(entry => entry.Message));
    }

    [Fact]
    public void ViewModel_UsesDefaultCapacityForInvalidValue()
    {
        var store = new TestLogStore(
            Enumerable.Range(1, DreamineLogPanelViewModel.DefaultDisplayCapacity + 1)
                .Select(CreateEntry)
                .ToArray());

        using var viewModel = new DreamineLogPanelViewModel(
            store,
            new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher),
            displayCapacity: 0);

        Assert.Equal(DreamineLogPanelViewModel.DefaultDisplayCapacity, viewModel.Entries.Count);
        Assert.Equal("2", viewModel.Entries[0].Message);
    }

    [Fact]
    public void ViewModel_UpdatesSelectionAndDetailAfterAppend()
    {
        var store = new TestLogStore();
        using var viewModel = new DreamineLogPanelViewModel(
            store,
            new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher),
            displayCapacity: 2);
        DreamineLogEntry? appended = null;
        viewModel.EntryAppended += (_, entry) => appended = entry;

        var entry = CreateEntry(7);
        store.Add(entry);
        DrainDispatcher();

        Assert.Same(entry, viewModel.SelectedEntry);
        Assert.Same(entry, appended);
        Assert.Contains("7", viewModel.SelectedDetailText);
    }

    [Fact]
    public void ViewModel_TrimsOldEntriesAndCanDisableAutoScroll()
    {
        var original = CreateEntry(1);
        var store = new TestLogStore([original]);
        using var viewModel = new DreamineLogPanelViewModel(
            store,
            new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher),
            displayCapacity: 2)
        {
            SelectedEntry = original,
            AutoScroll = false
        };

        store.Add(CreateEntry(2));
        store.Add(CreateEntry(3));
        DrainDispatcher();

        Assert.Equal(new[] { "2", "3" }, viewModel.Entries.Select(entry => entry.Message));
        Assert.Same(original, viewModel.SelectedEntry);
    }

    [Fact]
    public void ViewModel_ClearClearsStoreDisplayAndSelection()
    {
        var entry = CreateEntry(1);
        var store = new TestLogStore([entry]);
        using var viewModel = new DreamineLogPanelViewModel(
            store,
            new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher));
        viewModel.SelectedEntry = entry;

        viewModel.Clear();
        DrainDispatcher();

        Assert.Empty(store.GetEntries());
        Assert.Empty(viewModel.Entries);
        Assert.Null(viewModel.SelectedEntry);
        Assert.Empty(viewModel.SelectedDetailText);
    }

    [Fact]
    public void ViewModel_DisposeStopsFutureUpdates()
    {
        var store = new TestLogStore();
        var viewModel = new DreamineLogPanelViewModel(
            store,
            new WpfLogUiDispatcher(Dispatcher.CurrentDispatcher));

        viewModel.Dispose();
        viewModel.Dispose();
        store.Add(CreateEntry(1));
        DrainDispatcher();

        Assert.Empty(viewModel.Entries);
    }

    private static DreamineLogEntry CreateEntry(int value) =>
        new(
            DateTimeOffset.UnixEpoch.AddSeconds(value),
            DreamineLogLevel.Info,
            "Tests",
            value.ToString(),
            null,
            value);

    private static void DrainDispatcher() =>
        Dispatcher.CurrentDispatcher.Invoke(
            static () => { },
            DispatcherPriority.ApplicationIdle);

    private sealed class TestLogStore : IDreamineLogStore
    {
        private readonly List<DreamineLogEntry> _entries;

        public TestLogStore(IEnumerable<DreamineLogEntry>? entries = null)
        {
            _entries = entries?.ToList() ?? [];
        }

        public event EventHandler<DreamineLogEntry>? LogAdded;

        public IReadOnlyList<DreamineLogEntry> GetEntries() => _entries.ToArray();

        public void Add(DreamineLogEntry entry)
        {
            _entries.Add(entry);
            LogAdded?.Invoke(this, entry);
        }

        public void Clear() => _entries.Clear();
    }
}
