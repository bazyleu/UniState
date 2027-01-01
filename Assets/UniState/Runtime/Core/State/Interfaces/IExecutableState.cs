using System.Threading;
using Cysharp.Threading.Tasks;

namespace UniState
{
    // Not IDisposable on purpose: DI containers create, keep or dispose what is IDisposable, and the lifetime of a state
    // belongs to the state machine.
    public interface IExecutableState
    {
        UniTask Initialize(CancellationToken token);
        UniTask<StateTransitionInfo> Execute(CancellationToken token);
        UniTask Exit(CancellationToken token);
        void Dispose();
    }
}