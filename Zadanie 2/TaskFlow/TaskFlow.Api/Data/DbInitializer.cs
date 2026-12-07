using Microsoft.EntityFrameworkCore;
using TaskFlow.Api.Domain.Entities;
using TaskFlow.Api.Domain.Enums;

namespace TaskFlow.Api.Data;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<TaskFlowDbContext>();

        await context.Database.MigrateAsync();

        if (await context.Projects.AnyAsync())
        {
            return;
        }

        var coreProject = new Project
        {
            Id = Guid.Parse("{19F419C7-7A01-4F72-9FC1-52CECE898CBD}"),
            Code = "TF-CORE",
            Name = "TaskFlow Platforma API",
            Summary = "Główny moduł backendowy do zarządzania zadaniami inżynierskimi.",
            TargetReleaseDate = new DateOnly(2027, 1, 15),
            IsArchived = false
        };

        var mobileProject = new Project
        {
            Id = Guid.Parse("{A840E058-D556-4F8C-BB2D-0CD246A1FD1C}"),
            Code = "TF-MOB",
            Name = "TaskFlow Klient Mobilny",
            Summary = null,
            TargetReleaseDate = null,
            IsArchived = false
        };

        var task1 = new TaskItem
        {
            Id = Guid.Parse("{85866099-32D2-44E2-9D0E-858A3C98F6EC}"),
            ReferenceNumber = 101,
            Title = "Konfiguracja Entity Framework Core i SQLite",
            AcceptanceCriteria = "Utworzony DbContext, migracja InitialCreate oraz działający CRUD.",
            Stage = WorkStage.Completed,
            Priority = TaskPriority.High,
            AssigneeHandle = "@patryk",
            EstimatedHours = 4.5m,
            ProjectId = coreProject.Id
        };

        var task2 = new TaskItem
        {
            Id = Guid.Parse("{0CFF3DB5-EC5F-42C9-83DE-90F64DC14BF7}"),
            ReferenceNumber = 102,
            Title = "Implementacja zapytań LINQ z AsNoTracking",
            AcceptanceCriteria = "Endpointy GET korzystają z asynchronicznego LINQ bez śledzenia zmian.",
            Stage = WorkStage.InProgress,
            Priority = TaskPriority.Critical,
            AssigneeHandle = "@patryk",
            EstimatedHours = 3.0m,
            ProjectId = coreProject.Id
        };

        var task3 = new TaskItem
        {
            Id = Guid.Parse("{CAE9C50A-7622-4FAC-95D1-A5C5428F1E94}"),
            ReferenceNumber = 103,
            Title = "Przygotowanie widoków powiadomień push",
            AcceptanceCriteria = null,
            Stage = WorkStage.Backlog,
            Priority = TaskPriority.Normal,
            AssigneeHandle = null,
            EstimatedHours = null,
            ProjectId = mobileProject.Id
        };

        var comment1 = new Comment
        {
            Id = Guid.Parse("{1BD280B3-C9C0-4259-A127-8AE91753E209}"),
            Body = "Schemat tabel oraz klucze obce zostały zweryfikowane.",
            AuthorHandle = "@patryk",
            IsInternalNote = false,
            TaskItemId = task1.Id
        };

        var comment2 = new Comment
        {
            Id = Guid.Parse("{5833C926-84DC-442E-8124-8D307664BB41}"),
            Body = "Pamiętać o dodaniu indeksów dla często filtrowanych kolumn.",
            AuthorHandle = "@reviewer",
            IsInternalNote = true,
            TaskItemId = task2.Id
        };

        context.Projects.AddRange(coreProject, mobileProject);
        context.Tasks.AddRange(task1, task2, task3);
        context.Comments.AddRange(comment1, comment2);

        await context.SaveChangesAsync();
    }
}