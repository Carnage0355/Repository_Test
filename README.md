\# TaskFlow — Programowanie zaawansowane



Aplikacja webowa ASP.NET Core służąca do zarządzania projektami, zadaniami inżynierskimi oraz komentarzami zespołu.



Projekt realizowany w ramach przedmiotu \*\*Programowanie zaawansowane (2026/2027)\*\* i rozwijany etapowo od konfiguracji repozytorium po pełną architekturę warstwową z bazą danych, wstrzykiwaniem zależności oraz kompletnym interfejsem REST API.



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

&#x20; - `DTOs/` — niemutowalne rekordy DTO dla projektów i tablic (`BoardDtos.cs`: `ProjectSummaryDto`, `ProjectBoardDto`, `TaskItemDto`, `CommentDto`, `CreateProjectRequest`, `CreateTaskItemRequest`, `UpdateTaskItemRequest`) oraz szczegółów zadań (`TaskDtos.cs`: `CreateTaskRequest`, `TaskDetailsDto`) odseparowane od encji.

&#x20; - `Services/` — warstwa logiki biznesowej podzielona według odpowiedzialności:

&#x20;   - `Abstractions/` — interfejsy usług (`IProjectBoardService`, `ITaskWorkflowService`).

&#x20;   - `Implementations/` — implementacje usług (`ProjectBoardService`, `TaskWorkflowService`).

&#x20;   - `Results/` — obiekt wyniku domenowego (`ServiceResult`, `ServiceResult<T>`, `ServiceError`, `ServiceErrorType`).

&#x20;   - `Strategies/` — strategie walidacji przejść etapów (`IStageTransitionStrategy`, `ActiveWorkStageStrategy`, `VerificationStageStrategy`).

&#x20; - `Controllers/` — cienkie kontrolery API (`ProjectsController`, `TasksController`) przyjmujące zależności przez konstruktor i mapujące wyniki z warstwy usług na kody odpowiedzi HTTP.

&#x20; - `Endpoints/` — porównawcza implementacja operacji na zasobie zadań w stylu Minimal API (`TasksMinimalEndpoints`).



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

2\. \*\*TaskItem 1 -> N Comment:\*\* Jedno zadanie może posiadać wiele komentarzy. Relacja jest zrealizowana przez klucz obcy `Comment.TaskItemId`, właściwość nawigacyjną `Comment.TaskItem` oraz kolekcję `TaskItem.Comments`.



\### Świadome użycie typów `nullable`



W projekcie włączono `<Nullable>enable</Nullable>`. Pola wymagane biznesowo oznaczono modyfikatorem `required`, natomiast typy dopuszczające wartość `null` zastosowano wyłącznie tam, gdzie wynika to z logiki domenowej:

\- `Project.Summary` oraz `Project.TargetReleaseDate`: projekty ciągłe lub wewnętrzne mogą powstać bez szczegółowego opisu i z góry ustalonej daty wydania.

\- `TaskItem.AcceptanceCriteria`: drobne poprawki techniczne nie zawsze wymagają formalnych kryteriów akceptacji.

\- `TaskItem.AssigneeHandle` oraz `TaskItem.EstimatedHours`: nowe zadanie w etapie `Backlog` może nie mieć jeszcze przypisanego wykonawcy ani wyceny czasowej.

\- `Comment.EditedAtUtc`: przyjmuje wartość `null` do momentu pierwszej edycji opublikowanego komentarza.



\### Separacja DTO od encji



Warstwa `DTOs/` zawiera niemutowalne rekordy całkowicie odcięte od właściwości nawigacyjnych encji domenowych. Endpointy API zwracają wyłącznie obiekty DTO (`ProjectSummaryDto`, `ProjectBoardDto`, `TaskItemDto`, `TaskDetailsDto`, `CommentDto`), co zapobiega cyklicznym referencjom podczas serializacji JSON i chroni wewnętrzną strukturę encji przed wyciekiem do kontraktu HTTP.



\## Baza danych



\### Używana technologia

\- \*\*Entity Framework Core 10\*\* w podejściu Code First.

\- Provider bazodanowy \*\*SQLite\*\* (`Microsoft.EntityFrameworkCore.Sqlite`), zapewniający obsługę relacji, kluczy obcych oraz migracji bez konieczności instalacji zewnętrznego serwera bazodanowego.



\### Sposób konfiguracji

