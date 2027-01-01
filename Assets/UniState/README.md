# UniState

[![Last Releases](https://img.shields.io/github/v/release/bazyleu/UniState.svg)](https://github.com/bazyleu/UniState/releases)
[![Last Release Date](https://img.shields.io/github/release-date/bazyleu/UniState)](https://github.com/bazyleu/UniState/releases)
[![All Tests](https://github.com/bazyleu/UniState/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/bazyleu/UniState/actions)
[![Last Commit](https://img.shields.io/github/last-commit/bazyleu/UniState)](https://github.com/bazyleu/UniState/branches)
[![License](https://img.shields.io/github/license/bazyleu/UniState)](https://github.com/bazyleu/UniState/blob/main/LICENSE)

UniState is a modern, high-performance, scalable state machine package for Unity. It can serve as a core architectural
pattern or be used to address specific tasks.

```csharp
public class LoadingState : StateBase
{
    private readonly ISaveService _saves;

    public LoadingState(ISaveService saves)
    {
        _saves = saves;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        var save = await _saves.LoadAsync(token);

        return save.TutorialDone
            ? Transition.GoTo<MainMenuState>()
            : Transition.GoTo<TutorialState>();
    }
}
```

Every step of a game is a class like this one. Its dependencies come through the constructor, its work is in
`Execute()`, and its `return` says where the game goes next.

UniState keeps pace with the way games are made today: by people and AI coding agents working on the same code base.
The flow of a game becomes plain C# - one class for each state, typed transitions, explicit registrations - that an
agent can read, extend and check on its own.

## Why UniState in the Age of AI

**The larger the project, the more a coding agent saves with UniState compared to architectures that do not isolate
game state. On medium and large projects the gain can exceed 2x in both tokens and time.**

When an agent writes most of the code, the architecture matters more, not less. It decides how much the agent has to
read, how many attempts it needs and how long it looks for a bug. If game state is spread over `MonoBehaviour`s,
singletons, global flags and events, a change in one place can affect any other, and the agent has to check them all.
UniState isolates it: every state of the game is a class with its own dependencies and its own lifetime.

In side-by-side trials, the advantage of UniState in tokens, speed and quality of the solution grew with the size of
the project. Each trial took an existing Unity project that was not built on UniState and a copy of it ported to
UniState, and different coding agents added the same features to both under the supervision of a person. The larger
projects were put together from several smaller ones.

There are four reasons for the advantage:

* **The architecture is already worked out.** The [Architecture Guide](#architecture-guide) has the structure, the
  rules and the recipes for the flow of a whole game. An agent that has read this README knows how to build it from
  the very first state. The README is a file of the package, so the agent has it next to the code, in the version
  that is installed.
* **Less searching.** A transition is a `return` in a state class. Where game state is not isolated, the links are
  scattered over scenes, prefabs, managers and events, and the larger the project, the longer it takes to find them.
* **Fewer attempts.** A payload of the wrong type does not compile. Whatever a state adds to its `Disposables`, such
  as a subscription or a view, is released when the state ends.
* **Shorter debugging.** [`UniStateDebug.Dump()`](#debugging-state-machines) shows the error, the state and the way to
  it at once, without new logs and restarts. This is where the gain is the largest.

On a small project an agent may gain little, although the code is easier for people to follow from the first day.
Starting with medium-sized projects, the cost of a new feature stays flat: the change is isolated, so it is just as
easy to write and to debug, no matter how large the game has become. Without that isolation the cost keeps growing,
and so does the gap.

See [AI-Assisted Development](#ai-assisted-development) for the details and for the setup of your agent.

## Key Features

* **Performance**: optimized for minimal runtime allocations, see [performance](#performance) section for details.
* **AI-friendly**: made for [AI-assisted development](#ai-assisted-development). A feature is a small, local change
  with a fixed shape: a state class, a registration, a transition.
* **Debuggable as text**: [`UniStateDebug.Dump()`](#debugging-state-machines) describes every running state machine in
  a few lines of text. A developer or an agent sees what the game is doing right now, without a screenshot or a
  breakpoint.
* **Modularity**: designed to define [states](#state), [substates](#substate), and [state machines](#state-machine) in an
  isolated way. States can be easily replaced or removed without hidden effects even in big projects.
* **Scalability**: memory allocations happen only on demand, [performance](#performance) does not degrade with the number of
  states and state machines.
* **Asynchronous**: modern asynchronous API with async-await and [UniTask](https://github.com/Cysharp/UniTask)
* **Reliability**: allows you to define [global error handling](#state-machine-error-handling) at the state machine level,
  and guarantees that all resources will be [disposed](#disposables).
* **Simplicity**: if you use [state base](#state-creating) you have to implement only one method for fast start.
* **Flexibility**: everything in framework core is an abstraction. Can be replaced with your own implementation,
  see [state creating](#state-creating) and [creating a state machine](#creating-a-state-machine) sections for details.
* **Testability**: UniState is designed to be testable. All abstractions use interfaces that can be easily mocked with
  [NSubstitute](https://nsubstitute.github.io/) or any other framework. States can be run separately for testing
  purposes.
* **DI friendly**: has [integration](#integrations) with most popular DI containers
* **Continuous Testing**: fully covered by tests. All tests run [automatically](https://github.com/bazyleu/UniState/actions) to verify each change.

## Where UniState Fits

UniState owns the flow of an application: screens, popups, game phases, tutorials, loading and purchase sequences, and
anything else that is a series of steps with waiting in between. Logic that changes its state every frame for many
objects, such as the AI of units, is a different problem. A plain `enum` or a lightweight state machine inside one
gameplay state is the simpler tool there, and UniState owns the phases around it.

## Table of Contents

[Getting Started](#getting-started) · [Installation](#installation) · [Tutorials](#tutorials) ·
[AI-Assisted Development](#ai-assisted-development) · [Architecture Guide](#architecture-guide) ·
[API Details and Usage](#api-details-and-usage) · [Integrations](#integrations)

<details>
<summary>All sections</summary>

<!-- TOC start (generated with https://github.com/derlin/bitdowntoc) -->

- [Getting Started](#getting-started)
- [Installation](#installation)
    * [Requirements](#requirements)
    * [Option 1: Add package from git URL](#option-1-add-package-from-git-url)
    * [Option 2: Add via manifest.json](#option-2-add-via-manifestjson)
- [Tutorials](#tutorials)
    * [Simple Dice Game](#simple-dice-game)
        + [Overview](#overview)
        + [Step 1: Create the states](#step-1-create-the-states)
        + [Step 2: Create entry point](#step-2-create-entry-point)
        + [Step 3: Configure VContainer](#step-3-configure-vcontainer)
        + [Step 4: Set up the scene](#step-4-set-up-the-scene)
- [Performance](#performance)
- [AI-Assisted Development](#ai-assisted-development)
    * [Why It Works for Agents](#why-it-works-for-agents)
    * [Compared to a MonoBehaviour-Centric Project](#compared-to-a-monobehaviour-centric-project)
    * [Set Up Your Agent](#set-up-your-agent)
    * [The Working Loop](#the-working-loop)
- [Framework Philosophy](#framework-philosophy)
    * [Dependency Injection](#dependency-injection)
    * [What is a State?](#what-is-a-state)
    * [Views and View Loaders](#views-and-view-loaders)
- [Architecture Guide](#architecture-guide)
    * [What UniState Gives You](#what-unistate-gives-you)
    * [What Is Up to You](#what-is-up-to-you)
    * [The Flow of the Sample](#the-flow-of-the-sample)
    * [State Roles](#state-roles)
    * [What Goes Where in a State](#what-goes-where-in-a-state)
    * [Registration](#registration)
    * [Entry Point and the Application Token](#entry-point-and-the-application-token)
    * [Root States](#root-states)
    * [Switching Screens](#switching-screens)
    * [Distribution State](#distribution-state)
    * [Idle State](#idle-state)
    * [Popups](#popups)
    * [Payloads](#payloads)
    * [Gameplay State](#gameplay-state)
    * [Nested Flows and Results](#nested-flows-and-results)
    * [Errors and Recovery](#errors-and-recovery)
    * [Composite States for Independent Features](#composite-states-for-independent-features)
    * [Choosing a Transition](#choosing-a-transition)
    * [Rules](#rules)
    * [Recipes](#recipes)
    * [Common Mistakes](#common-mistakes)
    * [Variations](#variations)
    * [Testing a Flow](#testing-a-flow)
- [API Details and Usage](#api-details-and-usage)
    * [State](#state)
        + [State Creating](#state-creating)
        + [State Lifecycle](#state-lifecycle)
        + [State Transitions](#state-transitions)
        + [Disposables](#disposables)
        + [State Behavior Attribute](#state-behavior-attribute)
    * [State Machine](#state-machine)
        + [Creating a State Machine](#creating-a-state-machine)
        + [Running a State Machine](#running-a-state-machine)
        + [Launching Nested State Machines](#launching-nested-state-machines)
        + [State Machine History](#state-machine-history)
        + [State Machine State Change Hook](#state-machine-state-change-hook)
        + [State Machine Error Handling](#state-machine-error-handling)
            - [General Error-Handling Principles](#general-error-handling-principles)
            - [Cancellation Behavior](#cancellation-behavior)
            - [State Machine Specific Exceptions](#state-machine-specific-exceptions)
        + [Debugging State Machines](#debugging-state-machines)
        + [Built-in Support for DI Scopes](#built-in-support-for-di-scopes)
        + [Custom Type Resolvers](#custom-type-resolvers)
        + [Working Without a DI Framework](#working-without-a-di-framework)
    * [Composite State](#composite-state)
        + [Creating a Composite State](#creating-a-composite-state)
        + [SubState](#substate)
        + [Default Composite State](#default-composite-state)
- [Changelog](#changelog)
- [Upgrade Guide](#upgrade-guide)
    * [Upgrading from Versions <= 1.12.1](#upgrading-from-versions--1121)
    * [Upgrading from Versions < 1.12.0](#upgrading-from-versions--1120)
    * [Upgrading from Versions < 1.5.0](#upgrading-from-versions--150)
- [Integrations](#integrations)
    * [VContainer](#vcontainer)
        + [VContainer Preparation](#vcontainer-preparation)
        + [VContainer Usage](#vcontainer-usage)
        + [VContainer Registering](#vcontainer-registering)
    * [Zenject (Extenject)](#zenject-extenject)
        + [Zenject Preparation](#zenject-preparation)
        + [Zenject Usage](#zenject-usage)
        + [Zenject Registering](#zenject-registering)
    * [Reflex](#reflex)
        + [Reflex Preparation](#reflex-preparation)
        + [Reflex Usage](#reflex-usage)
        + [Reflex Registering](#reflex-registering)
- [License](#license)

<!-- TOC end -->

</details>

## Getting Started

**Step 1:** 
Install UniState by adding the following URL to Unity Package Manager:  
`https://github.com/bazyleu/UniState.git?path=Assets/UniState`.  
Details on installation are available [here](#installation).

**Step 2:** Create a state by defining a class that inherits from `StateBase` or `StateBase<T>`. Example transition logic:
```csharp
public class MainMenuState : StateBase
{
    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // Replace the delay with your state logic, such as waiting for a click on the Play button
        await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token);

        return Transition.GoTo<GameplayState>();
    }
}

public class GameplayState : StateBase
{
    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // Replace the delay with your state logic
        await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token);

        return Transition.GoBack();
    }
}
```
These two states lead to each other. Keep an `await` in such a loop: if every state in it returns at once, the state
machine never leaves the frame, and the Editor freezes.

Detailed information about creating states is
available [here](#state-creating).

**Step 3:** Configure Dependency Injection (DI) by registering the state machine and states in the DI container. 
```csharp
builder.RegisterStateMachine<IStateMachine, StateMachine>();
builder.RegisterState<MainMenuState>();
builder.RegisterState<GameplayState>();
```
Additional information on DI configuration is available [here](#integrations).

**Step 4:** Create and run the state machine by specifying the initial state.
```csharp
    public class Game
    {
        // Note that you must resolve the interface but not the implementation
        private readonly IStateMachine _stateMachine;

        public Game(IStateMachine stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public void Start()
        {
            // The token is canceled when the application quits
            _stateMachine.Execute<MainMenuState>(Application.exitCancellationToken).Forget();
        }
    }
```
More details on running the state machine can be found [here](#running-a-state-machine), and on the token that the
flow is started with in [Entry Point and the Application Token](#entry-point-and-the-application-token).

That's it! Your first UniState project is set up. You can find a more detailed walkthrough in the
[tutorials](#tutorials) section, and the structure of a complete game in the
[Architecture Guide](#architecture-guide).

## Installation

### Requirements

* Requires Unity version 2022.3 or higher.
* Requires UniTask package installed. Guide regarding UniTask installation can be found
  on [Cysharp/UniTask README](https://github.com/Cysharp/UniTask/blob/master/README.md#upm-package).

### Option 1: Add package from git URL

You can add `https://github.com/bazyleu/UniState.git?path=Assets/UniState` to Package Manager.

It is a good practice to specify target version, UniState uses the `*.*.*` release tag so you can specify a version
like `#1.13.0`. For example `https://github.com/bazyleu/UniState.git?path=Assets/UniState#1.13.0`.
You can find latest version number [here](https://github.com/bazyleu/UniState/releases).

![image](https://github.com/user-attachments/assets/120e6750-1f33-44f7-99c8-a3e7fa166d21)
![image](https://github.com/user-attachments/assets/3fed7201-b748-4261-b4f8-7bdffdac072d)

### Option 2: Add via manifest.json

You can add `"com.bazyleu.unistate": "https://github.com/bazyleu/UniState.git?path=Assets/UniState"` (or with version
tag `https://github.com/bazyleu/UniState.git?path=Assets/UniState#1.13.0`) to `Packages/manifest.json`.

## Tutorials

### Simple Dice Game

#### Overview

In this hands‑on tutorial you will create a tiny, self‑playing **dice game** that demonstrates the simple UniState
workflow - from defining states to wiring everything together with **VContainer**.

> **Goal**\
> Roll a six‑sided die until the value is 5 or 6.\
>`StartGameState` → `RollDiceState`\
>5,6 → `WinState` → Exit\
>1,2,3,4 → `LostState` → `RollDiceState`

You can find code [here](https://github.com/bazyleu/UniState/tree/main/Assets/Examples).

#### Step 1: Create the states

Each state inherits from **`StateBase`** and returns a transition that drives the flow.

```csharp
    internal class StartGameState : StateBase
    {
        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            Debug.Log("Welcome to the game! Your game will be loaded in 2 seconds!");
            await UniTask.Delay(TimeSpan.FromSeconds(2), cancellationToken: token);

            return Transition.GoTo<RollDiceState>();
        }
    }
```
```csharp
    public class RollDiceState : StateBase
    {
        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            Debug.Log("Need to roll 5+. Rolling the dice...");
            await UniTask.Delay(TimeSpan.FromSeconds(2), cancellationToken: token);

            var dice = UnityEngine.Random.Range(1, 7);
            Debug.Log($"Dice is {dice}");

            if (dice > 4)
                return Transition.GoTo<WinState>();

            return Transition.GoTo<LostState>();
        }
    }
```
```csharp
    public class LostState : StateBase
    {
        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            Debug.Log("You lost. You will have another chance in...");

            Debug.Log("3 seconds");
            await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token);

            Debug.Log("2 seconds");
            await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token);

            Debug.Log("1 second");
            await UniTask.Delay(TimeSpan.FromSeconds(1), cancellationToken: token);

            return Transition.GoBack();
        }
    }
```
```csharp
    public class WinState : StateBase
    {
        public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            Debug.Log("Congratulations! You won this game!");

            return UniTask.FromResult(Transition.GoToExit());
        }
    }
```

#### Step 2: Create entry point

DiceEntryPoint runs on scene start, resolves the state machine, and runs StartGameState. VContainer disposes the entry
point together with the scope, and that cancels the token of the game.

```csharp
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
```

#### Step 3: Configure VContainer

DiceScope is a LifetimeScope that registers the state machine and all states.
The helper extensions RegisterStateMachine and RegisterState are used for registering.
Note that for a state machine you must register an interface (or abstract class) and an implementation, and resolve the
interface, not the implementation.

```csharp
    public class DiceScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<DiceEntryPoint>();

            builder.RegisterStateMachine<IStateMachine, StateMachine>();

            builder.RegisterState<StartGameState>();
            builder.RegisterState<RollDiceState>();
            builder.RegisterState<LostState>();
            builder.RegisterState<WinState>();
        }
    }
```

#### Step 4: Set up the scene

Create a new Unity scene (e.g., DiceGameScene).
Add an empty GameObject and attach the DiceScope component.
Press Play - all interaction happens in the Console:

```csharp
Welcome to the game! Your game will be loaded in 2 seconds!
Need to roll 5+. Rolling the dice...
Dice is 2
You lost. You will have another chance in...
3 seconds
2 seconds
1 second
Need to roll 5+. Rolling the dice...
Dice is 6
Congratulations! You won this game!
```

## Performance

UniState is the fastest and most efficient asynchronous state machine available for Unity. When compared to state
machine implementations based on MonoBehaviour, UniState delivers a performance boost of over 5000x in execution speed
and up to a 10x reduction in allocations.

For typical scenarios involving small to medium state chains - the most common use case - UniState can reduce memory
allocations by a factor ranging between 2x and 10x. In cases where state chains exceed 200 states, the benefits in
memory allocation become less pronounced, but execution speed remains consistent with a 5000x+ boost.

Measurements for Windows PC (with IL2CPP scripting backend):
```
Benchmark Mono 10 states: 516.4 ms, 120.83 KB
Benchmark Mono 50 states: 2520.9 ms, 150.44 KB
Benchmark Mono 200 states: 10033.6 ms, 283.83 KB

Benchmark UniState 10 states: 0.1 ms, 13.11 KB
Benchmark UniState 50 states: 0.2 ms, 68.81 KB
Benchmark UniState 200 states: 0.7 ms, 273.20 KB

Benchmark UniState with history 10 states: 0.1 ms, 14.34 KB
Benchmark UniState with history 50 states: 0.2 ms, 69.58 KB
Benchmark UniState with history 200 states: 0.7 ms, 276.95 KB
```

## AI-Assisted Development

UniState is not only fast at runtime. It also keeps a project fast to change, and that matters most when a large part
of the code is written by AI coding agents such as Claude Code, Codex or Cursor.

### Why It Works for Agents

An agent does good work when it is obvious where a change belongs, when the change stays local, and when the result
can be checked without a person looking at the screen. A flow that is built on UniState gives it all three.

* **The flow is in the code, not in the scene.** Every step of the game is a state class, and every way out of it is a
  `return Transition...` at the end of `Execute()`. One method answers the question "what happens after the shop
  closes?", and a text search for `ShopPopupState` finds every place that opens the shop.
* **A feature has a fixed shape.** A new popup is a state class, a view, their registration and a transition. The
  agent repeats the shape of the state next to it and does not touch the rest of the game.
* **Several agents can work on one screen.** Each independent feature is a substate in a folder of its own, so agents
  and teams do not edit the same files, see
  [Composite States for Independent Features](#composite-states-for-independent-features).
* **Lifetime is explicit.** Whatever a state loads or subscribes to goes into its `Disposables`, and the state machine
  releases it when the state ends, after a transition, an error or a cancellation alike.
* **Mistakes are reported in one place.** A state that is not registered, a transition that is `null`, an exception in
  a state: each one arrives in a single method, `HandleError()`, with the kind of error and the state it happened in.
  For a state that could not be created, the snapshot names the transition that failed.
* **The running game can be read as text.** [`UniStateDebug.Dump()`](#debugging-state-machines) lists the running
  state machines, their current states and the latest transitions and errors. An agent reads it instead of asking for
  a screenshot.
* **A flow runs without a scene.** States can depend on interfaces only, and then a test with fake views plays a whole
  session in less than a second, see [Testing a Flow](#testing-a-flow).
* **The documentation is next to the code.** This README is a file of the package. The agent reads the guide of the
  installed version from the project folder, one section at a time and without a network.

### Compared to a MonoBehaviour-Centric Project

|  | Flow in `MonoBehaviour`s | Flow on UniState |
|--|--------------------------|------------------|
| Where the flow is | In components, scene references, `UnityEvent`s and callbacks between them | In state classes, where every transition is a `return` |
| What has to be read to change one screen | The scene, the prefabs and every script that may react | The state of that screen and the interface of its view |
| Lifetime of objects and subscriptions | `OnDestroy()` and `OnDisable()` of every component | `Disposables` of the state, released by the state machine |
| An exception | Ends one callback, and the rest of the game goes on in an unknown condition | Is reported together with its state. After a failed `Execute()` the state is disposed and the flow goes on with a recovery transition that the project defines |
| "What is the game doing right now?" | A screenshot, the hierarchy, breakpoints | `UniStateDebug.Dump()`, as text |
| Checking a change | Play Mode and a person | A test with fake views, or a bot that presses the real buttons and reads the snapshot |

### Set Up Your Agent

1. Install UniState with UniTask and a DI container. The [Architecture Guide](#architecture-guide) uses VContainer.
   Zenject and Reflex are [supported](#integrations) in the same way.
2. Tell the agent where the rules are. Add this block to the instruction file of your project, such as `AGENTS.md`,
   `CLAUDE.md` or the rules file of your editor:

   ```markdown
   ## Game flow

   The flow of the game is built on UniState. The rules below hold for every change. The rest is in the Architecture
   Guide of the UniState README: "Recipes" has the steps of a common change, such as a new popup, a new step or a
   new screen, and "Common Mistakes" says what a failure means. Read the whole guide before you design a new flow.

   - In this project the README is `Library/PackageCache/com.bazyleu.unistate@<hash>/README.md` (list
     `Library/PackageCache` to see the folder name), or `Packages/com.bazyleu.unistate/README.md` if the package is
     embedded. It describes the installed version. Search it for a heading, such as `### Recipes`, and read that
     section.
   - If the installed version has no README, read https://github.com/bazyleu/UniState#architecture-guide

   The guide is about the flow. Its views, services and helper classes are examples: use the ones of this project.

   - The flow is in the code, and there is no separate map of it to keep. A state returns its transition as
     `Transition.GoTo<TState>()`, `GoBack()`, `GoBackTo<TState>()` or `GoToExit()`, and a nested flow starts with
     `Execute<TState>()` of a state machine. Search for `Transition.` to see where a state leads.
   - A state is one class derived from `StateBase` or `StateBase<TPayload>`. It has one job in the flow, such as a
     popup, a step or a decision, and returns a transition.
   - A state gets everything through its constructor and does its work in `Execute()`. What it acquires, such as a view
     or a subscription, goes into `Disposables` at once. The token of `Execute()` goes to everything that is awaited.
   - Register every new state and state machine in the DI container, where the others are registered. Without it
     the code compiles, and the flow fails when it reaches the state.
   - A flow can have a distribution state, its router: a state that shows nothing, reads saved facts and names the
     next state. A popup that may have changed what the router decides ends with `Transition.GoTo<...>()` to the
     router and is marked with `ProhibitReturnToState`, so that going back does not open it again. A state that the
     router opens because of a condition clears that condition first.
   - A step of a sequence names the next state. A nested flow ends with `Transition.GoToExit()`. Any other popup
     just closes with `Transition.GoBack()`.
   - Every loop in the flow contains a state that awaits something.
   - Do not catch exceptions to keep a state running. The state machine reports them.
   - To see what the running game is doing, evaluate `UniState.UniStateDebug.Dump()`.

   How this project does what UniState leaves open:

   - A view is an interface that a `MonoBehaviour` implements. A state gets it from an `IViewLoader<TView>` and puts
     the loader into `Disposables` before `LoadAsync()`. It never searches the scene and never keeps a `GameObject`.
   - Game rules and saved data belong to services.
   ```

   The last two rules are only an example. Replace them with the way your project shows views and keeps its data.

   The README is a file of the package, so the copy in the project is the documentation of the installed version, and
   the agent reads it without a network. Versions up to 1.12.1 do not have the file, and the agent uses the link.
3. Give the agent a way to evaluate `UniState.UniStateDebug.Dump()` in the running game: a command line tool or an MCP
   server for the Unity Editor, a menu item, a debug console. The call returns plain text and has no side effects.

### The Working Loop

With that in place a change to the flow is the same loop every time:

1. Find the state to change, or the place for a new one. A search for `Transition.` shows where every state leads.
2. Follow the matching [recipe](#recipes): the state class, its view, the registration, the transition.
3. Run the flow, in a test with fake views or in the Editor, and read `UniStateDebug.Dump()`. The state that was
   expected is the last line of its tree, and the way to it is in the `recent` list.
4. If something failed, the console entry of the [base state machine](#errors-and-recovery) names the kind of error,
   the state and the exception, and carries the snapshot. [Common Mistakes](#common-mistakes) maps what is seen to its
   cause.

## Framework Philosophy

### Dependency Injection

All dependencies for states, commands, and other entities should be passed through the constructor.
UniState supports automatic integration with the most popular DI frameworks for Unity.
Refer to the [integration documentation](#integrations) for more details.
Dependencies must be registered in your DI framework, and they will automatically be resolved when
creating a [state](#state) or [state machine](#state-machine).

### What is a State?

A state is an abstraction that represents a specific condition or phase of the game, often corresponding to a "screen" that the user interacts
with. For example, the main menu is a state, a settings popup is another state, and gameplay itself may take place in a
separate `GameplayState`. When the user opens a shop popup, they may transition into a `ShopState`. However, states are
not always tied to visual elements. Some states, like `GameLoadingState`, may handle background processes such as
loading resources.

A state class contains all logic related to that state, including loading and unloading resources. UniState does not restrict the use of other
frameworks or patterns, meaning you can freely use whatever suits your needs. You could, for example, run controllers
and follow an MVC approach, follow an MVVM approach, or even execute ECS code within a state.

The key concept of the framework is that once a state is exited, all resources it allocated should be released. For
details on how to do this, see [Disposables](#disposables).

It is not recommended to use Unity GameObjects directly inside states, as it reduces testability and increases code
coupling. A better approach is to load GameObjects through an abstraction and use them as an interface (essentially as a
View in UniState). Add a handler for unloading to the Disposables of the state that loaded it. All approaches and patterns
mentioned above support this, and you can choose any based on your preferences, as this functionality is
outside the scope of UniState.

```csharp
    // Popup prefab (MonoBehaviour, view)
    public class SimplePopupView : MonoBehaviour, ISimplePopupView
    {
        //...
    }
    
    // Simple popup state example
    public class SimplePopupState : StateBase
    {
        private ISimplePopupView _view;
    
        public override async UniTask Initialize(CancellationToken token) 
        {
            _view = LoadPopupView(token);
            Disposables.Add(UnloadPopupView);
        }
    
        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            await _view.Show(token);
            await _view.WaitForClick(token);

            return Transition.GoBack();
        }
        
        public override async UniTask Exit(CancellationToken token)
        {
            await _view.Hide(token);
        }

        // The implementation of this method depends on other frameworks/patterns used in the project.
        private ISimplePopupView LoadPopupView(CancellationToken token)
        {
             // Loading logic
        }
        
        private void UnloadPopupView()
        {
             // Unloading logic
        }
    }
```

If the popup is complex with multiple features, it could be represented as its own state machine. 
In cases where you have a complex popup with its own state machine, it is important to allocate resources specific to the popup before launching the separate
state machine, ensuring they are properly cleaned up after the state machine exits.

```csharp
    // This state loads resources, adds them to Disposables, and runs the internal state machine for ShopPopup.
    // When the StateMachine completes its execution, RootShopPopupState finishes and releases its resources.
    public class RootShopPopupState : StateBase
    {
        private readonly IStateMachine _stateMachine;

        public RootShopPopupState(IStateMachine stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public override async UniTask Initialize(CancellationToken token) 
        {
            // Load ShopView (a Unity GameObject) and create an IDisposable handler that 
            // will unload the GameObject after Disposing. 
            // After that, the GameObject will be available as IShopView in internal states.
            var disposable = LoadShopView();
            Disposables.Add(disposable);
        }
    
        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            // Run the internal state machine for ShopPopup.
            // In all states inside this state machine, all resources allocated in this state will be available.
            await _stateMachine.Execute<ShopPopupIdleState>(token);

            return Transition.GoBack();
        }

        // The implementation of this method depends on other frameworks/patterns used in the project.
        private IDisposable LoadShopView()
        {
             // Loading logic
        }
    }
    
    public class ShopPopupIdleState : StateBase
    {
        // IShopView is a Unity GameObject loaded in RootShopPopupState (outside the current state machine). 
        // IShopView will be available as long as RootShopPopupState is running, 
        // meaning throughout the entire internal state machine's operation.
        private IShopView _view;
        
        public ShopPopupIdleState(IShopView view)
        {
             _view = view;
        }
    
        public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
        {
            var action = await _view.Show(token);
            
            // Transition logic with 'action'
        }
    }
```

### Views and View Loaders

UniState does not load views, and the examples above leave that part open. If your project already has a way to do it,
keep it and call it from your states. If not, here is a simple one to start with. It is only an example, and the sample
of the [Architecture Guide](#architecture-guide) uses it.

* **A view** is what the player sees and touches, usually a `MonoBehaviour` on a prefab. It shows the data it is given
  and reports what the player does, but it does not decide what happens next. A state knows it only as an interface.
* **A view loader** creates the view when a state needs it and removes it when the state ends.

```csharp
public interface IViewLoader<TView> : IDisposable
{
    UniTask<TView> LoadAsync(CancellationToken token);
}
```

A state takes the loader in its constructor, not the view, because the view should live exactly as long as the state.
With a loader, the simple popup from above looks like this:

```csharp
public class SimplePopupState : StateBase
{
    private readonly IViewLoader<ISimplePopupView> _viewLoader;

    public SimplePopupState(IViewLoader<ISimplePopupView> viewLoader)
    {
        _viewLoader = viewLoader;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // First into Disposables, then load: the view is removed whatever ends the state.
        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);

        await view.Show(token);
        await view.WaitForClick(token);
        await view.Hide(token);

        return Transition.GoBack();
    }
}
```

Inside, a loader can be very simple. This one creates the view from a prefab in a `Resources` folder. The prefab has a
`Canvas` of its own:

```csharp
public sealed class PrefabViewLoader<TView> : IViewLoader<TView>
{
    private readonly string _prefabName;
    private GameObject _instance;

    public PrefabViewLoader(string prefabName)
    {
        _prefabName = prefabName;
    }

    public async UniTask<TView> LoadAsync(CancellationToken token)
    {
        var prefab = await Resources.LoadAsync<GameObject>(_prefabName).WithCancellation(token);
        _instance = UnityEngine.Object.Instantiate((GameObject)prefab);

        return _instance.GetComponent<TView>();
    }

    public void Dispose()
    {
        if (_instance != null)
        {
            UnityEngine.Object.Destroy(_instance);
        }
    }
}

public static class ViewLoaderExtensions
{
    // Transient: every state gets a loader of its own.
    public static void RegisterViewLoader<TView>(this IContainerBuilder builder, string prefabName)
    {
        builder.Register<IViewLoader<TView>, PrefabViewLoader<TView>>(Lifetime.Transient).WithParameter(prefabName);
    }
}
```

A view then needs one line in the DI container, here VContainer:

```csharp
builder.RegisterViewLoader<ISimplePopupView>("SimplePopupView");
```

A loader for Addressables has the same two methods, and no state changes when you switch to it. In a test a fake loader
returns a fake view.

Several states can share a view, like the states of the shop above. The state that runs their nested state machine loads
the view and puts it into a holder, a singleton with one property. The others take the holder in their constructors and
read the view from it:

```csharp
public sealed class ViewHolder<TView>
{
    public TView View { get; set; }
}
```

[Root States](#root-states) shows both sides. A [child DI scope](#built-in-support-for-di-scopes) that knows the loaded
view is another way: the states then ask for the view itself, as `ShopPopupIdleState` does.

<a id="mobile-game-architecture-guide"></a>

## Architecture Guide

This guide shows how the features of UniState work together in the flow of a complete game: loading, a hub with popups,
a level with a pause and a result screen, a reward choice, and recovery from errors. It covers the parts that samples
usually leave out, such as quitting in the middle of a flow, starting again after a restart, and errors. It is one of
several good ways to build such a flow, and [Variations](#variations) lists others.

UniState owns the flow, and the flow is what the guide is about. Views, loading and saved data are up to you. The
sample cannot run without them, so [What Is Up to You](#what-is-up-to-you) says which of its classes are only examples.

The guide is written for developers and for AI coding agents alike. An agent that has read it should be able to build
such a flow in a new project and to extend it without further instructions.

The code blocks are one consistent sample, not pseudo-code. The same types appear across the sections, and every block
compiles as it is once the project code it names exists. The sample uses [VContainer](#vcontainer). With
[Zenject](#zenject-extenject), [Reflex](#reflex) or [no DI framework](#working-without-a-di-framework) only the
registration and the entry point differ.

The blocks leave out `using` lines. They need `System`, `System.Collections.Generic`, `System.Threading`,
`Cysharp.Threading.Tasks`, `UniState`, `UnityEngine`, `VContainer` and `VContainer.Unity`. Everything of UniState, the
registration helpers of the DI integrations included, is in the `UniState` namespace.

### What UniState Gives You

| You need | UniState has |
|----------|--------------|
| A step of the flow with a lifetime of its own | [`StateBase`](#state-creating) and its [`Disposables`](#disposables) |
| To tell a step how it was entered | A payload, with [`StateBase<TPayload>`](#state-creating) |
| To move on, to go back or to end a flow | [`Transition.GoTo()`, `GoBack()`, `GoBackTo()` and `GoToExit()`](#state-transitions), with a [history](#state-machine-history) |
| A whole flow inside one step | A [nested state machine](#launching-nested-state-machines) |
| Independent parts of one step that run at the same time | A [composite state](#composite-state) with substates |
| One place for errors, and a way to go on after them | [`HandleError()` and `BuildRecoveryTransition()`](#state-machine-error-handling) |
| States and state machines from your DI container | [Registration helpers](#integrations) for VContainer, Zenject and Reflex |
| To see what the running game is doing | [`UniStateDebug.Dump()`](#debugging-state-machines) |

### What Is Up to You

UniState does not know what a view is, how it is loaded or where the data is saved, and it does not ask you to do it in
a certain way. Every project has its own answers. The sample uses the simplest ones that let it run, and none of them
is required:

| In the sample | What it does there | What it can be in your project |
|---------------|--------------------|--------------------------------|
| View interfaces, such as `IHubView` | A state shows something and awaits the player | View models, presenters, a UI framework: anything that a state can call and await |
| `IViewLoader<TView>` and `ViewHolder<TView>` | Give a view to one state or to several, see [Views and View Loaders](#views-and-view-loaders) | Your own way to load views, or views that wait in the scene |
| `IGameDatabase`, `ILevelService` and the other services | Game rules and saved data | The classes that do this in your game |
| `ScreenRequest` | A nested flow tells its owner which screen is next | Any object that both of them know |
| `GameStateMachine` | Logs errors and ends a flow that keeps failing | Your logger, your crash reports, your limits |
| Role names such as "distribution state" | Words to talk about the flow | Your own names |

**If your project already has its own way, keep it and call it from the states.** Do not add the classes of the sample
next to it.

One thing is the same in every project: a state is the only place that knows what comes next. A service never starts a
transition, and a view never decides where the flow goes.

### The Flow of the Sample

This is the whole flow of the sample at a glance. The sections below build it state by state. The scheme uses seven
signs:

| Sign | Meaning |
|------|---------|
| `A ~> B` | `A` runs `B` on its own nested state machine and waits for that flow to end |
| `-> B` | The state above goes to `B` with `Transition.GoTo<B>()` |
| `-> (back)` | The state above returns `Transition.GoBack()` |
| `-> [exit]` | The state above returns `Transition.GoToExit()`: its state machine ends, and the state that awaits it goes on |
| `B \| C` | One of the two, chosen by the state above |
| `+ B` | `B` is one of the substates of the state above. They all run at the same time, see [Composite States for Independent Features](#composite-states-for-independent-features) |
| `after an error: B` | Where the state machine of these states goes when one of them throws, if not back |

Indentation shows which state machine a state runs on. What is indented under a `~>` runs on the nested state machine.
A `->` that is aligned with the `~>` is a transition of the state above both of them.

The flow of this guide:

```text
AppRootState                                   loads the saved data
  ~> HubRootState | LevelRootState             the screens, one at a time; the level first if one is in progress
  -> [exit]                                    only after errors: the place for a "restart the game" screen

HubRootState                                   loads the hub view
  ~> HubDistributionState                      the router: decides what the player sees next
       -> DailyRewardPopupState -> HubDistributionState
       -> ShopPopupState -> HubDistributionState
       -> HubIdleState                         waits for the player
            -> ShopPopupState -> HubDistributionState
            -> SettingsPopupState -> (back)
            -> [exit]                          Play: asks for the level screen
  -> LevelRootState
  -> [exit]                                    only after errors: nobody asked for a screen

LevelRootState                                 loads the level view
  ~> LevelIntroState
       -> LevelPlayState                       the level itself
            -> PausePopupState
                 -> (back)                     Resume
                 -> SettingsPopupState -> (back)
                 -> [exit]                     Quit: asks for the hub screen
            -> LevelResultState
                 ~> RewardChoiceState -> [exit]
                 -> LevelIntroState            Next level
                 -> [exit]                     To the hub: asks for the hub screen
       after an error: LevelRecoveryState
            -> LevelPlayState                  the level goes on from its checkpoint
            -> [exit]                          there is nothing to restore
  -> HubRootState                              asked for, or the fallback after errors
```

The scheme is here to make the guide easier to read. A project does not need such a file, and an agent should not keep
one: it would repeat what the states already say, and nothing checks that it still matches them. In a project the code
is the map. Every transition is a `Transition.` call that a state returns, and every nested flow starts with
`Execute<TState>()` of a state machine, so a search for the two shows the same picture, and it is always up to date.

### State Roles

Almost every state of a game has one of these roles. They are words to talk about a flow, not types of UniState: only
the composite state has a base class of its own, all the others derive from `StateBase`.

| Role | In the sample | What it does | How it ends |
|------|---------------|--------------|-------------|
| Root state | `AppRootState`, `HubRootState`, `LevelRootState` | Keeps what a whole flow needs, such as a view, and runs that flow on a nested state machine | When the nested flow has ended: with a transition to the next screen, or `GoToExit()` when there is none |
| Distribution state | `HubDistributionState` | Reads durable facts and names the next state. Shows nothing | With a transition, at once |
| Idle state | `HubIdleState` | Waits for the player on a view that a root state keeps | One transition for each action |
| Composite state | `HubIdleState` with [independent features](#composite-states-for-independent-features) | Runs one substate for each feature, all at the same time | With the transition of the first substate that returns |
| Popup state | `SettingsPopupState`, `ShopPopupState`, `PausePopupState`, `DailyRewardPopupState` | Shows its view, waits for the player, applies the result | `GoBack()`, `GoTo` to the router, or `GoToExit()`, see [Popups](#popups) |
| Step state | `LevelIntroState`, `LevelResultState` | One step of a sequence | `GoTo` to the next step |
| Gameplay state | `LevelPlayState` | Listens to events for as long as a phase lasts | When a service reports an outcome |
| Result state | `RewardChoiceState` | Writes an answer into its payload | `GoToExit()` |
| Recovery state | `LevelRecoveryState` | Puts a flow back into a consistent position after an error | `GoTo` to the state that continues, or `GoToExit()` when nothing can continue |

### What Goes Where in a State

| Member | Use it for | Keep in mind |
|--------|------------|--------------|
| Constructor | Storing dependencies | It runs while the previous state is still alive, before that state's `Exit()` and `Dispose()`. No work and no subscriptions here |
| `Execute()` | The work of the state: load, show, subscribe, wait, decide | It returns the transition, and every path must return one |
| `Disposables` | Everything that has to be released: views, subscriptions, handles | Released when the state ends for any reason, be it a transition, an error or a cancellation, in reverse order |
| `Initialize()` | Loading that has to happen before the previous state exits, together with [`InitializeOnStateTransition`](#state-behavior-attribute) | An exception here is reported and `Execute()` runs anyway, so `Execute()` must not assume that it completed |
| `Exit()` | Work that has to finish before the next state starts | It is not called when the state machine is canceled |

The sample does all of its work in `Execute()` and registers every release in `Disposables` on the line next to the
acquisition. A state written this way reads from top to bottom, and it releases what it took on every way out. Other
sections of this README also load in `Initialize()` and hide a view in `Exit()`. Both ways are supported. A project
picks one, and this guide picks `Execute()` with `Disposables`. Releasing is not a matter of choice: it belongs to
`Disposables` in both, because `Exit()` is skipped when the flow is canceled.

### Registration

One `LifetimeScope` registers everything. UniState needs what is in `RegisterFlow()`. States and state machines are
transient: a state is created for one visit, and every constructor that asks for a state machine gets a new one. The
services and the views are project code, and yours will look different.

```csharp
public sealed class GameLifetimeScope : LifetimeScope
{
    protected override void Configure(IContainerBuilder builder)
    {
        builder.RegisterEntryPoint<GameEntryPoint>();

        RegisterFlow(builder);
        RegisterServices(builder);
        RegisterViews(builder);
    }

    private static void RegisterFlow(IContainerBuilder builder)
    {
        // Transient by default: every constructor that asks for a state machine gets its own one.
        // That is all it takes to nest one flow in another.
        builder.RegisterStateMachine<IStateMachine, GameStateMachine>();
        builder.RegisterStateMachine<ILevelStateMachine, LevelStateMachine>();

        builder.RegisterState<AppRootState>();

        builder.RegisterState<HubRootState>();
        builder.RegisterState<HubDistributionState>();
        builder.RegisterState<HubIdleState>();
        builder.RegisterState<DailyRewardPopupState>();
        builder.RegisterState<ShopPopupState>();
        builder.RegisterState<SettingsPopupState>();

        builder.RegisterState<LevelRootState>();
        builder.RegisterState<LevelIntroState>();
        builder.RegisterState<LevelPlayState>();
        builder.RegisterState<PausePopupState>();
        builder.RegisterState<LevelResultState>();
        builder.RegisterState<RewardChoiceState>();
        builder.RegisterState<LevelRecoveryState>();
    }

    // Project code: rules and saved data, one instance for the whole session.
    private static void RegisterServices(IContainerBuilder builder)
    {
        builder.Register<GameDatabase>(Lifetime.Singleton).AsImplementedInterfaces();
        builder.Register<SettingsService>(Lifetime.Singleton).AsImplementedInterfaces();
        builder.Register<DailyRewardService>(Lifetime.Singleton).AsImplementedInterfaces();
        builder.Register<ShopService>(Lifetime.Singleton).AsImplementedInterfaces();
        builder.Register<LevelService>(Lifetime.Singleton).AsImplementedInterfaces();

        // What the states of one flow share with each other.
        builder.Register<ScreenRequest>(Lifetime.Singleton);
        builder.Register<ViewHolder<IHubView>>(Lifetime.Singleton);
        builder.Register<ViewHolder<ILevelView>>(Lifetime.Singleton);
    }

    // Project code: a loader for every view, with the name of its prefab.
    private static void RegisterViews(IContainerBuilder builder)
    {
        builder.RegisterViewLoader<IHubView>("HubView");
        builder.RegisterViewLoader<IDailyRewardView>("DailyRewardView");
        builder.RegisterViewLoader<IShopView>("ShopView");
        builder.RegisterViewLoader<ISettingsView>("SettingsView");
        builder.RegisterViewLoader<ILevelView>("LevelView");
        builder.RegisterViewLoader<IPauseView>("PauseView");
        builder.RegisterViewLoader<ILevelResultView>("LevelResultView");
        builder.RegisterViewLoader<IRewardChoiceView>("RewardChoiceView");
    }
}
```

* Ask for a state machine by the interface it was registered with, here `IStateMachine` or `ILevelStateMachine`. An
  instance of the class that is resolved directly has no resolver, and its `Execute()` throws
  `InvalidOperationException`.
* A state that is not registered, or that needs something that is not registered, cannot be created. The state machine
  reports `StateMachineErrorType.StateMachineFail` and ends. Registration is a step of every [recipe](#recipes).
* When the lists grow, split them into one static method for each feature and call them all from this one
  `LifetimeScope`.

### Entry Point and the Application Token

The entry point starts the first state machine and owns the token of the whole flow.

```csharp
public sealed class GameEntryPoint : IStartable, IDisposable
{
    private readonly IStateMachine _stateMachine;
    private readonly CancellationTokenSource _lifetime =
        CancellationTokenSource.CreateLinkedTokenSource(Application.exitCancellationToken);

    public GameEntryPoint(IStateMachine stateMachine)
    {
        _stateMachine = stateMachine;
    }

    public void Start()
    {
        _stateMachine.Execute<AppRootState>(_lifetime.Token).Forget();
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }
}
```

The token is canceled when the application quits, when Play Mode stops and when the scope is destroyed. Every state
gets it in `Execute()` and passes it on to everything it awaits.

Do not start the flow with `CancellationToken.None`. When Play Mode stops in the middle of an animation, the awaited
operation fails or is canceled by a token of its own. A state machine whose token is not canceled sees an ordinary
error, goes back, and starts running earlier states against a scene that is being destroyed.

The short samples in the other sections of this README pass `Application.exitCancellationToken` as it is, or cancel a
token source of their own in `Dispose()`. Either is enough for a small game, and the entry point above combines them.
`Dispose()` also covers the Unity versions that do not cancel `Application.exitCancellationToken` when Play Mode stops
in the Editor: 2022.3 before 2022.3.30f1 and 2023.2, see
[UUM-68595](https://issuetracker.unity3d.com/issues/application-dot-exitcancellationtoken-is-not-raised-when-exiting-the-play-mode).

### Root States

A root state loads what a whole screen needs, such as its view, and runs the states of that screen on a nested state
machine. The states replace each other, and the view stays. The root state ends only after the nested flow, and only
then its `Disposables` are released.

```csharp
public sealed class AppRootState : StateBase
{
    private readonly IGameDatabase _database;
    private readonly IStateMachine _screenMachine;

    public AppRootState(IGameDatabase database, IStateMachine screenMachine)
    {
        _database = database;
        _screenMachine = screenMachine;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        await _database.LoadAsync(token);

        // The screens replace each other on this machine: HubRootState <-> LevelRootState.
        // A player who quit in the middle of a level comes back to that level.
        if (_database.HasLevelInProgress)
        {
            await _screenMachine.Execute<LevelRootState>(token);
        }
        else
        {
            await _screenMachine.Execute<HubRootState>(token);
        }

        // Reached only if the screen flow ended by itself, after errors that recovery could not fix.
        // A released game shows its "restart the game" screen here.
        return Transition.GoToExit();
    }
}
```

```csharp
public sealed class HubRootState : StateBase
{
    private readonly IViewLoader<IHubView> _viewLoader;
    private readonly ViewHolder<IHubView> _viewHolder;
    private readonly IGameDatabase _database;
    private readonly ScreenRequest _screenRequest;
    private readonly IStateMachine _hubMachine;

    public HubRootState(
        IViewLoader<IHubView> viewLoader,
        ViewHolder<IHubView> viewHolder,
        IGameDatabase database,
        ScreenRequest screenRequest,
        IStateMachine hubMachine)
    {
        _viewLoader = viewLoader;
        _viewHolder = viewHolder;
        _database = database;
        _screenRequest = screenRequest;
        _hubMachine = hubMachine;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        Disposables.Add(_viewLoader);
        _viewHolder.View = await _viewLoader.LoadAsync(token);
        Disposables.Add(() => _viewHolder.View = null);

        _database.Changed += ShowProgress;
        Disposables.Add(() => _database.Changed -= ShowProgress);
        ShowProgress();

        // The hub view stays on the screen for every state of this nested flow.
        await _hubMachine.Execute<HubDistributionState>(token);

        switch (_screenRequest.Take())
        {
            case GameScreen.Level:
                return Transition.GoTo<LevelRootState>();

            default:
                // No request means that the flow ended by itself, and only an error can cause that.
                // It is not started again from here: a flow that restarts itself while it keeps failing never stops.
                return Transition.GoToExit();
        }
    }

    private void ShowProgress()
    {
        _viewHolder.View.ShowProgress(_database.Coins, _database.LevelNumber);
    }
}
```

The loader and the holder are the small classes from [Views and View Loaders](#views-and-view-loaders). A state of the
nested flow that needs the hub view asks for the same `ViewHolder<IHubView>`. Only the states of this flow read it: the
holder is empty while the root state is not running.

### Switching Screens

`HubIdleState` runs on the hub state machine. If it returned `Transition.GoTo<LevelRootState>()`, the level would start
inside the hub, with the hub view still on the screen. Screens change one level up, on the state machine of
`AppRootState`. So a nested state leaves a request and exits, and the root state turns the request into a transition:

```csharp
public enum GameScreen
{
    Hub,
    Level
}

public sealed class ScreenRequest
{
    private GameScreen? _screen;

    public void Set(GameScreen screen)
    {
        _screen = screen;
    }

    // Hands the request over once, so a root state never routes by a stale value.
    // Null means that the nested flow ended without asking for a screen.
    public GameScreen? Take()
    {
        var screen = _screen;
        _screen = null;

        return screen;
    }
}
```

* `ScreenRequest` is a small class of the sample, not of UniState. Any object that both states get from the container
  does the same job.
* `Take()` clears the request. A root state that read an old request would send the player to a screen that nobody
  asked for.
* No request means that the nested flow ended by itself. [Errors and Recovery](#errors-and-recovery) explains what the
  root states do then.
* The request is the only flag in the flow. It lives between the exit of the nested flow and the transition of its
  owner, so a restart has nothing to lose: `AppRootState` chooses the first screen by a durable fact,
  `HasLevelInProgress`.

### Distribution State

A distribution state is a router. It shows nothing and waits for nothing: it looks at the facts and names the next
state. A flow needs one when several things compete for what the player sees next, like the popups of the hub. A flow
that is a sequence, like the level, does without one: each state names the next.

```csharp
public sealed class HubDistributionState : StateBase
{
    private readonly IGameDatabase _database;
    private readonly IShopService _shop;

    public HubDistributionState(IGameDatabase database, IShopService shop)
    {
        _database = database;
        _shop = shop;
    }

    public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        return UniTask.FromResult(ChooseNext());
    }

    // The order of the checks is the priority.
    private StateTransitionInfo ChooseNext()
    {
        if (_database.HasDailyReward)
        {
            return Transition.GoTo<DailyRewardPopupState>();
        }

        if (_shop.HasNewOffer)
        {
            return Transition.GoTo<ShopPopupState, ShopEntry>(ShopEntry.NewOffer);
        }

        return Transition.GoTo<HubIdleState>();
    }
}
```

A state that the router opens by itself, without the player asking for it, looks like this:

```csharp
[StateBehaviour(ProhibitReturnToState = true)]
public sealed class DailyRewardPopupState : StateBase
{
    private readonly IViewLoader<IDailyRewardView> _viewLoader;
    private readonly IDailyRewardService _dailyReward;

    public DailyRewardPopupState(IViewLoader<IDailyRewardView> viewLoader, IDailyRewardService dailyReward)
    {
        _viewLoader = viewLoader;
        _dailyReward = dailyReward;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // The reward is given first and shown second. If the popup fails to open, or the player quits
        // while it is open, nothing is lost, and the router does not open the popup again.
        var coins = _dailyReward.Claim();

        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);
        await view.ShowAsync(coins, token);

        return Transition.GoTo<HubDistributionState>();
    }
}
```

The rules of a router:

1. **It reads durable facts, not flags that the previous state left behind.** `HasDailyReward` comes from the saved
   data. After a restart the router gives the same answer, so the flow continues where it was without any "resume"
   code.
2. **The order of the checks is the priority.** To show one popup before another, move its check.
3. **A state that the router opens because of a condition clears that condition first.** `DailyRewardPopupState`
   claims the reward before it loads its view. If the condition stayed until the popup closed, a popup that fails to
   open would be opened again by the router at once, in a loop that awaits nothing.
4. **Such a state stays out of the history.** With `ProhibitReturnToState` every `GoBack()` passes over it, also the
   one of the default recovery. The popup has done its job, and nothing brings it back.
5. **A state of the same flow that may have changed the answer of the router returns to the router**, not to the state
   it assumes is next. A purchase can bring a new offer or a reward, and only the router knows every condition. A
   popup that cannot change the answer, like the settings, goes back to where it was opened.
6. **The last line is the state that waits for the player.** It has no condition, and it stays in the history, so
   that a popup that was opened from it can go back to it.

### Idle State

An idle state waits for the player and turns every action into one transition, in one `switch`. In the sample the hub
view reports the choice of the player as one value:

```csharp
public enum HubAction
{
    Play,
    Shop,
    Settings
}

public interface IHubView
{
    void ShowProgress(int coins, int levelNumber);

    UniTask<HubAction> WaitForActionAsync(CancellationToken token);
}
```

```csharp
public sealed class HubIdleState : StateBase
{
    private readonly ViewHolder<IHubView> _viewHolder;
    private readonly ScreenRequest _screenRequest;

    public HubIdleState(ViewHolder<IHubView> viewHolder, ScreenRequest screenRequest)
    {
        _viewHolder = viewHolder;
        _screenRequest = screenRequest;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        var action = await _viewHolder.View.WaitForActionAsync(token);

        switch (action)
        {
            case HubAction.Play:
                _screenRequest.Set(GameScreen.Level);
                return Transition.GoToExit();

            case HubAction.Shop:
                return Transition.GoTo<ShopPopupState, ShopEntry>(ShopEntry.HubButton);

            case HubAction.Settings:
                return Transition.GoTo<SettingsPopupState>();

            default:
                // A new HubAction without a case is reported at the first click, and the hub goes on.
                throw new InvalidOperationException($"The hub has no transition for {action}.");
        }
    }
}
```

* What the state awaits is up to you: a method of a view, a command of a view model, an event that is turned into a
  task. `Execute()` only has to return a transition when the player has decided.
* One awaited call for one decision keeps the state free of subscriptions. The state never sees a `Button`: `HubView`
  awaits the clicks of its buttons with `UniTask.WhenAny()` and returns the one that came first as a `HubAction`.
* When many independent features put their buttons on this screen, the idle state becomes a composite state, see
  [Composite States for Independent Features](#composite-states-for-independent-features).

### Popups

A popup is a state that loads its view, waits for the player, applies the result and ends. `Disposables` removes the
view whatever ends the state: the player, an error or a cancellation. If the router opens the popup, the popup clears
its condition before all that.

```csharp
public sealed class SettingsPopupState : StateBase
{
    private readonly IViewLoader<ISettingsView> _viewLoader;
    private readonly ISettingsService _settings;

    public SettingsPopupState(IViewLoader<ISettingsView> viewLoader, ISettingsService settings)
    {
        _viewLoader = viewLoader;
        _settings = settings;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);
        view.Show(_settings.Current);

        var settings = await view.WaitForCloseAsync(token);
        _settings.Apply(settings);

        // Opened from the hub and from the pause popup: GoBack returns to whoever opened it.
        return Transition.GoBack();
    }
}
```

```csharp
[StateBehaviour(ProhibitReturnToState = true)]
public sealed class ShopPopupState : StateBase<ShopEntry>
{
    private readonly IViewLoader<IShopView> _viewLoader;
    private readonly IShopService _shop;

    public ShopPopupState(IViewLoader<IShopView> viewLoader, IShopService shop)
    {
        _viewLoader = viewLoader;
        _shop = shop;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // The router opens the shop because of a new offer. That condition is cleared first:
        // if the popup fails to open, the router goes on instead of opening it again and again.
        _shop.MarkOfferSeen();

        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);
        view.Show(_shop.Offers, Payload == ShopEntry.NewOffer);

        var offer = await view.WaitForChoiceAsync(token);
        if (offer != null)
        {
            await _shop.BuyAsync(offer, token);
        }

        // A purchase may have changed the answer of the router, so the router decides again.
        return Transition.GoTo<HubDistributionState>();
    }
}
```

The two popups end in different ways, and the difference is a rule. The first line that fits decides:

| The popup | Ends with |
|-----------|-----------|
| May change what the router of its flow decides, like the shop of the hub | `Transition.GoTo<...>()` to the router, which decides again with the new data |
| Asks for another screen, like Quit in the pause | A screen request, then `Transition.GoToExit()`, see [Switching Screens](#switching-screens) |
| Has to give an answer to the state that opened it | `Transition.GoToExit()` on a nested state machine, see [Nested Flows and Results](#nested-flows-and-results) |
| Is one step of a sequence | `Transition.GoTo<...>()` to the next step by name |
| Only closes, like the settings, or Resume in the pause | `Transition.GoBack()`, which returns the player to where the popup was opened |

`GoBack()` creates the previous state again, with the payload it was entered with, and runs its `Execute()` from the
first line. That state reads its data again, so it also shows what the popup has changed. The default recovery does
the same, so every state has to survive a second run. In the sample the services see to that: `Claim()` gives nothing
when there is no reward. But a popup that has done its job would open again. So a popup that ends with a transition to
the router, like the daily reward and the shop, is marked with `ProhibitReturnToState`, which keeps it out of the
history.

A popup cannot name the router of a flow it does not belong to. If the shop were also opened in the level, which has
no router, `ShopEntry` would get a value for that, and for that value the shop would end with `GoBack()`.

### Payloads

A payload tells a state how it was entered. It is small, and the state only reads it: an enum, an id, a few values.
The one payload that a state writes to is the answer of a [nested flow](#nested-flows-and-results).

```csharp
public enum ShopEntry
{
    HubButton,
    NewOffer
}
```

The state declares it as `StateBase<ShopEntry>` and reads `Payload`. The caller passes it with
`Transition.GoTo<ShopPopupState, ShopEntry>(ShopEntry.HubButton)`, and the compiler checks both sides.

A payload is not the place for services, views or durable data. If the next state needs data that must survive a
restart, a service saves it and the next state reads it there.

### Gameplay State

A level is not one `await`. It lasts as long as the player plays, and it reacts to events. The state subscribes, waits
for an outcome and turns the outcome into a transition.

```csharp
public interface ILevelView
{
    event Action<int> CellTapped;
    event Action PauseRequested;

    void ShowBoard(LevelBoard board);

    UniTask ShowIntroAsync(int levelNumber, CancellationToken token);
}
```

```csharp
public enum LevelOutcome
{
    Finished,
    Paused
}

public sealed class LevelPlayState : StateBase
{
    private readonly ILevelService _level;
    private readonly ViewHolder<ILevelView> _viewHolder;
    private readonly UniTaskCompletionSource<LevelOutcome> _outcome = new UniTaskCompletionSource<LevelOutcome>();

    public LevelPlayState(ILevelService level, ViewHolder<ILevelView> viewHolder)
    {
        _level = level;
        _viewHolder = viewHolder;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        var view = _viewHolder.View;

        view.CellTapped += HandleCellTapped;
        view.PauseRequested += HandlePauseRequested;
        Disposables.Add(() =>
        {
            view.CellTapped -= HandleCellTapped;
            view.PauseRequested -= HandlePauseRequested;
        });

        // The level lives in the service, so this state can be created again after a pause
        // and continue from the same position.
        view.ShowBoard(_level.Board);

        var outcome = await _outcome.Task.AttachExternalCancellation(token);

        return outcome == LevelOutcome.Paused
            ? Transition.GoTo<PausePopupState>()
            : Transition.GoTo<LevelResultState>();
    }

    private void HandleCellTapped(int cell)
    {
        try
        {
            _level.Tap(cell);
            _viewHolder.View.ShowBoard(_level.Board);

            if (_level.IsFinished)
            {
                _outcome.TrySetResult(LevelOutcome.Finished);
            }
        }
        catch (Exception exception)
        {
            // The view calls this handler, so an exception does not reach the state machine by itself.
            // Passed to the awaited source, it is thrown from Execute and handled like any other state error.
            _outcome.TrySetException(exception);
        }
    }

    private void HandlePauseRequested()
    {
        _outcome.TrySetResult(LevelOutcome.Paused);
    }
}
```

* **The level lives in the service.** The state only connects the view to it. This is why a pause works with plain
  history: `PausePopupState` returns `GoBack()`, a new `LevelPlayState` is created, and it shows the same board.
* **An exception in a handler of a view event does not reach the state machine by itself.** The view calls the handler
  outside `Execute()`. The `catch` passes the exception to the completion source, `Execute()` throws it, and the state
  machine handles it like any other error of a state. An event that a service raises inside an operation, like
  `Changed` of the database, needs no `catch`: the exception reaches the state that called the operation.
* **`AttachExternalCancellation(token)`** ends the wait when the flow is canceled.

The pause popup resumes with `GoBack()` and quits with a screen request:

<details>
<summary><code>PausePopupState</code></summary>

```csharp
public sealed class PausePopupState : StateBase
{
    private readonly IViewLoader<IPauseView> _viewLoader;
    private readonly ILevelService _level;
    private readonly ScreenRequest _screenRequest;

    public PausePopupState(IViewLoader<IPauseView> viewLoader, ILevelService level, ScreenRequest screenRequest)
    {
        _viewLoader = viewLoader;
        _level = level;
        _screenRequest = screenRequest;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);

        switch (await view.WaitForActionAsync(token))
        {
            case PauseAction.Settings:
                return Transition.GoTo<SettingsPopupState>();

            case PauseAction.Quit:
                _level.Abandon();
                _screenRequest.Set(GameScreen.Hub);
                return Transition.GoToExit();

            default:
                // Resume: LevelPlayState is created again and continues the level that the service holds.
                return Transition.GoBack();
        }
    }
}
```

</details>

`LevelIntroState` is not listed. It awaits `ILevelService.OpenAsync()` and `ILevelView.ShowIntroAsync()` and goes to
`LevelPlayState`.

### Nested Flows and Results

A state can run a whole flow of its own and wait for it. The result screen below stays visible while the reward popup
runs on a nested state machine. The payload object carries the question in and the answer out.

```csharp
public sealed class RewardChoice
{
    public RewardChoice(IReadOnlyList<Reward> options)
    {
        Options = options;
    }

    public IReadOnlyList<Reward> Options { get; }

    // Written by the nested flow. Stays null if that flow ends without an answer.
    public Reward Chosen { get; set; }
}
```

```csharp
public sealed class LevelResultState : StateBase
{
    private readonly IViewLoader<ILevelResultView> _viewLoader;
    private readonly ILevelService _level;
    private readonly ScreenRequest _screenRequest;
    private readonly IStateMachine _rewardMachine;

    public LevelResultState(
        IViewLoader<ILevelResultView> viewLoader,
        ILevelService level,
        ScreenRequest screenRequest,
        IStateMachine rewardMachine)
    {
        _viewLoader = viewLoader;
        _level = level;
        _screenRequest = screenRequest;
        _rewardMachine = rewardMachine;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);
        view.Show(_level.Result);

        if (_level.HasRewardToChoose)
        {
            // The result screen stays on while the reward popup runs on a machine of its own.
            var choice = new RewardChoice(_level.RewardOptions);
            await _rewardMachine.Execute<RewardChoiceState, RewardChoice>(choice, token);

            // A nested run that failed also returns here, without an answer: have a default.
            _level.ClaimReward(choice.Chosen ?? _level.DefaultReward);
        }

        if (await view.WaitForActionAsync(token) == LevelResultAction.Hub)
        {
            _screenRequest.Set(GameScreen.Hub);
            return Transition.GoToExit();
        }

        return Transition.GoTo<LevelIntroState>();
    }
}
```

```csharp
public sealed class RewardChoiceState : StateBase<RewardChoice>
{
    private readonly IViewLoader<IRewardChoiceView> _viewLoader;

    public RewardChoiceState(IViewLoader<IRewardChoiceView> viewLoader)
    {
        _viewLoader = viewLoader;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        Disposables.Add(_viewLoader);
        var view = await _viewLoader.LoadAsync(token);
        view.Show(Payload.Options);

        Payload.Chosen = await view.WaitForChoiceAsync(token);

        return Transition.GoToExit();
    }
}
```

A nested run that fails also returns to its owner, without an exception and without an answer. The owner checks the
answer and has a default. Which reward is the default one is a rule of the game, so the service knows it.

Use a nested state machine when the owner has something to keep alive, such as a view, a loaded scene or a connection,
or when it needs an answer. Use plain transitions on the same state machine when the states simply follow each other.

### Errors and Recovery

An exception in `Execute()` does not break the state machine. The state machine reports it through `HandleError()` and
asks `BuildRecoveryTransition()` where to go. The default answer is `GoBack()`: the failed state is disposed and the
previous one runs again. For a popup that is exactly right.

The default has one trap. If the previous state leads straight back to the failed one, as a router does, and the
failure happens before the first real `await`, the state machine goes back, comes forward and fails again without ever
leaving the frame. A view with one unassigned reference is enough. The game freezes, and the Editor with it.

So every state machine of the sample derives from one base class that does two things. It reports an error together
with the [snapshot](#debugging-state-machines) of all state machines, and it ends a flow that fails more than three
times within a second. `HandleError()` and `BuildRecoveryTransition()` belong to UniState. Where the report goes and
how many errors are too many is up to you.

```csharp
public class GameStateMachine : StateMachine
{
    private const int MaxErrorsPerWindow = 3;
    private const int ErrorWindowMilliseconds = 1000;

    private int _errorWindowStart;
    private int _errorsInWindow;

    protected override void HandleError(StateMachineErrorData errorData)
    {
        var state = errorData.State?.GetType().Name ?? "no state";
        var message = $"[Flow] {errorData.ErrorType} in {state}: {errorData.Exception}";

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // Where every state machine was at that moment, in the same console entry.
        message += "\n" + UniStateDebug.Dump();
#endif

        Debug.LogError(message);
    }

    protected sealed override StateTransitionInfo BuildRecoveryTransition(IStateTransitionFactory transitionFactory)
    {
        // Recovery can lead straight back to the state that failed. When nothing is awaited on the way,
        // that loop never leaves the frame and freezes the game. So a flow that fails too often in a second ends.
        return CanRecover()
            ? Recover(transitionFactory)
            : transitionFactory.CreateExitTransition();
    }

    // Where the flow goes after a state failed. By default, back to the previous state.
    protected virtual StateTransitionInfo Recover(IStateTransitionFactory transitionFactory)
    {
        return transitionFactory.CreateBackTransition();
    }

    private bool CanRecover()
    {
        var now = Environment.TickCount;
        if (_errorsInWindow == 0 || now - _errorWindowStart > ErrorWindowMilliseconds)
        {
            _errorWindowStart = now;
            _errorsInWindow = 0;
        }

        _errorsInWindow++;

        return _errorsInWindow <= MaxErrorsPerWindow;
    }
}
```

* The limit is aimed at the loop that freezes the game. A flow that fails more slowly than that, because something on
  its way is awaited, keeps running: the game stays responsive, and the console and the `recent` part of the snapshot
  show the same error many times.
* `HandleError()` is called before the recovery is chosen. A state machine that recovers differently for different
  states overrides both `HandleError()` and `Recover()`: the first calls the base method and remembers
  `errorData.State`, the second chooses the transition by it.
* `IStateTransitionFactory` builds the same transitions as `Transition` does in a state:
  `CreateStateTransition<TState>()`, `CreateStateTransition<TState, TPayload>(payload)`, `CreateBackTransition()`,
  `CreateBackToTransition<TState>()` and `CreateExitTransition()`.

A flow can choose where it recovers. The level goes to a state that puts the level back into a consistent position:

```csharp
public interface ILevelStateMachine : IStateMachine
{
}

public sealed class LevelStateMachine : GameStateMachine, ILevelStateMachine
{
    protected override StateTransitionInfo Recover(IStateTransitionFactory transitionFactory)
    {
        return transitionFactory.CreateStateTransition<LevelRecoveryState>();
    }
}
```

```csharp
[StateBehaviour(ProhibitReturnToState = true)]
public sealed class LevelRecoveryState : StateBase
{
    private readonly ILevelService _level;

    public LevelRecoveryState(ILevelService level)
    {
        _level = level;
    }

    public override UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // Bring the level back to its last consistent position and let the player go on.
        if (_level.TryRestoreCheckpoint())
        {
            return UniTask.FromResult(Transition.GoTo<LevelPlayState>());
        }

        // There is nothing to restore: the level did not open, or it is over and its result is saved.
        // The flow ends, and its owner decides what the player sees next.
        return UniTask.FromResult(Transition.GoToExit());
    }
}
```

The recovery state asks the service whether there is a position to return to. There is none when the level did not
open, or when it is already finished and the result screen failed, and then the flow ends. `ProhibitReturnToState`
keeps the recovery state out of the history, so no `GoBack()` leads to it. The state machine is registered under an
interface of its own, `ILevelStateMachine`, and only `LevelRootState` asks for it:

```csharp
public sealed class LevelRootState : StateBase
{
    private readonly IViewLoader<ILevelView> _viewLoader;
    private readonly ViewHolder<ILevelView> _viewHolder;
    private readonly ILevelService _level;
    private readonly ScreenRequest _screenRequest;
    private readonly ILevelStateMachine _levelMachine;

    public LevelRootState(
        IViewLoader<ILevelView> viewLoader,
        ViewHolder<ILevelView> viewHolder,
        ILevelService level,
        ScreenRequest screenRequest,
        ILevelStateMachine levelMachine)
    {
        _viewLoader = viewLoader;
        _viewHolder = viewHolder;
        _level = level;
        _screenRequest = screenRequest;
        _levelMachine = levelMachine;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        Disposables.Add(_viewLoader);
        _viewHolder.View = await _viewLoader.LoadAsync(token);
        Disposables.Add(() => _viewHolder.View = null);

        await _levelMachine.Execute<LevelIntroState>(token);

        if (_screenRequest.Take() == null)
        {
            // Nobody asked for a screen: the level flow gave up after errors.
            // Drop the level, or the next launch would bring the player straight back into it.
            _level.Abandon();
        }

        // Asked for, or the place to fall back to. The hub is a different flow, so this is not a restart.
        return Transition.GoTo<HubRootState>();
    }
}
```

A flow that ends by itself returns to its owner like any other flow: there is no exception, the `Execute()` of the
nested state machine just completes. The owner has to notice, here by the missing screen request, and it must not start
the same flow again. A flow that restarts itself while it keeps failing never stops. `LevelRootState` falls back to
another flow, the hub. `HubRootState` has nothing to fall back to and ends the screen flow, and `AppRootState` is the
place for a "restart the game" screen.

What the sample does when something fails:

| What fails | What happens |
|------------|--------------|
| A popup of the hub that the player opened | One report. `GoBack()` returns to the state that opened the popup, and the player goes on |
| A popup of the hub that the router opened | One report. `GoBack()` returns to the router. The popup cleared its condition first, so the router goes on to its next check |
| A state behind the router, every time and before any `await`, such as `HubIdleState` with a broken view | Four reports within one frame, then the hub flow ends and `HubRootState` ends the screen flow. Nothing freezes |
| The router on its first run | One report. There is no previous state, so the hub flow ends |
| The router when a popup returns to it | One report. `GoBack()` passes over the popup and returns to the state before it, usually the idle state |
| A state of the level flow, popups included | One report. `LevelRecoveryState` restores the checkpoint and the level goes on |
| The level, more than three times within a second, for example because its board cannot be shown | Four reports, then the level flow ends, `LevelRootState` drops the level and opens the hub |
| The intro before the level is open, or the result screen | One report. There is nothing to restore, so `LevelRecoveryState` ends the level flow and the hub opens |
| The nested reward flow | One report. `LevelResultState` goes on with the default reward |
| The root state of a screen, such as `LevelRootState` whose view cannot be loaded | One report. `GoBack()` returns to the screen before it |
| The first screen | One report. There is no screen before it, so the screen flow ends, and `AppRootState` goes on after it. This is the place for a "restart the game" screen |
| `AppRootState` itself, for example because the saved data cannot be loaded | One report, and the flow of the application ends. To show a screen here too, give the state machine that runs `AppRootState` a `Recover()` of its own, like `LevelStateMachine` has |

Two more rules:

* Do not catch exceptions in a state to keep it running. A state that swallowed an exception goes on with data it
  cannot trust. A state that failed is disposed, reported and replaced.
* A cancellation is not an error. When the application token is canceled, the `OperationCanceledException` passes
  through every state and state machine, `Exit()` is skipped and `Disposables` are released. An
  `OperationCanceledException` that comes from any other token is reported like an ordinary exception.

### Composite States for Independent Features

`HubIdleState` has one `switch`, and for a few buttons that is the shortest way. The main menu of a large game also has
daily quests, challenges, a season pass and events. Different teams or agents make them, and each one can be switched
on and off separately. In one idle state they would all edit the same enum, the same view and the same `switch`.

A composite state keeps them apart. It runs several substates at the same time, and every feature is a substate that
adds its own button to the hub:

```text
HubIdleState                                   composite: the first substate that returns ends it
  + HubNavigationSubState                      the buttons that are always there
       -> ShopPopupState -> HubDistributionState
       -> SettingsPopupState -> (back)
       -> [exit]                               Play: asks for the level screen
  + DailyQuestSubState                         a feature
       -> DailyQuestPopupState -> HubDistributionState
  + ChallengesSubState                         another feature
       -> ChallengesPopupState -> (back)
```

When to use a composite state, and when not:

| The screen | Use |
|------------|-----|
| Has a few buttons and one team | An idle state with one `switch`, see [Idle State](#idle-state) |
| Has many features that do not need each other, are made by different teams or agents, or are switched on and off separately: a main menu, a lobby, a large HUD | A composite state with one substate for each feature |
| Has parts that work with each other's data all the time | One state with presenters, see [Variations](#variations) |
| Has a part that goes through steps of its own while the rest goes on, such as a tutorial overlay | A second nested state machine, see [Variations](#variations) |

To make the hub of the sample composite, `HubIdleState` becomes an empty class that knows none of its features:

```csharp
public sealed class HubIdleState : DefaultCompositeState
{
}
```

What it did so far moves to `HubNavigationSubState : SubStateBase<HubIdleState>`. Only the name and the base class of
that code change. A substate is registered with `RegisterState<T>()`, like any other state. The router, the popups and
the root state stay as they are: for them the hub still has one idle state.

That is all UniState needs: one class for the composite state and one for each substate. The rest of this example is
project code. It shows one way to add the buttons and to keep a broken feature away from the others.

A feature gets its button from the hub view, through one more method of `IHubView`:
`IHubFeatureButton GetFeatureButton(string featureId)`. The view creates the button at the first call and keeps it
until the hub closes, so the buttons do not disappear when a popup opens over the hub.

```csharp
public interface IHubFeatureButton
{
    void Show(string label);
    void Hide();

    UniTask WaitForClickAsync(CancellationToken token);
}
```

All features share a base class. It makes sure that a feature that is off or broken never affects the others:

```csharp
public abstract class HubFeatureSubState : SubStateBase<HubIdleState>
{
    private readonly ViewHolder<IHubView> _viewHolder;
    private readonly string _featureId;

    protected HubFeatureSubState(ViewHolder<IHubView> viewHolder, string featureId)
    {
        _viewHolder = viewHolder;
        _featureId = featureId;
    }

    // False while the feature is locked, out of season or switched off in the remote config.
    protected abstract bool IsAvailable { get; }

    // Shows the button, waits for the player and says where the feature leads.
    protected abstract UniTask<StateTransitionInfo> RunAsync(IHubFeatureButton button, CancellationToken token);

    public sealed override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        var button = _viewHolder.View.GetFeatureButton(_featureId);

        try
        {
            if (IsAvailable)
            {
                return await RunAsync(button, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The idle state is over: the player chose something else, or the game quits.
            throw;
        }
        catch (Exception exception)
        {
            // A broken feature is reported and leaves the hub. The other features go on.
            Debug.LogException(exception);
        }

        button.Hide();

        // The first substate that returns ends the idle state, so a feature that is off or broken never returns.
        return await UniTask.Never<StateTransitionInfo>(token);
    }
}
```

A feature is then a small class. It says when it is available, what its button shows and where the button leads:

```csharp
public sealed class DailyQuestSubState : HubFeatureSubState
{
    private readonly IDailyQuestService _quests;

    public DailyQuestSubState(ViewHolder<IHubView> viewHolder, IDailyQuestService quests)
        : base(viewHolder, "daily-quest")
    {
        _quests = quests;
    }

    protected override bool IsAvailable => _quests.IsAvailable;

    protected override async UniTask<StateTransitionInfo> RunAsync(IHubFeatureButton button, CancellationToken token)
    {
        button.Show($"{_quests.Completed}/{_quests.Total}");
        await button.WaitForClickAsync(token);

        return Transition.GoTo<DailyQuestPopupState>();
    }
}
```

`DailyQuestPopupState` is an ordinary popup, see [Popups](#popups). Everything that belongs to a feature lives in its
own folder: the substate, the popups, the service, the views and one method that registers them.

```csharp
public static class DailyQuestFeature
{
    public static void Register(IContainerBuilder builder)
    {
        builder.RegisterState<DailyQuestSubState>();
        builder.RegisterState<DailyQuestPopupState>();

        builder.Register<DailyQuestService>(Lifetime.Singleton).AsImplementedInterfaces();
        builder.RegisterViewLoader<IDailyQuestView>("DailyQuestView");
    }
}
```

`GameLifetimeScope` calls `DailyQuestFeature.Register(builder)`, and that is the only line outside the folder that
knows the feature. Without it the feature is not in the game. To switch the feature off in a released game, its service
returns `false` from `IsAvailable`, for example because of a remote config.

What to keep in mind:

* **The first substate that returns ends the composite state.** Its transition is taken, and the other substates are
  canceled. A substate that has nothing to do must not return. It waits with `UniTask.Never<StateTransitionInfo>(token)`,
  as the base class does.
* **The composite state waits for all of its substates before it ends.** A feature that does not pass its token on
  holds the whole screen: the player taps Play, and nothing happens until that feature is done.
* **An exception in one substate fails the whole composite state.** That is right for `HubNavigationSubState`, because
  a hub without its Play button is useless. It is wrong for a feature, so the base class reports the exception and hides
  the button until the idle state runs again.
* **All substates are created together.** A feature that needs something that is not registered stops the whole hub,
  and no base class can catch that. A test that opens the hub finds it.
* **Features do not know each other.** What two of them share belongs to a service.
* **Popups that open by themselves are still opened by the router.** If a feature has one, its check in
  `HubDistributionState` is the second line outside the folder. Which popup comes first is a decision about the whole
  game, not about one feature.
* In the [snapshot](#debugging-state-machines) a composite state is one line. Its substates are not listed.

### Choosing a Transition

| Situation | Transition |
|-----------|------------|
| The flow moves on to a state | `Transition.GoTo<NextState>()` |
| The next state has to know how it was entered | `Transition.GoTo<NextState, TPayload>(payload)` |
| The state may have changed what the router of its flow decides | `Transition.GoTo<...>()` to the distribution state of that flow |
| The state only closes, and the player returns to where it was opened | `Transition.GoBack()` |
| The flow returns to a state several steps back | `Transition.GoBackTo<TState>()`, with the type that the state was entered by |
| The flow is over and its owner decides what is next | `Transition.GoToExit()` |
| Another screen is needed | A request for the root state, then `Transition.GoToExit()` |

### Rules

These follow from the way UniState works, whatever the rest of the project looks like:

1. **A state is one class with one job in the flow**, such as a popup, a step or a decision.
2. **Every path of `Execute()` returns a transition.** `null` is reported as an error. A case that must not happen
   throws.
3. **Dependencies come through the constructor, and the constructor only stores them.** It runs while the previous
   state is still alive.
4. **Whatever a state acquires goes into `Disposables` at once**: a subscription on the next line, a loader even before
   it loads.
5. **The token of `Execute()` goes to everything that is awaited.**
6. **Any `Execute()` can run again**, after `GoBack()`, after a recovery and after a restart of the game. It starts from
   the first line, so an operation that must happen once belongs to a service that makes sure of it.
7. **`GoBack()` closes, `GoTo()` moves on.** A popup that only closes, like the settings, ends with `GoBack()`, also
   when just one state opens it. A state that moves the flow on names the next state.
8. **What several states share belongs to a root state**, for example a view, and those states run on its nested state
   machine.
9. **A nested flow ends with `GoToExit()`, and its owner decides what is next.** The owner never restarts a flow that
   ended by itself.
10. **Every loop in the flow contains a state that awaits something.**
11. **A state does not swallow exceptions.** An exception in a handler of a view event is passed to the awaited
    completion source. Only the base class of [independent features](#composite-states-for-independent-features)
    catches: it reports the exception and takes the feature off the screen.
12. **Every state machine derives from the base state machine of the project**, which reports errors and ends a flow
    that fails too often within a second.
13. **Every new state and state machine is registered in the same change.**

These are conventions of the sample. Keep them or replace them with your own:

1. **The work of a state is in `Execute()`.** `Initialize()` and `Exit()` are used only when a transition needs them.
2. **Durable facts decide the flow.** A router reads them, a state of its flow that may have changed its answer returns
   to it, and a state that it opens because of a condition clears that condition first.
3. **Game rules and saved data belong to services**, and data is saved where the result is produced, before it is
   presented.
4. **Views are interfaces, and a state gets them from a [view loader](#views-and-view-loaders).** They show and they
   report. They decide nothing and call no services.

### Recipes

Each recipe ends with the same step: register what is new in the DI container, such as the state and the loader of its
view. Where a recipe says "view" or "service", make it the way your project makes them.

**A popup that the player opens.**
1. The state: copy `ShopPopupState` if the router has to decide again after it, `SettingsPopupState` if it only
   closes.
2. Its view, with something that the state can await.
3. The way in: a new action of the hub view, here a value in `HubAction`, and a `case` for it in `HubIdleState`.

**A popup that appears by itself.**
1. A durable condition in a service, and an operation that clears it.
2. The state and its view: copy `DailyRewardPopupState`. It clears the condition first, returns to the router and is
   marked with `ProhibitReturnToState`.
3. A check in `HubDistributionState`, at the place that matches its priority.

**An independent feature on a composite screen**, such as daily quests in the hub.
1. A folder with the service, the popups and the substate of the feature: copy `DailyQuestSubState`.
2. A `Register()` method in that folder, and one line in the `LifetimeScope` that calls it.
3. A check in the router, only if a popup of the feature opens by itself.

**A step in a sequence**, such as a tip between the intro and the level.
1. The state for the step.
2. The transition of the step before it now points to the new state, and the new state points to the step after it.

**A screen.**
1. A root state that loads the view, puts it into a holder and runs a nested state machine, like `HubRootState`.
2. A value in `GameScreen`, and a `case` for it in the root states that lead to the new screen.
3. The states of the screen, starting with a router or with the first step.
4. A state that sets the request and returns `GoToExit()`.

**Data for a state.** Declare the state as `StateBase<TPayload>` and pass the payload in
`Transition.GoTo<TState, TPayload>(payload)`.

**An answer from a flow.** A payload class with a property for the answer, a nested state machine in the state that
asks, `GoToExit()` in the state that answers, and a default for a flow that ended without an answer.

### Common Mistakes

| What you see | Why | What to do |
|--------------|-----|------------|
| `StateMachineFail` in the console, a flow ends right after a transition, the snapshot says `A -> B -> failed` | `B`, or something its constructor needs, is not registered | Register it. The message of the exception names the missing type |
| `InvalidOperationException: Resolver is not set` | A state machine was resolved by its class, or created with `new` | Inject the interface that it was registered with |
| `AlreadyExecutingException` | One state machine instance was executed twice at the same time | Keep state machines transient: one for each owner |
| The Editor freezes when a screen opens or right after an error | A loop in the flow that awaits nothing: a router and a state that fails or returns at once | Give every loop a state that awaits. Derive every state machine from a base class that ends a flow which fails too often, see [Errors and Recovery](#errors-and-recovery) |
| A popup opens again as soon as it is closed | The router opened it, and it did not clear its condition | Clear the condition in a service, as the first thing the popup does |
| A popup that was closed opens again after an error in another state | The recovery went back through the history and reached the popup | Mark the popup with `ProhibitReturnToState` |
| A state reacts to events after it has ended, or a `MissingReferenceException` appears later | A subscription is missing in `Disposables` | Add the release on the line next to the subscription |
| An exception from a button or another view event is in the console, and the flow goes on as if nothing happened | The view calls its handlers outside `Execute()` | Catch it in the handler and pass it to the awaited completion source |
| States keep running after Play Mode has stopped | The flow was started with `CancellationToken.None`, or a state does not pass its token on | Use the [application token](#entry-point-and-the-application-token) and pass it to every `await` |
| `GoBack()` closes the whole flow | The history is empty: the state is the first one of its state machine | Name the next state, or mean it and use `GoToExit()` |
| Something happens twice after `GoBack()` | The previous state was created again and its `Execute()` ran from the first line | Move the operation into a service that does it once. Mark a popup that must not open again with `ProhibitReturnToState` |
| `GoBackTo<T>()` exits the state machine | The state was entered by another type, for example by its interface | Use the type from the transition that entered the state |
| A flow ended and its owner went on as if it had succeeded | A nested run that failed returns without an exception | Check the answer or the request, and have a default |
| A view disappears when a popup opens | The popup replaced the state that owns the view | Keep the view in a root state and run the states of the screen on its nested state machine |
| A composite state ends as soon as it starts, without any input | A substate that had nothing to do returned a transition, and the first one that returns ends the composite state | Let it wait with `UniTask.Never<StateTransitionInfo>(token)`, see [Composite States for Independent Features](#composite-states-for-independent-features) |
| `NoSubStatesException` | No substate is registered for the type in the transition | Register the substates, and use the same type in `SubStateBase<T>` and in `GoTo<T>()` |

### Variations

The guide is one way to build a game on UniState. These are others, and they combine freely.

* **One screen instead of two.** When the level is light and shares its background with the hub, drop
  `LevelRootState` and run the level states on the hub state machine. There is one screen and no screen switching.
  The price is that everything the hub loaded stays in memory during the level.
* **DI scopes instead of view holders.** A state machine uses the scope it was resolved from, see
  [Built-in Support for DI Scopes](#built-in-support-for-di-scopes). A root state can create a child scope that knows
  the loaded view and resolve the nested state machine from it. The nested states then ask for `IHubView` itself, and a
  state that is created outside that scope fails at once with a message that names the missing registration. In the
  [snapshot](#debugging-state-machines) such a state machine is a tree of its own and not a line under its owner.
* **Presenters inside a large state.** When a state grows, the flow stays in the state, and the parts of its screen
  move into small transient `IDisposable` classes that the state gets through its constructor and puts into
  `Disposables`.
* **Composite states.** A screen with many independent features gets one substate for each of them, see
  [Composite States for Independent Features](#composite-states-for-independent-features).
* **Several flows side by side.** A root state can run more than one nested state machine at once, for example the
  screen flow and a tutorial overlay, and await them together with `UniTask.WhenAll`.
* **A recovery popup.** Instead of going back, a state machine can recover into a state that tells the player what
  happened and waits for a tap: override `Recover()`. The player then sets the pace of the flow, and the limit of the
  base class is left for the case that the popup itself fails.
* **One feature at a time in an existing project.** UniState does not have to own the whole game. Start one state
  machine for one flow, such as a purchase, a tutorial or a chain of popups, from an existing `MonoBehaviour` with its
  `destroyCancellationToken`, and leave the rest of the project as it is.
* **Another UI, and another way to load it.** The flow does not depend on either, see
  [What Is Up to You](#what-is-up-to-you).
* **Another container, or none.** See [Integrations](#integrations) and
  [Working Without a DI Framework](#working-without-a-di-framework).

### Testing a Flow

The states of the sample depend on interfaces, so the flow runs without a scene. A test container registers the same
services and states, and after them a fake loader for every view. The last registration wins:

```csharp
builder.RegisterInstance<IViewLoader<IHubView>>(new FakeViewLoader<IHubView>(new FakeHubView(script)));
```

The fake loader returns the fake view. The view completes its waits from the script, for example from a queue of
`HubAction` values, and records what it was asked to show. The test starts the entry point, lets the script play and
checks three things: what the views showed, what the services hold, and what `UniStateDebug.Dump()` says at the end. A
whole session with popups, a level, an error and the recovery from it takes less than a second this way.

Two things matter when such a test runs in the Unity Test Framework. An error that the flow reports with
`Debug.LogError()` fails the test, so a test of an error path expects the entry with `LogAssert.Expect()`, or registers
a state machine that records errors instead of logging them. And the snapshot covers the whole process: its `recent`
part also holds the events of the tests that ran before, and a flow that an earlier test left running is listed too.

An agent checks its own change in the same way: it adds the new state to the script and runs the flow, with nobody
looking at the screen. For the parts that need the real UI, a bot that presses the buttons and reads `Dump()` between
the steps always knows which state it is in. Such a bot has to know every state that waits for the player, or it stops
at the first one it does not know.

## API Details and Usage

### State

A state is a fundamental unit of logic in an application, often representing different screens or states, such as an
idle scene, main menu, popup, or a specific state of a popup.

#### State Creating

To create your custom state, you can inherit from `StateBase` or `StateBase<T>`. Use `StateBase<T>` if you need to pass
parameters to the state.

For highly customized states, you can manually implement the `IState<TPayload>` interface. However, in most
cases, `StateBase` will suffice.

```csharp

// Simple State Inheritance
public class FooState : StateBase
{
    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // State logic here
    }
}

// State with Parameters
public class FooStateWithPayload : StateBase<FooPayload>
{
    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // Get payload
        FooPayload payload = Payload; 
        
        // State logic with payload here
    }
}

//Custom State Implementation
public class CustomFooState : IState<MyParams>
{
    private MyParams _payload;
    private IStateTransitionFacade _transition;

    // The state machine calls both setters right after the state is created
    public void SetPayload(MyParams payload) => _payload = payload;

    public void SetTransitionFacade(IStateTransitionFacade transitionFacade) => _transition = transitionFacade;

    public async UniTask Initialize(CancellationToken token) 
    {
        // Initialization logic
    }

    public async UniTask<StateTransitionInfo> Execute(CancellationToken token) 
    {
        // Execution logic with _payload

        return _transition.GoToExit();
    }

    public async UniTask Exit(CancellationToken token)
    {
        // Exit logic
    }

    public void Dispose()
    {
        // Cleanup logic
    }
}

```

#### State Lifecycle

The lifecycle of a state consists of four stages, represented by the following methods:

1. **Initialize**
    - Prepares the state before `Execute()`, for example loads a prefab or subscribes to events. Whatever it acquires
      goes into [Disposables](#disposables) at once.
    - If it throws, the error is reported and `Execute()` runs anyway, see
      [State Machine Error Handling](#state-machine-error-handling).

2. **Execute**
    - The only method that must be overridden in `StateBase`. It contains the main logic of the state and remains active
      until it returns a result with a transition to another state. For example, a state displaying a popup might wait
      for button presses and handle the result here. See the [State Transitions](#state-transitions) section for more
      details.

3. **Exit**
    - Completes the state's work before the next state starts, such as closing the popup (e.g., playing a closing
      animation).
    - It is not called when the state machine is canceled, see [Cancellation Behavior](#cancellation-behavior), so
      nothing is released here: unsubscribing and unloading belong to [Disposables](#disposables).

4. **Dispose**
    - Cleans up resources. If you inherit from `StateBase`, this method does not need implementation.
    - **Note:** If you inherit state from StateBase, do not override the Dispose method. Use [Disposables](#disposables)
      instead.
    - The state machine calls it once after every visit, and nothing else does. A state is not `IDisposable`, because a
      DI container manages everything that is. Do not add this interface to your states.

#### State Transitions

The `Execute` method of a state should return a `StateTransitionInfo` object, which dictates the next actions of the
state machine. To simplify its generation, you can use the `Transition` property in `StateBase`. The possible transition
options are:

1. **GoTo**
    - Used to transition to another state. If the state contains a payload, it should be passed to `GoTo`.

2. **GoBack**
    - Returns to the previous state. If there is no previous state (the current state is the first), it will exit the
      state machine. See the [State Machine](#state-machine) section for more details.

3. **GoBackTo**
   - Returns to specified previous state, dropping all intermediate states from the [State Machine's History](#state-machine-history).
   - If specified state isn't found in the history, it will exit the state machine.
   - If multiple states with specified type are present in the history, the latest state will be selected.

4. **GoToExit**
    - Exits the current state machine. See the [State Machine](#state-machine) section for more details.

```csharp
public class ExampleState : StateBase
{
    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        var transition = await DoSomeAsyncLogic(token);

        switch (transition)
        {
            case TransitionExample.GoTo:
                return Transition.GoTo<FooState>();

            case TransitionExample.GoToWithPayload:
                var payload = 42;
                return Transition.GoTo<BarState, int>(payload);

            case TransitionExample.GoToAbstract:
                return Transition.GoTo<IFooState>();

            case TransitionExample.GoBack:
                return Transition.GoBack();

            case TransitionExample.GoBackTo:
                return Transition.GoBackTo<BarState>();

            case TransitionExample.GoToExit:
                return Transition.GoToExit();

            default:
                return Transition.GoToExit();
        }
    }

    private UniTask<TransitionExample> DoSomeAsyncLogic(CancellationToken token)
    {
        // Some logic here
        return UniTask.FromResult(TransitionExample.GoTo);
    }
}
```

#### Disposables

Disposables are a part of `StateBase` that allow users to tie `IDisposable` references and delegates to state's
lifetime, guaranteeing disposal and delegate execution on state's `Dispose`, without overriding the method.
This is the recommended way to clean up resources: `StateBase` releases every item exactly once, even when the same
instance is visited and disposed several times, as a singleton state is.

Disposal is exception-safe: if one of the registered disposables throws, the remaining ones are still disposed (in
reverse registration order), and the failure is reported to the state machine's `HandleError()` as
`StateMachineErrorType.StateDisposing` (multiple failures are combined into an `AggregateException`).

```csharp
// Available API
Disposables.Add(fooDisposable);
Disposables.Add(() => Unsubscribe());
Disposables.Add(fooDisposable, barDisposable);
Disposables.ThenAdd(fooDisposable).ThenAdd(barDisposable).ThenAdd(() => Unsubscribe());

// Example Usage
public class LoadingState : StateBase
{
    private readonly ILoadingScreenView _view;
    private CancellationTokenSource _loadingCts;

    public LoadingState(ILoadingScreenView view)
    {
        _view = view;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // State's disposable references
        _loadingCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        Disposables.Add(_loadingCts);

        // Handling of subscriptions with locality of behaviour
        _view.CancelClicked += OnCancelLoadingClicked;
        Disposables.Add(() => _view.CancelClicked -= OnCancelLoadingClicked);

        try
        {
            await _view.PretendToWork(_loadingCts.Token);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return Transition.GoBack();
        }

        return Transition.GoTo<NextState>();
    }
    
    private void OnCancelLoadingClicked()
    {
        _loadingCts.Cancel();
    }
}
```

#### State Behavior Attribute

It is possible to customize the behavior of a specific state using the `StateBehaviour` attribute.

This attribute has the following parameters:

- **ProhibitReturnToState** (default value: false): When enabled, this state cannot be returned to
  via `Transition.GoBack()`. The state with this attribute will be skipped, and control will return to the state before
  it. This behavior can be useful for states that represent 'loading', there is no point of returning to loading.

- **InitializeOnStateTransition** (default value: false): When enabled, the initialization of the state will begin
  before exiting the previous state. Technically, this means `Initialize()` of the state will be called before `Exit()`
  of the previous state. This behavior can be useful for seamless transitions in complex animations, where the state
  represents only part of the animation.

```csharp
[StateBehaviour(ProhibitReturnToState = true)]
public class FooState: StateBase
{
    //...
}

[StateBehaviour(InitializeOnStateTransition = true)]
public class BarState: StateBase
{
    //...
}

[StateBehaviour(InitializeOnStateTransition = true, ProhibitReturnToState = true)]
public class BazState: StateBase
{
    //...
}
```

The attribute also applies to a state that is requested through an interface or an abstract class, as in
`Transition.GoTo<IFooState>()`: it is read from the class that implements the requested type.

### State Machine

The state machine is the entry point into the framework, responsible for running states.

#### Creating a State Machine

You can work with the built-in `StateMachine` class or supply a custom implementation by either deriving from
`StateMachine` or implementing `IStateMachine`.
Custom interfaces that extend `IStateMachine` are fully supported and can be registered side-by-side.

```csharp
    public class StateMachineWithoutHistory : StateMachine
    {
        protected override int MaxHistorySize => 0;
    }
    
    public interface IBarMachine : IStateMachine
    {
        public void Bar();
    }
    
    public class BarMachine : StateMachine, IBarMachine
    {
       public void Bar()
       {
            Debug.Log("Bar");
       }
    }
```

#### Running a State Machine

To use a state machine, resolve it through its interface and invoke `Execute<TInitialState>(cancellationToken)` with the
desired entry state.

```csharp
await stateMachine.Execute<FooState>(cts.Token);

var payload = new BarPayload();
await stateMachine.Execute<BarState, BarPayload>(payload, cts.Token);
```

A state machine supports only one active execution flow.  
Calling `Execute()` again while the current run has not finished raises **`AlreadyExecutingException`** to prevent
concurrent execution.

You can determine whether the machine is already running by checking property **`IsExecuting`**.


#### Launching Nested State Machines

Any state can launch any number of nested state machines.  
Simply inject the machines through the state’s constructor, no additional action required.

```csharp
public class RootGameplayState : StateBase
{
    private readonly IStateMachine _uiMachine;
    private readonly IStateMachine _logicMachine;

    public RootGameplayState(IStateMachine uiMachine,
                             IStateMachine logicMachine)
    {
        _uiMachine = uiMachine;
        _logicMachine = logicMachine;
    }

    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // Run UI-related flow in parallel and stop it when this state is disposed
        var uiCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        Disposables.Add(uiCts);
        Disposables.Add(() => uiCts.Cancel());

        _uiMachine.Execute<UiRootState>(uiCts.Token).Forget();

        // Run logic and await completion
        await _logicMachine.Execute<LogicRootState>(token);

        return Transition.GoBack();
    }
}
```

A nested state machine does not stop on its own when the state that launched it finishes. Either await it, like
`_logicMachine`, or run it with a token that is canceled together with the state, like `_uiMachine`.


#### State Machine History

The state machine maintains a history of transitions between states, allowing for the use of `Transition.GoBack()`. The
size of this history can be customized by overriding the `StateMachine.MaxHistorySize` property (default value is
15). If more transitions occur than the history size, only the most recent transitions will be retained, with no
overhead or errors resulting from the limit.

Setting `MaxHistorySize = 0` disables the history, causing `Transition.GoBack()` to exit the state machine directly.

```csharp
public class StateMachineWithDisabledHistory : StateMachine
{
    protected override int MaxHistorySize => 0;
}
```

#### State Machine State Change Hook

Override `HandleStateChanged()` when a custom state machine needs to observe high-level state machine movement, for
example to report analytics, update debug UI, or build a lightweight execution trace.

```csharp
public class ObservedStateMachine : StateMachine
{
    protected override void HandleStateChanged(StateMachineStateChangedData changeData)
    {
        Debug.Log(
            $"{changeData.ChangeType}: " +
            $"{changeData.PreviousStateType?.Name ?? "None"} -> " +
            $"{changeData.CurrentStateType?.Name ?? "None"}");
    }
}
```

The hook receives `StateMachineStateChangedData` with the following data:

* `ChangeType` - `Started`, `Changed`, `Exited`, or `Canceled`.
* `PreviousStateType` and `CurrentStateType` - state types before and after the change. One side is `null` when the state
  machine starts or exits.
* `PreviousTransition` and `CurrentTransition` - transition metadata for the previous and current state.
* `RequestedTransition` - the transition returned by the state that caused this change.

`Started` is reported after the initial state's `Initialize()` completes and before its `Execute()` starts. `Changed` is
reported after the previous state has exited and disposed and after the current state has initialized. `Exited` is
reported after the last state has exited and disposed. `Canceled` is reported as the terminal event when execution is
canceled through the cancellation token passed to `Execute()`; in this case `CurrentStateType` is `null`,
`PreviousStateType` is the state that was active when cancellation was observed, and `RequestedTransition` is the last
transition returned by a state, or `null` if cancellation happened before the first `Execute()` completed (`Canceled`
may even be the only reported event if cancellation happens before `Started`). `PreviousStateType` is `null` as well if
the token was canceled before the state machine was started, because then no state was created.

`StateMachineStateChangedData` is a readonly value type and contains state types rather than state instances. This keeps
the hook lightweight and prevents observers from accidentally keeping disposed states alive. If the hook throws an
exception, the state machine reports it through `HandleError()` as `StateMachineErrorType.StateMachineFail` and still
performs cleanup.

#### State Machine Error Handling

##### General Error-Handling Principles

In UniState, state machine error handling can be customized to control how exceptions within states are processed. The
primary mechanism for this is the `HandleError()` method, which you can override in your custom state machine. This
method is called whenever an exception occurs, allowing you to define specific logic to handle errors.

By default, `HandleError()` writes every captured exception to the Unity Console via `UnityEngine.Debug.LogException`.
Override this method if you need custom logic for exceptions.

```csharp
public class BarStateMachine : StateMachine
{
    protected override void HandleError(StateMachineErrorData errorData)
    {
        // Custom logic here
    }
}
```

Exceptions are processed internally without propagating further. By default this means logging to the Unity Console
through `Debug.LogException`. `StateMachineErrorData` provides metadata related to exceptions, and
`StateMachineErrorData.State` may be `null` if `StateMachineErrorType` is set to `StateMachineFail`.
If a state or substate throws during `Dispose()`, the error is reported as `StateMachineErrorType.StateDisposing`.
Multiple substate dispose failures are reported as an `AggregateException`.

The only exception that is not routed to `HandleError()` is a genuine cancellation: an `OperationCanceledException`
observed while the token passed to `Execute()` is canceled. See
[Cancellation Behavior](#cancellation-behavior) for details. An `OperationCanceledException` raised while the machine's
token is *not* canceled (for example, one that leaked from a state's internal linked token source or a third-party
timeout) is treated as a regular error: it goes through `HandleError()` and the standard recovery flow instead of
silently stopping the machine.

To halt state machine execution after an exception, include a `throw` statement in `HandleError()`. The machine stops,
all created states are disposed, and the thrown exception propagates to the `await stateMachine.Execute()` caller, so
an aborted run is distinguishable from a normal exit. `HandleError()` is invoked once per error; an exception thrown
from `HandleError()` itself is not reported back into `HandleError()` again.
In the example provided, the state machine will terminate after encountering a second exception within the same state in a row.

```csharp
public class FooStateMachine : StateMachine
{
    private Type _lastErrorState;

    protected override void HandleError(StateMachineErrorData errorData)
    {
        var stateType = errorData.State?.GetType();

        if (stateType != null && _lastErrorState == stateType)
        {
            // Stop state machine execution and throw an exception out
            throw new Exception($"Second exception in same state.", errorData.Exception);
        }

        _lastErrorState = stateType;
    }
}
```

If an exception is encountered in a state’s `Initialize()` or `Exit()` methods, the state machine will continue working.
However, if an exception occurs in the state’s `Execute()` method, the state machine defaults to a
`GoBack()` operation, as though `Transition.GoBack()` were returned. You can override this behavior by customizing
`BuildRecoveryTransition`, which receives an `IStateTransitionFactory` to specify any desired transition for error
recovery.

When an exception occurs in `Execute()`, `HandleError` will be invoked first, followed by `BuildRecoveryTransition`.

```csharp
public class BarStateMachine : StateMachine
{
       // If exception occurs in the state in the Execute() method, the state machine will go to the ErrorPopupState.
       protected override StateTransitionInfo BuildRecoveryTransition(IStateTransitionFactory transitionFactory)
            => transitionFactory.CreateStateTransition<ErrorPopupState>();
}
```

Keep in mind that the default recovery can form a loop. When the previous state leads straight back to the state that
failed, and the failure happens before the first real `await`, the state machine goes back and fails again without ever
leaving the frame, and the game freezes. [Errors and Recovery](#errors-and-recovery) in the architecture guide shows a
state machine that ends such a flow.

A state that returns `null` from `Execute()` instead of a transition is handled the same way: `HandleError` receives
`StateMachineErrorType.StateExecuting` with an `InvalidOperationException` that names the state, and the recovery
transition follows.

##### Cancellation Behavior

Canceling the token passed to `Execute()` aborts the run:

* The active state's `Execute()` receives the cancellation through its token as usual.
* `Exit()` of the active state is **not** called - cancellation is an abortive shutdown, only `Dispose()` is guaranteed
  for every created state.
* No more states are created. If the active state does not react to the cancellation and still returns a transition, the
  transition is not followed. A state machine that is started with a canceled token does not create its first state.
* The `HandleStateChanged()` hook receives a terminal `Canceled` event.
* The `OperationCanceledException` propagates out of `Execute()` to the caller; it is not passed to `HandleError()`.

Keep in mind that if the machine was started with `Execute(...).Forget()`, UniTask silently swallows
`OperationCanceledException` by default, so nothing is logged when the flow is canceled - this is regular UniTask
behavior for canceled forgotten tasks.

##### State Machine Specific Exceptions

During the lifetime of UniState state machine may raise state-machine-specific exceptions:

* **`AlreadyExecutingException`** - derived from `InvalidOperationException`. Thrown when `Execute()` is called while the
  state machine is already executing, preventing a second concurrent run and indicating an incorrect lifecycle invocation.

* **`NoSubStatesException`** - derived from `InvalidOperationException`. Thrown by `DefaultCompositeState` if its
  `Execute()` method starts without any SubStates being present.

#### Debugging State Machines

`UniStateDebug.Dump()` returns a text snapshot of all state machines that are running right now. It is plain text, so it
suits a log, a debug menu, a bug report, the watch window of a debugger, or a coding assistant connected to the Unity
Editor.

```csharp
Debug.Log(UniStateDebug.Dump());
```

For the flow from the [Architecture Guide](#architecture-guide) the snapshot looks like this while the player is in the
second level:

```
AppRootState        Execute      32.6s
  LevelRootState    Execute      20.1s  back: HubRootState
    LevelPlayState  Execute       6.2s  back: LevelIntroState
recent:
   20.1s ago  HubRootState -> LevelRootState
   20.1s ago  start -> LevelIntroState
   18.6s ago  LevelIntroState -> LevelPlayState
   15.8s ago  LevelPlayState -> PausePopupState
   14.8s ago  PausePopupState -> SettingsPopupState
   13.0s ago  SettingsPopupState -> PausePopupState
   12.1s ago  PausePopupState -> LevelPlayState
   10.8s ago  LevelPlayState -> LevelResultState
   10.8s ago  start -> RewardChoiceState
    8.9s ago  RewardChoiceState -> exit
    7.6s ago  LevelResultState -> LevelIntroState
    6.2s ago  LevelIntroState -> LevelPlayState
```

The first part has one line for every running state machine:

* The current state. A nested state machine is indented under the state it was created for. Substates of a composite
  state are not listed.
* The phase, `Initialize`, `Execute` or `Exit`, and how long it has been running. A state that hangs in `Initialize` is
  visible here, although the [state change hook](#state-machine-state-change-hook) has not reported it yet.
* `back` - the state that `Transition.GoBack()` leads to. It is shown in the `Execute` phase and omitted when `GoBack()`
  would exit the state machine.

While a state machine moves from one state to the next, its line names both states:

```
LevelIntroState -> LevelPlayState  Exit          0.4s
```

`Exit` is the `Exit()` of the first state and `Initialize` is the `Initialize()` of the second one, so a transition that
hangs shows where it is going. State machines nested in either state stay under this line.

The `recent` part lists the latest 12 events of all state machines, the newest last:

* `start -> A` and `A -> B` - a state is about to be created. A transition is listed as soon as the state returns it.
* `A -> exit`, `A -> canceled` and `A -> failed` - the run ended: it exited, its token was canceled, or an exception
  stopped it. A run that ends in the middle of a transition is listed with both states, like `A -> B -> failed`.
* `StateExecuting in A: InvalidOperationException: Reward is not configured` - an error that was passed to
  `HandleError()`: its `StateMachineErrorType`, the state, and the type and the first message line of the exception.
  An error that has no state, for example when the next state cannot be created, names the transition instead:
  `StateMachineFail in A -> B: ...`.

After an error the `recent` part shows the error and the recovery that followed it:

```
    2.0s ago  StateExecuting in LevelPlayState: InvalidOperationException: Cell -1 is not on the board.
    2.0s ago  LevelPlayState -> LevelRecoveryState
    2.0s ago  LevelRecoveryState -> LevelPlayState
```

What to look for in a snapshot:

| The snapshot shows | What it means |
|--------------------|---------------|
| The last line of a tree is in `Execute` and its time keeps growing | That state is waiting: for the player, or for something that never completes |
| A line with two states, `A -> B`, that does not go away | The transition hangs in `Exit()` of `A` or in `Initialize()` of `B` |
| `StateMachineFail in A -> B` and `A -> B -> failed` in the `recent` part | `B` could not be created. Usually `B`, or something its constructor needs, is not registered |
| `StateExecuting in A`, then `A -> B` | `A` threw in `Execute()`, and the state machine recovered into `B` |
| The same error and the same transitions many times in a row | A recovery loop: the flow keeps returning to the state that fails |
| A tree is shorter than expected | A nested flow has ended, and its owner is doing something else |
| `No state machines are running.` | The flow has ended, or it was never started |
| `back: X` | Where `Transition.GoBack()` leads from the current state. Without it `GoBack()` ends the state machine |

A state is named by the type the transition asked for, so a state that is requested through an interface is listed
under the name of the interface. An error names the class of the state that threw.

A nested state machine is recognized when it is created together with its state, for example injected through the
constructor, and only for that instance of the state. A state machine that is created at another moment, such as one
resolved inside `Execute()` or one that belongs to a singleton, may be shown as a separate root or under the state that
was being created at that moment. A state machine that keeps running after its state is gone is shown as a separate
root.

A run stays in the snapshot until it ends. If a state waits for something that never completes and its token is never
canceled, its line stays there with a growing time.

State machines are tracked only in the Unity Editor and in development builds. In release builds the tracking is
compiled out, and `Dump()` returns a message that says so. In the Unity Editor the snapshot is cleared when Play Mode
starts and when it ends, because the state machines of a stopped session may never finish.

#### Built-in Support for DI Scopes

UniState natively supports sub-containers and sub-contexts available in modern DI frameworks.

A state machine uses the **container scope it is resolved from**:

* Resolved from the root container → its context is the root.
* Resolved from a child container → its context is that child, even if the state machine is registered in a parent
  container.

All states created by the machine - and every dependency those states request - are resolved through this context.
A state machine registered as a singleton gets its context once, when it is created.

To switch the context at runtime call **`SetResolver(ITypeResolver)`** with a resolver obtained from any container or sub-container:
```csharp
IObjectResolver container;
var newResolver = container.ToTypeResolver();

stateMachine.SetResolver(newResolver);
```

`SetResolver()` can be called at any time, including while the machine is executing: every state created after the
call, including a state that the machine returns to with `GoBack()`, is resolved through the new context, while states
that already exist keep the dependencies they were created with. If a state machine is created manually (without a DI
integration), `SetResolver()` must be called before `Execute()` - otherwise `Execute()` throws an
`InvalidOperationException`.

#### Custom Type Resolvers

While UniState provides `ITypeResolver` implementations for modern DI frameworks out of the box, you can create custom implementations, tailored to your needs

An example of `ITypeResolver` with automatic state bindings for Zenject/Extenject:
```csharp
public class ZenjectAutoBindTypeResolver : ITypeResolver
{
    ...

    public object Resolve(Type type)
    {
        if (!type.IsAbstract && !type.IsInterface && !_container.HasBinding(type))
        {
            _container.BindInterfacesAndSelfTo(type).AsTransient();
        }

        return _container.Resolve(type);
    }
}
```

If you do not have DI framework you have to implement ITypeResolver by your own by manually creating requested states and
state machines (see [Working Without a DI Framework](#working-without-a-di-framework)).

#### Working Without a DI Framework

UniState is engineered to integrate seamlessly with modern DI containers.  
However, if your project does not use a DI framework you can still adopt UniState by **supplying a manual implementation of `ITypeResolver`**.

An example of `ITypeResolver` without DI framework and state machine running:
```csharp
    public class CustomResolver : ITypeResolver
    {
        public object Resolve(Type type)
        {
            if (typeof(BarState) == type)
            {
                return new BarState();
            }

            if (typeof(FooState) == type)
            {
                return new FooState();
            }

            if (typeof(StateMachine) == type)
            {
                return new StateMachine();
            }

            throw new NotImplementedException();
        }
    }

    public class EntryPoint : MonoBehaviour
    {
        public async UniTask Run()
        {
            var resolver = new CustomResolver();
            var stateMachine = resolver.Resolve<StateMachine>();

            stateMachine.SetResolver(resolver);

            // The token is canceled when this component is destroyed
            await stateMachine.Execute<FooState>(destroyCancellationToken);
        }
    }
```

### Composite State

Composite State is essential for complex areas of an application likely to be worked on by multiple people
simultaneously. They consist of various independent sub states, each with its own logic. The Architecture Guide shows
when to use one, with a complete example, see
[Composite States for Independent Features](#composite-states-for-independent-features).

#### Creating a Composite State

To create a composite state, inherit from `CompositeStateBase` (or implement the `ICompositeState` interface for more
detailed control). You can also use the ready-made implementation `DefaultCompositeState` (see
the [Default Composite State](#default-composite-state) section). No additional actions are needed.

#### SubState

SubStates are states tied to a composite state, created and run simultaneously with it. To create a SubState, inherit
from `SubStateBase` or implement the `ISubState` interface for greater customization. When creating a sub state, specify
the parent composite state as a generic parameter, e.g., `FooSubState : SubStateBase<BarCompositeState>`. In all other
aspects, it functions like a regular state.

Sub states are linked to their composite state by the type used in the transition. `Transition.GoTo<TState>()` resolves
`ISubState<TState, TPayload>` from the container, so the generic parameter of `SubStateBase<T>` must match the type used
in `GoTo`. If you open a composite state through an interface (e.g. `Transition.GoTo<IFooState>()`), declare its sub
states with the same interface (`SubStateBase<IFooState>`); sub states declared with the concrete type
(`SubStateBase<FooCompositeState>`) will not be found in that case, and `DefaultCompositeState` will throw
`NoSubStatesException`.

#### Default Composite State

A ready-to-use implementation for a composite state that propagates `Initialize`, `Execute`, and `Exit` methods to all
SubStates within it. The result of the `Execute` method will be the transition returned by the first sub state to
complete its `Execute` method.

Once the first sub state completes, the remaining sub states are canceled through the token passed to their `Execute()`
and the composite state waits for all of them to finish before returning. This guarantees that `Exit()`/`Dispose()` of a
sub state never runs in parallel with its still-executing `Execute()`, even for sub states that do not react to
cancellation promptly.

Errors never disappear silently: if any sub state fails in `Initialize`, `Execute`, or `Exit`, the composite state still
waits for all remaining sub states to finish that phase, then rethrows the failure (multiple failures are combined into
an `AggregateException`) so it reaches the state machine's `HandleError()`. If one sub state completes `Execute`
successfully while another one fails, the error takes priority: the returned transition is discarded and the exception
is delivered to `HandleError()`, followed by the standard recovery flow.

If you use `DefaultCompositeState` and it is executed without any SubStates, its `Execute` method will throw
a `NoSubStatesException`.

To use `DefaultCompositeState`, simply inherit your composite state from it. Here's an example:
```csharp
internal class FooCompositeState : DefaultCompositeState
{
}

internal class BazSubState : SubStateBase<FooCompositeState>
{
}

internal class BarSubState : SubStateBase<FooCompositeState>
{
}
```

## Changelog

All notable changes are recorded in [CHANGELOG.md](https://github.com/bazyleu/UniState/blob/main/CHANGELOG.md): one section per release,
newest first, with unreleased changes collected on top. Breaking changes are marked explicitly there, and those that require code
changes on your side are explained in the [Upgrade Guide](#upgrade-guide) below.

## Upgrade Guide

### Upgrading from Versions <= 1.12.1

The API in the table is no longer in the package: the `Add*` extensions for Reflex, which were marked as obsolete in
1.9.1, and a helper that UniState itself did not use.

| Removed API                                                                         | Use Instead                                                                          |
|-------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------|
| Reflex `AddStateMachine(implementation, contract)`                                  | `RegisterStateMachine(implementation, contract)`                                     |
| Reflex `AddSingletonStateMachine(implementation, contract)`                         | `RegisterStateMachine(implementation, contract, Lifetime.Singleton)`                 |
| Reflex `AddState(state)` and `AddState(implementation, contract)`                   | `RegisterState` with the same arguments                                              |
| Reflex `AddSingletonState(state)` and `AddSingletonState(implementation, contract)` | `RegisterState` with the same arguments and `Lifetime.Singleton` at the end          |
| `StateTransitionInfoExtensions.CanBeAddedToHistory()`                               | `transition != null && transition.StateBehaviourData?.ProhibitReturnToState != true` |

A state is no longer `IDisposable`: `IExecutableState` declares `void Dispose()` itself. DI containers manage everything
that is `IDisposable`, and they did so with states. Zenject created an instance of every state bound with
`BindState<TState>()` when the container started and disposed it at the end, although no flow used it. Reflex kept every
visited state in memory until the container ended and then disposed it a second time.

States derived from `StateBase`, and states that implement `IState<T>` with a public `Dispose()`, need no changes. Check
these places:

* **Code that uses a state as `IDisposable`** no longer compiles. Replace `using` on a state, for example in a test, with
  a call of its `Dispose()`, `Disposables.Add(state)` with `Disposables.Add(state.Dispose)`, and
  `void IDisposable.Dispose()` with `public void Dispose()`. A check like `state is IDisposable` still compiles, but it
  is now `false`.
* **A state that adds `IDisposable` itself** compiles, and the container manages it as before. Remove the interface.
* **A flow that still runs when its container ends.** Only the state machine disposes states now. Reflex used to dispose
  the active state together with the container, and every container did so with a singleton state. Start the flow with a
  token that is canceled when the container ends, see [Cancellation Behavior](#cancellation-behavior).
* **The dependencies of states with Zenject** are created later, when the flow reaches the state. If a service that only
  states depend on has to work from the start of the container, bind it with `NonLazy()`. A missing dependency no longer
  stops the start of the container: it reaches `HandleError()` as `StateMachineErrorType.StateMachineFail`. To find it
  without playing the game, run `Edit > Zenject > Validate Current Scenes`.

### Upgrading from Versions < 1.12.0

Version 1.12.0 changes how the state machine treats `OperationCanceledException`.

Previously, *any* `OperationCanceledException` thrown from a state stopped the state machine as if it had been
canceled - even when the exception came from an unrelated token (an internal timeout, a linked token source, a
third-party API). `HandleError()` was not called, so such shutdowns were silent and easy to miss.

Starting with 1.12.0, only the state machine's own token (the one passed to `Execute()`) counts as cancellation:

* **Machine token canceled**: the run stops, the `HandleStateChanged()` hook receives a terminal `Canceled`
  notification, and `OperationCanceledException` propagates to the `Execute()` caller. See
  [Cancellation Behavior](#cancellation-behavior).
* **Any other `OperationCanceledException`** is handled like a regular state error: it is routed to `HandleError()`
  and the machine continues with the recovery transition (`GoBack()` by default, see
  [State Machine Error Handling](#state-machine-error-handling)).

Consider a state that guards a long operation with its own timeout:

```csharp
public class LoadingState : StateBase
{
    public override async UniTask<StateTransitionInfo> Execute(CancellationToken token)
    {
        // Internal timeout, linked to the state machine token
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));

        await LoadDataAsync(timeoutCts.Token);

        return Transition.GoTo<MenuState>();
    }
}
```

When the timeout fires, `LoadDataAsync` throws `OperationCanceledException` while the state machine token is still
alive:

* **Before 1.12.0**: the state machine silently stopped, exactly as if it had been canceled from outside.
* **1.12.0 and later**: `HandleError()` is called with `StateMachineErrorType.StateExecuting`, then the machine
  recovers via `BuildRecoveryTransition()` and keeps running.

If you relied on throwing `OperationCanceledException` from inside a state to stop the whole machine, cancel the
state machine token instead, or return `Transition.GoToExit()`.

Other behavioral changes in 1.12.0:

* Exceptions thrown from `Disposables` no longer prevent the remaining items from being disposed: everything is
  disposed, then the first error is rethrown (or an `AggregateException` if there were several).
* A failing substate no longer interrupts its siblings: all substates of a composite state complete `Initialize()`,
  `Execute()` and `Exit()`, and every collected error is reported instead of being lost.
* An exception thrown from `HandleError()` stops the machine and reaches the `Execute()` caller exactly once.

### Upgrading from Versions < 1.5.0

The 1.5.0 release removes several helper APIs and unifies state-machine usage. The table below lists each breaking
change and its direct replacement.

| Removed API                                                | Use Instead                                                                       | Notes                                             |
|------------------------------------------------------------|-----------------------------------------------------------------------------------|---------------------------------------------------|
| `StateMachineHelper`                                       | Inject the state machine directly via interface into the state and call `Execute` | Helper no longer required.                        |
| `StateMachineFactory`                                      | Inject the state machine directly via interface into the state and call `Execute` | Helper no longer required.                        |
| `IExecutableStateMachine`                                  | `IStateMachine`                                                                   | Single interface for all operations.              |
| `RegisterAbstractState` / `BindAbstractState` and variants | `RegisterState<TBase, TImpl>` / `BindState<TBase, TImpl>`                         | Same functionality without the *Abstract* prefix. |

1. **Register and inject state machines by the `IStateMachine` (or your own) interface.**
2. Replace factory/utility calls (`StateMachineHelper`, `StateMachineFactory`) with state machine interface injection.
3. Update container bindings to the two-parameter `RegisterState` / `BindState` overloads.
4. Remove references to `IExecutableStateMachine`, use `IStateMachine` everywhere.

## Integrations

UniState supports integrations with the most popular DI containers. If these frameworks are installed via UPM,
everything will work out of the box, and no additional actions are required.

### VContainer

GitHub: [VContainer](https://github.com/hadashiA/VContainer)

#### VContainer Preparation

If the VContainer is installed via UPM, you can skip this step and proceed to the [VContainer Usage](#vcontainer-usage)
section.
If the package is not installed via UPM, you need to manually add the `UNISTATE_VCONTAINER_SUPPORT` define symbol in
Scripting Define Symbols (Player Settings -> Player -> Scripting Define Symbols).

#### VContainer Usage

No extra setup is required - simply resolve the state machine from the DI container and invoke its Execute method.

```csharp
    public class GameEntryPoint : IStartable
    {
        private readonly IStateMachine _stateMachine;

        public GameEntryPoint(IStateMachine stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public void Start()
        {
            _stateMachine.Execute<StartGameState>(Application.exitCancellationToken).Forget();
        }
    }
```

#### VContainer Registering

All state machines, states and their dependencies should be registered in DI container.
For convenient registering of states and state machines, special extension methods are available.

Here's an example code:
```csharp
private void RegisterStates(IContainerBuilder builder)
{
      // Use these registering in general use
    
      builder.RegisterStateMachine<IStateMachine, BarStateMachine>();
      builder.RegisterState<BarState>();
      builder.RegisterState<IBarState, BarState>();
    
      // Singleton version of registering, not recommended in general use
      
      builder.RegisterStateMachine<IStateMachine, BarStateMachine>(Lifetime.Singleton);
      builder.RegisterState<BarState>(Lifetime.Singleton);
      builder.RegisterState<IBarState, BarState>(Lifetime.Singleton);
}
```
You can always skip the extensions and register directly if you need custom behavior.

### Zenject (Extenject)

GitHub: [Extenject](https://github.com/Mathijs-Bakker/Extenject) or [Zenject](https://github.com/modesttree/Zenject)

#### Zenject Preparation

If the Zenject / Extenject is installed via UPM, you can skip this step and proceed to
the [Zenject Usage](#zenject-usage) section.
If the package is not installed via UPM, you need to manually add the `UNISTATE_ZENJECT_SUPPORT` define symbol in
Scripting Define Symbols (Player Settings -> Player -> Scripting Define Symbols).

#### Zenject Usage

No extra setup is required - simply resolve the state machine from the DI container and invoke its Execute method.
Zenject calls `Initialize()` of an entry point that is bound with
`Container.BindInterfacesTo<GameEntryPoint>().AsSingle()`.

```csharp
    public class GameEntryPoint : IInitializable
    {
        private readonly IStateMachine _stateMachine;

        public GameEntryPoint(IStateMachine stateMachine)
        {
            _stateMachine = stateMachine;
        }

        public void Initialize()
        {
            _stateMachine.Execute<StartGameState>(Application.exitCancellationToken).Forget();
        }
    }
```

#### Zenject Registering

All state machines, states and their dependencies should be registered in DI container.
For convenient registering of states and state machines, special extension methods are available.

Here's an example code:
```csharp
private void BindStates(DiContainer container)
{
     // Use these bindings in general use
     
    container.BindStateMachine<IStateMachine, BarStateMachine>();
    container.BindState<BarState>();
    container.BindState<IBarState, BarState>();
    
    // Singleton version of bindings, not recommended in general use
    
    container.BindStateMachineAsSingle<IStateMachine, BarStateMachine>();
    container.BindStateAsSingle<BarState>();
    container.BindStateAsSingle<IBarState, BarState>();
}
```

A state is created when the flow reaches it, so a missing dependency of a state shows up only then. To check the states
bound with `BindState<BarState>()` and `BindStateAsSingle<BarState>()` without playing the game, run
`Edit > Zenject > Validate Current Scenes`.

### Reflex

GitHub: [Reflex](https://github.com/gustavopsantos/Reflex)

#### Reflex Preparation

Reflex 14.2.0 or higher is required. Older versions do not have a method that the registration helpers use, so the
package does not compile with them.

If Reflex is installed via UPM, you can skip the rest of this step and proceed directly to the
[Reflex Usage](#reflex-usage) section.

If Reflex is not installed via UPM, manually add the `UNISTATE_REFLEX_SUPPORT` define symbol to your Scripting Define
Symbols (Player Settings -> Player -> Scripting Define Symbols).

#### Reflex Usage

No additional setup is required after registering. Simply resolve the state machine from the Reflex DI container and
invoke its `Execute` method. Reflex disposes a singleton that it has created together with its container, and the
entry point uses that to cancel the game.

Here's an example:

```csharp
using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Examples.States;
using UniState;

namespace Examples.Infrastructure.Reflex
{
    public class DiceEntryPoint : IDisposable
    {
        private readonly IStateMachine _stateMachine;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        public DiceEntryPoint(IStateMachine stateMachine) =>  _stateMachine = stateMachine;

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
```

#### Reflex Registering

All state machines, states, and their dependencies should be registered in the DI container using Reflex's
`ContainerBuilder`. Special extension methods have been provided for convenient registration.

`RegisterState(typeof(MyState))` registers the state as itself and as all implemented interfaces.
Use the overload with `Lifetime.Singleton` when you need a singleton lifetime.
Use the two-parameter overload when you need to expose an additional abstract/base contract explicitly.

Here's example code demonstrating the available extension methods:

```csharp
using Reflex.Core;
using Reflex.Enums;
using UniState;

private void RegisterStates(ContainerBuilder builder)
{
    // Recommended usage for general cases

    builder.RegisterStateMachine(typeof(StateMachine), typeof(IStateMachine));
    builder.RegisterState(typeof(BarState));
    builder.RegisterState(typeof(BarState), typeof(BarBaseState));
    
    // Singleton version (use cautiously, not recommended in most cases)

    builder.RegisterStateMachine(typeof(StateMachine), typeof(IStateMachine), Lifetime.Singleton);
    builder.RegisterState(typeof(BarState), Lifetime.Singleton);
    builder.RegisterState(typeof(BarState), typeof(BarBaseState), Lifetime.Singleton);
}
```

## License

This library is under the MIT License. Full text is [here](https://github.com/bazyleu/UniState/blob/main/LICENSE).