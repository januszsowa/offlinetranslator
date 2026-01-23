using System.Collections.Concurrent;

namespace OfflineTranscriptor.Core;

public sealed class JobQueue
{
    private readonly ConcurrentQueue<JobItem> _queue = new();
    private readonly HashSet<string> _knownPaths = new(StringComparer.OrdinalIgnoreCase);

    public IReadOnlyCollection<JobItem> Items => _queue.ToArray();

    public bool Enqueue(JobItem item)
    {
        if (!_knownPaths.Add(item.InputPath))
        {
            return false;
        }

        _queue.Enqueue(item);
        return true;
    }

    public bool TryDequeue(out JobItem? item)
        => _queue.TryDequeue(out item);

    public void ClearCompleted()
    {
        var remaining = _queue.Where(item => item.Status is JobStatus.Pending or JobStatus.Running).ToList();
        _queue.Clear();
        _knownPaths.Clear();
        foreach (var item in remaining)
        {
            _knownPaths.Add(item.InputPath);
            _queue.Enqueue(item);
        }
    }
}
