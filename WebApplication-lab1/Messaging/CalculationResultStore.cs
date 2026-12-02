using System.Collections.Concurrent;

namespace WebApplication_lab1.Messaging
{
    /// <summary>
    /// Хранит ожидающие HTTP-запросы по GUID, пока консьюмер не вернёт результат.
    /// Работает в пределах одного процесса.
    /// </summary>
    public class CalculationResultStore
    {
        private readonly ConcurrentDictionary<Guid, TaskCompletionSource<CalculationResult>> _pending = new();

        public Task<CalculationResult> Register(Guid id)
        {
            var tcs = new TaskCompletionSource<CalculationResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            _pending[id] = tcs;
            return tcs.Task;
        }

        public void Complete(CalculationResult result)
        {
            if (_pending.TryRemove(result.Id, out var tcs))
            {
                tcs.TrySetResult(result);
            }
        }

        public void Remove(Guid id)
        {
            if (_pending.TryRemove(id, out var tcs))
            {
                tcs.TrySetCanceled();
            }
        }
    }
}
