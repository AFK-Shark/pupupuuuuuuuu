using System;
using System.Threading;
using System.Threading.Tasks;

public static class TaskExtensions
{
    public static async Task<T> WaitAsync<T>(this Task<T> task, CancellationToken ct)
    {
        if (!ct.CanBeCanceled)
            return await task;

        var tcs = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        using (ct.Register(() => tcs.TrySetResult(true)))
        {
            Task completed = await Task.WhenAny(task, tcs.Task);
            if (completed == tcs.Task)
                throw new OperationCanceledException(ct);
        }

        return await task;
    }
}