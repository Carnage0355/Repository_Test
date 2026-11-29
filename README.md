\# TaskFlow — Programowanie zaawansowane



Aplikacja webowa ASP.NET Core służąca do zarządzania projektami, zadaniami inżynierskimi oraz komentarzami zespołu.



Projekt realizowany w ramach przedmiotu \*\*Programowanie zaawansowane (2026/2027)\*\* i rozwijany etapowo od konfiguracji repozytorium po pełną architekturę warstwową z bazą danych.



\## Technologie



\- .NET 10 (C#)

\- ASP.NET Core Web API (kontrolery oraz Minimal API)

\- Git i GitHub

\- Terminal (CMD / Git Bash)

\- Mermaid (diagram modelu domenowego)



\## Wymagania środowiskowe



\- System operacyjny Windows

\- .NET 10.0 SDK

\- Visual Studio 2026

\- Git oraz terminal



\## Struktura repozytorium i projektu



\- "Zadanie 1/" — pliki konfiguracyjne i ćwiczeniowe z Tematu 1.

\- "Zadanie 2/TaskFlow/" — rozwiązanie `.NET` (`TaskFlow.slnx`) z projektem `TaskFlow.Api`:

&#x20; - "Domain/Entities/" — encje domenowe (`Project`, `TaskItem`, `Comment`) przygotowane pod integrację z Entity Framework Core.

&#x20; - "Domain/Enums/" — typy wyliczeniowe domeny (`WorkStage`, `TaskPriority`).

&#x20; - "DTOs/" — niemutowalne rekordy DTO (`ProjectBoardDto`, `TaskItemDto`, `CommentDto`, `CreateTaskItemRequest`) odseparowane od modelu domenowego.

&#x20; - "Controllers/" — kontroler API (`ProjectsController`) mapujący encje na obiekty DTO.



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



1\. \*\*Project 1 -> N TaskItem:\*\* Jeden projekt może zawierać wiele zadań. Relacja jest zrealizowana za pomocą klucza obcego "TaskItem.ProjectId", właściwości nawigacyjnej "TaskItem.Project" oraz kolekcji "Project.Tasks".

2\. \*\*TaskItem 1 -> N Comment:\*\* Jedno zadanie może posiadać wiele komentarzy. Relacja jest zrealizowana przez klucz obcy "Comment.TaskItemId", właściwość nawigacyjną "Comment.TaskItem" oraz kolekcję "TaskItem.Comments".



\### Świadome użycie typów "nullable"



W projekcie włączono `<Nullable>enable</Nullable>`. Pola wymagane biznesowo oznaczono modyfikatorem "required", natomiast typy dopuszczające wartość "null" zastosowano wyłącznie tam, gdzie wynika to z logiki domenowej:

\- "Project.Summary" oraz "Project.TargetReleaseDate": projekty ciągłe lub wewnętrzne mogą powstać bez szczegółowego opisu i z góry ustalonej daty wydania.

\- "TaskItem.AcceptanceCriteria": drobne poprawki techniczne nie zawsze wymagają formalnych kryteriów akceptacji.

\- "TaskItem.AssigneeHandle" oraz "TaskItem.EstimatedHours": nowe zadanie w etapie "Backlog" może nie mieć jeszcze przypisanego wykonawcy ani wyceny czasowej.

\- "Comment.EditedAtUtc": przyjmuje wartość "null" do momentu pierwszej edycji opublikowanego komentarza.



\### Separacja DTO od encji



Warstwa "DTOs/" zawiera niemutowalne rekordy całkowicie odcięte od właściwości nawigacyjnych encji domenowych. Endpointy API zwracają wyłącznie obiekty DTO, co zapobiega cyklicznym referencjom podczas serializacji JSON i chroni wewnętrzną strukturę encji przed wyciekiem do kontraktu HTTP.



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

\- "GET /health": sprawdzenie statusu działania usługi.

\- "GET /api/projects/sample-board": pobranie przykładowej tablicy projektu zmapowanej do struktury DTO.



\## Autorzy



\- Patryk Papiński



\## Organizacja pracy



Repozytorium wykorzystuje izolowane branche robocze, na przykład "feature/domain-model", logiczne commity oraz mechanizm Pull Request przed włączeniem zmian do gałęzi głównej "main".



\## Status



Etap: Temat 2, czyli szkielet aplikacji ASP.NET Core, model domenowy oraz warstwa DTO.



\## Znane ograniczenia



\- Brak podłączonej bazy danych i kontekstu Entity Framework Core. Endpoint `GET /api/projects/sample-board` operuje obecnie na danych przykładowych tworzonych w pamięci, a integracja z bazą danych jest zaplanowana na kolejny etap.

\- Brak pełnych operacji zapisu i edycji danych przez metody POST, PUT oraz DELETE.