\- Plik `appsettings.json` zawiera wyłącznie pusty szablon sekcji `ConnectionStrings:TaskFlowDb` bez haseł ani sekretów.

\- Lokalny ciąg połączenia przechowywany jest w mechanizmie \*\*User Secrets\*\*:

&#x20; ```bash

&#x20; dotnet user-secrets set "ConnectionStrings:TaskFlowDb" "Data Source=taskflow.db" --project "Zadanie 2/TaskFlow/TaskFlow.Api"

&#x20; ```

\- Pliki lokalnej bazy danych (`\*.db`, `\*.db-shm`, `\*.db-wal`) są wykluczone z repozytorium przez plik `.gitignore`.



\### Sposób wykonania migracji

Nową migrację opisującą zmiany w modelu domenowym generuje się poleceniem:

```bash

dotnet ef migrations add InitialCreate --project "Zadanie 2/TaskFlow/TaskFlow.Api" --output-dir Data/Migrations

```



\### Sposób utworzenia bazy

Baza danych oraz tabele odtwarzane są z migracji zapisanych w repozytorium poleceniem:

```bash

dotnet ef database update --project "Zadanie 2/TaskFlow/TaskFlow.Api"

```

Dodatkowo przy starcie aplikacji klasa `DbInitializer` automatycznie uruchamia oczekujące migracje oraz wypełnia pustą bazę przykładowymi danymi testowymi.



\### Podstawowe encje i relacje

\- `Projects`: przechowuje projekty wraz z unikalnym indeksem na kolumnie `Code`.

\- `Tasks`: przechowuje zadania przypisane do projektów poprzez klucz obcy `ProjectId` w relacji jeden do wielu z kaskadowym usuwaniem.

\- `Comments`: przechowuje komentarze przypisane do zadań poprzez klucz obcy `TaskItemId` w relacji jeden do wielu z kaskadowym usuwaniem.



\### Ograniczenia

\- Baza SQLite zapisywana jest w lokalnym pliku na dysku i służy do pracy jednostanowiskowej oraz demonstracji warstwy persystencji.

\- Brak mechanizmu uwierzytelniania i autoryzacji użytkowników na poziomie endpointów API.



\## Architektura i dependency injection



\### Rola warstwy usług

Warstwa `Services/` oddziela logikę biznesową oraz dostęp do `TaskFlowDbContext` od warstwy prezentacji HTTP (`ProjectsController`, `TasksController` oraz `TasksMinimalEndpoints`). Kontrolery i endpointy pełnią rolę cienkich adapterów: przyjmują żądania HTTP, przekazują je do odpowiedniego serwisu poprzez \*Constructor Injection\* i mapują obiekt `ServiceResult<T>` na właściwy kod odpowiedzi (`200`, `201`, `204`, `400`, `404`, `409`), nie wykonując żadnych zapytań LINQ ani operacji na kontekście bazy.



\### Główne interfejsy (SRP i DIP)

\- `IProjectBoardService` (`ProjectBoardService`): obsługuje katalog projektów, projekcję tablicy projektu, walidację unikalności kodu projektu oraz regułę biznesową blokującą usunięcie projektów posiadających aktywne zadania (`InProgress`, `CodeReview`).

\- `ITaskWorkflowService` (`TaskWorkflowService`): zarządza zadaniami globalnie oraz w ramach projektu, automatycznie nadaje kolejne numery referencyjne (`ReferenceNumber`), chroni zarchiwizowane projekty przed modyfikacją oraz deleguje walidację przejść między etapami do strategii.

\- `IStageTransitionStrategy`: kontrakt reguł gotowości zadania przy zmianie etapu tablicy (`WorkStage`).



\### Lifetime usług w kontenerze DI

\- \*\*`Scoped`\*\* (`IProjectBoardService`, `ITaskWorkflowService`): cykl życia powiązany z pojedynczym żądaniem HTTP, zgodny z domyślnym cyklem życia wstrzykiwanego `TaskFlowDbContext` (zapobiega błędowi \*Captive Dependency\* i zapewnia spójność jednostki pracy).

\- \*\*`Singleton`\*\* (`ActiveWorkStageStrategy`, `VerificationStageStrategy`): implementacje strategii są całkowicie bezstanowe i operują wyłącznie na przekazywanych parametrach, dzięki czemu jedna współdzielona instancja bezpiecznie obsługuje wszystkie żądania.



\### Zastosowane wzorce projektowe

\- \*\*Strategy (`IStageTransitionStrategy

