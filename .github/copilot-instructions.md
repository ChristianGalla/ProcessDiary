# ProcessDiary - GitHub Copilot Instructions

## Documentation

- Read `README.md` before making changes to understand the product and the documented developer workflow.
- Keep this file limited to instructions that are relevant only to AI agents.
- Put shared project, product, architecture, setup, and developer information in `README.md`; remove duplicate information from this file rather than maintaining it in both places.

## Privacy Rules

If a feature could weaken the privacy guarantees documented in `README.md`, favor user control and transparency.  
Do not implement cloud features unless explicitly requested.

## Technology

Follow the technology and target framework documented in `README.md` and the solution. Avoid unnecessary dependencies.

## Architecture

Keep business logic out of code-behind, and keep ViewModels independent of platform capture APIs.

## Coding Guidelines

Follow the architecture documented in `README.md` while applying these constraints.

Prefer: async/await, dependency injection, immutable DTOs, cancellation tokens, nullable reference types.  
Avoid: static service classes, service locators, blocking calls, async void (except UI events).

## MVVM

- All screens use MVVM with ObservableObject, RelayCommand, AsyncRelayCommand.
- Views never access repositories; they talk to ViewModels only.

## Logging

Never emit sensitive user data to logs.

## User Experience

Professional, lightweight, transparent, trustworthy. Avoid technical jargon.  
Use: Activity, Timeline, Session, Screenshot, Application, Diary.  
Avoid: Tracking target, Monitoring victim, Surveillance, Spy mode, gamer-only terminology.

## Testing

- Unit tests for domain logic
- Integration tests for repositories
- UI tests when practical
- Business rules must be testable without WinUI

## Copilot Guidance

- Favor clarity over cleverness and composition over inheritance.
- Keep classes small and focused.
- Maintain strict separation between UI and infrastructure.
- Each class, record, interface, and enum must have its own file, named after the type.

## Task Management

When implementing a plan file, always mark completed tasks directly as completed in the plan's task table (Completed column and Date) as each task is finished.

## Commit Messages

Use Conventional Commits for all commit messages: `<type>(<optional scope>): <description>`, with types such as `feat`, `fix`, `docs`, `style`, `refactor`, `test`, `chore`, `build`, `ci`, `perf`, and `revert`. Use `!` or a `BREAKING CHANGE:` footer for breaking changes.

## GitHub Actions Workflow
- For GitHub Actions workflow linting, prefer an official action or Docker-backed `uses:` reference with a semantic version tag that Dependabot can update, avoiding digest-pinned `run` commands and high-maintenance image hashes.
