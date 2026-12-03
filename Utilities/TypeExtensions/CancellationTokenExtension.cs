using System.Threading;
using System.Threading.Tasks;

namespace AKidsDream.Utilities.TypeExtensions;

public static class CancellationTokenExtension
{
    public static Task ToTask(this CancellationToken cancellationToken)
    {
        if (cancellationToken.IsCancellationRequested)
            return Task.FromCanceled(cancellationToken);
        
        var tcs = new TaskCompletionSource<bool>();
        cancellationToken.Register(() => tcs.TrySetCanceled(cancellationToken));
        return tcs.Task;
    }
}