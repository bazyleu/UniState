using System;
using System.Runtime.ExceptionServices;
using System.Threading;
using Cysharp.Threading.Tasks;

namespace UniState
{
    public class StateMachine : IStateMachine
    {
        private readonly StateMachineTracker _tracker = StateMachineTracker.Create();

        private LimitedStack<StateTransitionInfo> _history;
        private StateTransitionFactory _transitionFactory;

        public bool IsExecuting => _isExecuting;
        protected virtual int MaxHistorySize => 15;

        private bool _isExecuting = false;

        public virtual void SetResolver(ITypeResolver resolver)
        {
            if (_transitionFactory == null)
            {
                _transitionFactory = new StateTransitionFactory(resolver);
            }
            else
            {
                // The states of a run and the transitions in its history hold the transition factory,
                // so it is kept and only gets the new resolver.
                _transitionFactory.Resolver = resolver;
            }
        }

        public virtual async UniTask Execute<TState>(CancellationToken token) where TState : class, IState<EmptyPayload>
        {
            ThrowIfResolverNotSet();

            await ExecuteInternal(_transitionFactory.CreateStateTransition<TState>(), token);
        }

        public virtual async UniTask Execute<TState, TPayload>(TPayload payload, CancellationToken token)
            where TState : class, IState<TPayload>
        {
            ThrowIfResolverNotSet();

            await ExecuteInternal(_transitionFactory.CreateStateTransition<TState, TPayload>(payload), token);
        }

        protected virtual void HandleError(StateMachineErrorData errorData)
        {
            UnityEngine.Debug.LogException(errorData.Exception);
        }

        protected virtual StateTransitionInfo BuildRecoveryTransition(IStateTransitionFactory transitionFactory) =>
            transitionFactory.CreateBackTransition();

        protected virtual void HandleStateChanged(StateMachineStateChangedData changeData)
        {
        }

        private void ThrowIfResolverNotSet()
        {
            if (_transitionFactory == null)
            {
                throw new InvalidOperationException(
                    "Resolver is not set. Call SetResolver() before Execute() or register the state machine via a DI integration.");
            }
        }

        private void Initialize()
        {
            if (_history == null || _history.MaxSize != MaxHistorySize)
            {
                _history = new LimitedStack<StateTransitionInfo>(MaxHistorySize);
            }
            else
            {
                _history.Clear();
            }

            _isExecuting = true;
        }

        private async UniTask ExecuteInternal(StateTransitionInfo initialTransition, CancellationToken token)
        {
            if (_isExecuting)
            {
                throw new AlreadyExecutingException();
            }

            Initialize();

            var activeStateMetadata = new StateWithMetadata();
            var nextStateMetadata = new StateWithMetadata();
            StateTransitionInfo transitionInfo = null;

            try
            {
                // The tracker lists a run by its state, so it gets the state even if the run is canceled already.
                _tracker?.BeginStateCreation(initialTransition);

                // A canceled run creates no states: the container that would create them may be disposed already.
                token.ThrowIfCancellationRequested();

                activeStateMetadata.BuildState(initialTransition, initialTransition.StateBehaviourData);
                _tracker?.EndStateCreation();

                await InitializeSafe(activeStateMetadata.State, token);

                _tracker?.EnterExecute(_history.Peek());
                ProcessStateChanged(new StateMachineStateChangedData(
                    null,
                    activeStateMetadata.TransitionInfo.Creator?.StateType,
                    null,
                    activeStateMetadata.TransitionInfo,
                    initialTransition,
                    StateMachineStateChangeType.Started));

                transitionInfo = await ExecuteSafe(activeStateMetadata.State, token);

                ProcessTransitionInfo(transitionInfo, activeStateMetadata, nextStateMetadata, token);

                while (!nextStateMetadata.IsEmpty && !token.IsCancellationRequested)
                {
                    var previousTransition = activeStateMetadata.TransitionInfo;

                    if (nextStateMetadata.BehaviourData.InitializeOnStateTransition)
                    {
                        await InitializeSafe(nextStateMetadata.State, token);
                        await ExitAndDisposeSafe(activeStateMetadata, token);
                    }
                    else
                    {
                        await ExitAndDisposeSafe(activeStateMetadata, token);
                        await InitializeSafe(nextStateMetadata.State, token);
                    }

                    activeStateMetadata.CopyData(nextStateMetadata);
                    nextStateMetadata.Clear();

                    _tracker?.EnterExecute(_history.Peek());
                    ProcessStateChanged(new StateMachineStateChangedData(
                        previousTransition.Creator?.StateType,
                        activeStateMetadata.TransitionInfo.Creator?.StateType,
                        previousTransition,
                        activeStateMetadata.TransitionInfo,
                        transitionInfo,
                        StateMachineStateChangeType.Changed));

                    transitionInfo = await ExecuteSafe(activeStateMetadata.State, token);

                    ProcessTransitionInfo(transitionInfo, activeStateMetadata, nextStateMetadata, token);
                }

                var exitedTransition = activeStateMetadata.TransitionInfo;

                await ExitAndDisposeSafe(activeStateMetadata, token);

                ProcessStateChanged(new StateMachineStateChangedData(
                    exitedTransition.Creator?.StateType,
                    null,
                    exitedTransition,
                    null,
                    transitionInfo,
                    StateMachineStateChangeType.Exited));
                activeStateMetadata.Clear();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                _tracker?.RecordCancellation();
                NotifyCanceled(activeStateMetadata, transitionInfo);

                throw;
            }
            catch (HandlerFailedException e)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
            catch (Exception e)
            {
                try
                {
                    ProcessError(new StateMachineErrorData(e, StateMachineErrorType.StateMachineFail));
                }
                catch (HandlerFailedException handlerException)
                {
                    ExceptionDispatchInfo.Capture(handlerException.InnerException).Throw();
                }
            }
            finally
            {
                Exception disposeException = null;

                try
                {
                    DisposeSafe(nextStateMetadata);
                }
                catch (HandlerFailedException e)
                {
                    disposeException ??= e.InnerException;
                }
                catch (Exception e)
                {
                    disposeException ??= e;
                }

                nextStateMetadata.Clear();

                try
                {
                    DisposeSafe(activeStateMetadata);
                }
                catch (HandlerFailedException e)
                {
                    disposeException ??= e.InnerException;
                }
                catch (Exception e)
                {
                    disposeException ??= e;
                }

                activeStateMetadata.Clear();

                // The transitions hold the payloads of their states, and the state machine can outlive the run.
                _history.Clear();

                _isExecuting = false;
                _tracker?.HandleFinished();

                if (disposeException != null)
                {
                    ExceptionDispatchInfo.Capture(disposeException).Throw();
                }
            }
        }

