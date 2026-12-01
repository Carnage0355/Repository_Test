\# TaskFlow — Programowanie zaawansowane



Aplikacja webowa ASP.NET Core służąca do zarządzania projektami, zadaniami inżynierskimi oraz komentarzami zespołu.



Projekt realizowany w ramach przedmiotu \*\*Programowanie zaawansowane (2026/2027)\*\* i rozwijany etapowo od konfiguracji repozytorium po pełną architekturę warstwową z bazą danych.



\## Technologie



\- .NET 10 (C#)

\- ASP.NET Core Web API (kontrolery oraz Minimal API)

\- Entity Framework Core 10 (Code First)

\- SQLite (`Microsoft.EntityFrameworkCore.Sqlite`)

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

&#x20; - `Controllers/` — kontroler API (`ProjectsController`) realizujący asynchroniczne operacje CRUD oraz zapytania LINQ z `AsNoTracking()`.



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



Warstwa `DTOs/` zawiera niemutowalne rekordy całkowicie odcięte od właściwości nawigacyjnych encji domenowych. Endpointy API zwracają wyłącznie obiekty DTO, co zapobiega cyklicznym referencjom podczas serializacji JSON i chroni wewnętrzną strukturę encji przed wyciekiem do kontraktu HTTP.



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



\## Uruchamianie



1\. Kompilacja rozwiązania z katalogu głównego repozytorium:



```bash

dotnet build "Zadanie 2/TaskFlow/TaskFlow.slnx"

```



2\. Uruchomienie aplikacji API:



```bash

dotnet run --project "Zadanie 2/TaskFlow/TaskFlow.Api"

```



Dostępne punkty końcowe po uruchomieniu:

\- `GET /health`: sprawdzenie statusu działania usługi.

\- `GET /api/projects`: pobranie listy projektów (z opcjonalnym parametrem `includeArchived`).

\- `GET /api/projects/{id}`: pobranie szczegółów projektu wraz z zadaniami i komentarzami.

\- `GET /api/projects/{id}/tasks`: filtrowanie zadań projektu według etapu prac (`stage`).

\- `POST /api/projects` oraz `POST /api/projects/{id}/tasks`: utworzenie nowego projektu lub zadania.

\- `PUT /api/projects/tasks/{taskId}`: aktualizacja danych i statusu zadania.

\- `DELETE /api/projects/{id}` oraz `DELETE /api/projects/tasks/{taskId}`: usunięcie projektu lub zadania.



\## Autorzy



\- Patryk Papiński



\## Organizacja pracy



Repozytorium wykorzystuje izolowane branche robocze (np. `feature/domain-model`, `feature/entity-framework-core-database`), logiczne commity oraz mechanizm Pull Request przed włączeniem zmian do gałęzi głównej `main`.



\## Status



Etap: Temat 3, czyli integracja z Entity Framework Core, baza danych SQLite, migracje oraz pełny zestaw asynchronicznych operacji CRUD.



\## Znane ograniczenia



\- Lokalny plik bazy SQLite nie jest przeznaczony do pracy współbieżnej pod dużym obciążeniem.

\- Brak mechanizmu uwierzytelniania i autoryzacji użytkowników na poziomie endpointów API.

