# Repository Guidelines

## Project Structure
The repository is a Unity project hosting the `com.bazyleu.unistate` UPM package. The shipped package lives in `Assets/UniState/` — `package.json`, `README.md` and `Runtime/`, with the core state machine in `Runtime/Core/` and the optional DI integrations (VContainer, Zenject, Reflex) in `Runtime/Integrations/`, each compiled under its `UNISTATE_*_SUPPORT` define. Everything else is not shipped to consumers: `Assets/UniStateTests/` (EditMode and PlayMode tests), `Assets/Benchmarks/`, `Assets/Examples/`, `Packages/` and `ProjectSettings/` of the host project, and the GitHub workflows.

## README
The README is `Assets/UniState/README.md`, so that it ships with the package. `README.md` in the repository root is a symbolic link to it, which GitHub follows on the repository page. Edit the file in the package. Where git has symbolic links turned off (`core.symlinks=false`, the usual setting on Windows), the root file is checked out as a one-line text file that holds the path. Leave that file as it is: other content committed there becomes the target of the link, and the `readme link` workflow fails.

## Context7
`context7.json` in the repository root tells [Context7](https://context7.com/bazyleu/unistate), a service that gives the documentation of libraries to coding agents, what to read: only `Assets/UniState`, which holds the README and the source of the package. Its `rules` are sent to an agent on top of every answer about UniState. They repeat the rules of the README in short form: change them together with the README, and keep each one within 255 characters, the limit of the [schema](https://context7.com/schema/context7.json).

## Changelog
`CHANGELOG.md` is the consumer-facing record of what changed, kept in loosely following style: a `## [Unreleased]` section on top, then one section per released version, newest first, each grouped into `### Added`, `### Changed`, `### Fixed` and `### Removed` (only the groups that apply, in that order). Sections carry no dates — the Git tag is the release record.

Update `[Unreleased]` in the same commit that makes the change, never as a follow-up:
- Write entries for what a consumer of the UPM package observes — public API, state machine and state lifecycle behavior, error handling, DI integrations, supported Unity version, required dependencies. Name public types and members in backticks.
- Prefix anything that can break a consumer's build or change behavior they rely on with `**BREAKING**:`. When the README gains an upgrade guide section for the change, point to it from the entry.
- Leave out internal-only churn (tests, benchmarks, examples, CI wiring, host project packages and settings, editor settings, formatting, README-only wording). Mention it only when it changes what ships — a raised minimum Unity version or a new integration does, a test Unity version bump does not.
- Use a sub-bullet list under an entry when one change has several facets worth spelling out; otherwise keep it to a single line.

Changes from Unreleased to specific release version would be done manually, do not edit it yourself. Do not edit any historical data in the CHANGELOG.md file.
