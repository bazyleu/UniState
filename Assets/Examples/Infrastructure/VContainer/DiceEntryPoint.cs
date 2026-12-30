using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Examples.States;
using UniState;
using VContainer.Unity;

namespace Examples.Infrastructure.VContainer
{
    public class DiceEntryPoint : IStartable, IDisposable
    {
        private readonly IStateMachine _stateMachine;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        public DiceEntryPoint(IStateMachine stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public void Start()
        {
            _stateMachine.Execute<StartGameState>(_lifetime.Token).Forget();
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }
    }
}