        private void ProcessTransitionInfo(StateTransitionInfo nextTransition,
            StateWithMetadata activeState,
            StateWithMetadata nextState,
            CancellationToken token)
        {
            nextState.Clear();

            // A state can return a transition although the run is canceled. Such a transition is not followed.
            token.ThrowIfCancellationRequested();

            if (nextTransition.Transition == TransitionType.Exit)
            {
                _tracker?.RecordExit();
                return;
            }

            var transitionToState = nextTransition.Transition == TransitionType.State;

            var item = transitionToState ? nextTransition : GetInfoFromHistory(nextTransition);

            // The behaviour of the created state decides: its transition has the behaviour of the type it asked for,
            // which can be an interface or an abstract class without StateBehaviourAttribute.
            if (transitionToState && activeState.BehaviourData?.ProhibitReturnToState != true)
            {
                _history.Push(activeState.TransitionInfo);
            }

            if (item != null)
            {
                _tracker?.BeginStateCreation(item);
                nextState.BuildState(item, item.StateBehaviourData);
                _tracker?.EndStateCreation();
            }
            else
            {
                _tracker?.RecordExit();
            }
        }

        private StateTransitionInfo GetInfoFromHistory(StateTransitionInfo nextTransition)
        {
            if (nextTransition.GoBackToType == null)
            {
                return _history.Pop();
            }

            while (_history.Count() > 0)
            {
                var info = _history.Pop();
                if (nextTransition.GoBackToType == info.Creator?.StateType)
                {
                    return info;
                }
            }

            return null;
        }

        private async UniTask<StateTransitionInfo> ExecuteSafe(IExecutableState state, CancellationToken token)
        {
            try
            {
                token.ThrowIfCancellationRequested();

                var transition = await state.Execute(token);

                if (transition == null)
                {
                    throw new InvalidOperationException(
                        $"{state.GetType().Name}.Execute() returned null instead of a transition. " +
                        "Return a transition created by the Transition property, such as Transition.GoToExit().");
                }

                return transition;
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                ProcessError(new StateMachineErrorData(e, StateMachineErrorType.StateExecuting, state));
            }

            return BuildRecoveryTransition(_transitionFactory);
        }

        private async UniTask InitializeSafe(IExecutableState state, CancellationToken token)
        {
            try
            {
                token.ThrowIfCancellationRequested();
                _tracker?.EnterPhase(nameof(state.Initialize));

                await state.Initialize(token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                ProcessError(new StateMachineErrorData(e, StateMachineErrorType.StateInitializing, state));
            }
        }

        private async UniTask ExitAndDisposeSafe(StateWithMetadata metadata, CancellationToken token)
        {
            var state = metadata.State;

            try
            {
                token.ThrowIfCancellationRequested();
                _tracker?.EnterPhase(nameof(state.Exit));

                await state.Exit(token);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception e)
            {
                ProcessError(new StateMachineErrorData(e, StateMachineErrorType.StateExiting, state));
            }
            finally
            {
                DisposeSafe(metadata);
            }
        }

        private void DisposeSafe(StateWithMetadata metadata)
        {
            var state = metadata.State;

            try
            {
                metadata.Dispose();
            }
            catch (Exception e)
            {
                ProcessError(new StateMachineErrorData(e, StateMachineErrorType.StateDisposing, state));
            }
        }

        private void NotifyCanceled(StateWithMetadata activeStateMetadata, StateTransitionInfo requestedTransition)
        {
            try
            {
                ProcessStateChanged(new StateMachineStateChangedData(
                    activeStateMetadata.TransitionInfo?.Creator?.StateType,
                    null,
                    activeStateMetadata.TransitionInfo,
                    null,
                    requestedTransition,
                    StateMachineStateChangeType.Canceled));
            }
            catch (Exception e)
            {
                try
                {
                    ProcessError(new StateMachineErrorData(e, StateMachineErrorType.StateMachineFail));
                }
                catch (Exception)
                {
                    // Cancellation must propagate even if user callbacks throw here.
                }
            }
        }

        private void ProcessError(StateMachineErrorData errorData)
        {
            _tracker?.RecordError(errorData);

            try
            {
                HandleError(errorData);
            }
            catch (Exception e)
            {
                throw new HandlerFailedException(e);
            }
        }

        private void ProcessStateChanged(StateMachineStateChangedData changeData) => HandleStateChanged(changeData);

        private sealed class HandlerFailedException : Exception
        {
            public HandlerFailedException(Exception innerException)
                : base(innerException.Message, innerException)
            {
            }
        }
    }
}
