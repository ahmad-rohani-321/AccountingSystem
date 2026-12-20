namespace AccountingSystem.Services;

[AttributeUsage(AttributeTargets.Method)]
public sealed class ExclusiveDataBackupAttribute : Attribute;

public sealed class DataBackupGate
{
    private readonly SemaphoreSlim _admission = new(1);
    private readonly object _sync = new();
    private int _activeRequests;
    private TaskCompletionSource _drained;

    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        await _admission.WaitAsync(context.RequestAborted);
        if (context.GetEndpoint()?.Metadata.GetMetadata<ExclusiveDataBackupAttribute>() != null)
        {
            try
            {
                Task wait;
                lock (_sync)
                {
                    wait = _activeRequests == 0 ? Task.CompletedTask :
                        (_drained = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously)).Task;
                }
                await wait.WaitAsync(context.RequestAborted);
                await next(context);
            }
            finally
            {
                _admission.Release();
            }
            return;
        }

        lock (_sync)
        {
            _activeRequests++;
        }
        _admission.Release();
        try
        {
            await next(context);
        }
        finally
        {
            lock (_sync)
            {
                if (--_activeRequests == 0)
                {
                    _drained?.TrySetResult();
                    _drained = null;
                }
            }
        }
    }
}
