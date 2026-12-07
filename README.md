\# TaskFlow — Programowanie zaawansowane



Aplikacja webowa ASP.NET Core służąca do zarządzania projektami, zadaniami inżynierskimi oraz komentarzami zespołu.



Projekt realizowany w ramach przedmiotu \*\*Programowanie zaawansowane (2026/2027)\*\* i rozwijany etapowo od konfiguracji repozytorium po pełną architekturę warstwową z bazą danych oraz wstrzykiwaniem zależności.



\## Technologie



\- .NET 10 (C#)

\- ASP.NET Core Web API (kontrolery oraz Minimal API)

\- Entity Framework Core 10 (Code First)

\- SQLite (`Microsoft.EntityFrameworkCore.Sqlite`)

\- Wbudowany kontener Dependency Injection (`Microsoft.Extensions.DependencyInjection`)

\- Git i GitHub

\- Terminal (CMD / Git Bash)

\- Mermaid (diagram modelu domenowego)



\## Wymagania środowiskowe



\- System operacyjny Windows

\- .NET 10.0 SDK

\- Visual Studio 2026

\- Git oraz terminal



\## Struktura repozytorium i projektu



\- `Zadanie 1/` — pliki konfiguracyjne i ćwiczeniowe z Tematu 1.

\- `Zadanie 2/TaskFlow/` — rozwiązanie `.NET` (`TaskFlow.slnx`) z projektem `TaskFlow.Api`:

&#x20; - `Data/` — kontekst bazy danych (`TaskFlowDbContext`), inicjalizator danych testowych (`DbInitializer`) oraz migracje EF Core (`Migrations/`).

&#x20; - `Domain/Entities/` — encje domenowe (`Project`, `TaskItem`, `Comment`) zmapowane na tabele bazy danych.

&#x20; - `Domain/Enums/` — typy wyliczeniowe domeny (`WorkStage`, `TaskPriority`).

&#x20; - `DTOs/` — niemutowalne rekordy DTO (`ProjectSummaryDto`, `ProjectBoardDto`, `TaskItemDto`, `CommentDto`, `CreateProjectRequest`, `CreateTaskItemRequest`, `UpdateTaskItemRequest`) odseparowane od encji.

&#x20; - `Services/` — warstwa logiki biznesowej podzielona według odpowiedzialności:

&#x20;   - `Abstractions/` — interfejsy usług (`IProjectBoardService`, `ITaskWorkflowService`).

&#x20;   - `Implementations/` — implementacje usług (`ProjectBoardService`, `TaskWorkflowService`).

&#x20;   - `Results/` — obiekt wyniku domenowego (`ServiceResult`, `ServiceResult<T>`, `ServiceError`, `ServiceErrorType`).

&#x20;   - `Strategies/` — strategie walidacji przejść etapów (`IStageTransitionStrategy`, `ActiveWorkStageStrategy`, `VerificationStageStrategy`).

&#x20; - `Controllers/` — cienki kontroler API (`ProjectsController`) przyjmujący zależności przez konstruktor i mapujący wyniki z warstwy usług na kody odpowiedzi HTTP.



\### Diagram modelu domenowego



```mermaid

classDiagram

&#x20;   direction LR



&#x20;   class Project {

&#x20;       +Guid Id

&#x20;       +string Code

&#x20;       +string Name

&#x20;       +string? Summary

&#x20;       +DateOnly? TargetReleaseDate

&#x20;       +bool IsArchived

&#x20;       +DateTimeOffset CreatedAtUtc

&#x20;       +ICollection\~TaskItem\~ Tasks

&#x20;   }



&#x20;   class TaskItem {

&#x20;       +Guid Id

&#x20;       +int ReferenceNumber

&#x20;       +string Title

&#x20;       +string? AcceptanceCriteria

&#x20;       +WorkStage Stage

&#x20;       +TaskPriority Priority

&#x20;       +string? AssigneeHandle

&#x20;       +decimal? EstimatedHours

&#x20;       +DateTimeOffset CreatedAtUtc

&#x20;       +Guid ProjectId

&#x20;       +Project Project

&#x20;       +ICollection\~Comment\~ Comments

&#x20;   }



&#x20;   class Comment {

&#x20;       +Guid Id

&#x20;       +string Body

&#x20;       +string AuthorHandle

&#x20;       +bool IsInternalNote

&#x20;       +DateTimeOffset PostedAtUtc

&#x20;       +DateTimeOffset? EditedAtUtc

&#x20;       +Guid TaskItemId

&#x20;       +TaskItem TaskItem

&#x20;   }



&#x20;   class WorkStage {

&#x20;       <<enumeration>>

&#x20;       Backlog

&#x20;       InProgress

&#x20;       CodeReview

&#x20;       Blocked

&#x20;       Completed

&#x20;   }



&#x20;   class TaskPriority {

&#x20;       <<enumeration>>

&#x20;       Low

&#x20;       Normal

&#x20;       High

&#x20;       Critical

&#x20;   }



&#x20;   Project "1" --> "N" TaskItem : "zawiera"

&#x20;   TaskItem "1" --> "N" Comment : "posiada"

&#x20;   TaskItem --> WorkStage : "etap"

&#x20;   TaskItem --> TaskPriority : "priorytet"

```



\### Opis encji i relacji



1\. \*\*Project 1 -> N TaskItem:\*\* Jeden projekt może zawierać wiele zadań. Relacja jest zrealizowana za pomocą klucza obcego `TaskItem.ProjectId`, właściwości nawigacyjnej `TaskItem.Project` oraz kolekcji `Project.Tasks`.

2\. \*\*TaskItem 1 -> N Comment:\*\* Jedno zadanie może posiadać wiele komentarzy. Relacja jest zrealizowana przez

