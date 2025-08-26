using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Controllers;
using TeknolojeSP.Services;
using TeknolojeSP.Enums;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore;
using System.Text;
using TeknolojeSP.Models;

namespace TeknolojeSP.Filters
{
    public class AuditActionFilter : IAsyncActionFilter
    {
        private readonly IAuditLogger _auditLogger;

        public AuditActionFilter(IAuditLogger auditLogger)
        {
            _auditLogger = auditLogger;
        }

        //public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        //{
        //    var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
        //    var entityType = descriptor?.ControllerName;

        //    var resultContext = await next();

        //    var action = descriptor?.ActionName?.ToLower() switch
        //    {
        //        var a when a.Contains("create") || context.HttpContext.Request.Method == "POST" => AuditAction.Create,
        //        var a when a.Contains("update") || context.HttpContext.Request.Method == "PUT" || context.HttpContext.Request.Method == "PATCH" => AuditAction.Update,
        //        var a when a.Contains("delete") || context.HttpContext.Request.Method == "DELETE" => AuditAction.Delete,
        //        _ => (AuditAction?)null
        //    };

        //    if (action.HasValue)
        //    {
        //        if (Enum.TryParse<EntityType>(entityType, out var parsedEntityType))
        //        {
        //            var dbContext = resultContext.HttpContext.RequestServices.GetService<AppDbContext>();

        //            var entries = dbContext.ChangeTracker.Entries()
        //                .Where(e =>
        //                    e.State == EntityState.Modified ||
        //                    e.State == EntityState.Added ||
        //                    e.State == EntityState.Deleted)
        //                .ToList();

        //            var changeSummaries = new List<string>();

        //            foreach (var entry in entries)
        //            {
        //                var entityName = entry.Entity.GetType().Name;
        //                var changes = new List<string>();

        //                foreach (var prop in entry.Properties)
        //                {
        //                    if (prop.Metadata.IsPrimaryKey()) continue;

        //                    var propertyName = prop.Metadata.Name;
        //                    var originalValue = prop.OriginalValue?.ToString();
        //                    var currentValue = prop.CurrentValue?.ToString();

        //                    switch (entry.State)
        //                    {
        //                        case EntityState.Added:
        //                            changes.Add($"{propertyName} set to '{currentValue}'");
        //                            break;

        //                        case EntityState.Deleted:
        //                            changes.Add($"{propertyName} was '{originalValue}' (deleted)");
        //                            break;

        //                        case EntityState.Modified:
        //                            if (originalValue != currentValue)
        //                            {
        //                                changes.Add($"{propertyName} changed from '{originalValue}' to '{currentValue}'");
        //                            }
        //                            break;
        //                    }
        //                }

        //                if (changes.Any())  
        //                {
        //                    var summary = $"[{entry.State}] {entityName}: {string.Join(", ", changes)}";
        //                    changeSummaries.Add(summary);
        //                }
        //            }

        //            var changeDetails = changeSummaries.Any()
        //                ? string.Join(" | ", changeSummaries)
        //                : $"Executed {descriptor.ControllerName}/{descriptor.ActionName} with no tracked entity changes.";

        //            await _auditLogger.LogAsync(
        //                action: action.Value,
        //                entityType: parsedEntityType,
        //                isSuccess: resultContext.Exception == null,
        //                details: changeDetails
        //            );
        //        }
        //    }
        //}

        //public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        //{
        //    var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
        //    var entityType = descriptor?.ControllerName;

        //    var action = descriptor?.ActionName?.ToLower() switch
        //    {
        //        var a when context.HttpContext.Request.Method == "GET" => AuditAction.View,
        //        var a when a.Contains("create") || context.HttpContext.Request.Method == "POST" => AuditAction.Create,
        //        var a when a.Contains("update") || context.HttpContext.Request.Method == "PUT" || context.HttpContext.Request.Method == "PATCH" => AuditAction.Update,
        //        var a when a.Contains("delete") || context.HttpContext.Request.Method == "DELETE" => AuditAction.Delete,
        //        _ => (AuditAction?)null
        //    };

        //    if (action.HasValue && Enum.TryParse<EntityType>(entityType, out var parsedEntityType))
        //    {
        //        var dbContext = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

        //        var entries = dbContext.ChangeTracker.Entries()
        //            .Where(e =>
        //                e.State == EntityState.Modified ||
        //                e.State == EntityState.Added ||
        //                e.State == EntityState.Deleted)
        //            .ToList();

        //        var resultContext = await next();

        //        var changeSummaries = new List<string>();

        //        foreach (var entry in entries)
        //        {
        //            var entityName = entry.Entity.GetType().Name;
        //            var changes = new List<string>();

        //            foreach (var prop in entry.Properties)
        //            {
        //                if (prop.Metadata.IsPrimaryKey()) continue;

        //                var propertyName = prop.Metadata.Name;
        //                var originalValue = prop.OriginalValue?.ToString();
        //                var currentValue = prop.CurrentValue?.ToString();

        //                switch (entry.State)
        //                {
        //                    case EntityState.Added:
        //                        changes.Add($"{propertyName} set to '{currentValue}'");
        //                        break;

        //                    case EntityState.Deleted:
        //                        changes.Add($"{propertyName} was '{originalValue}' (deleted)");
        //                        break;

        //                    case EntityState.Modified:
        //                        if (originalValue != currentValue)
        //                        {
        //                            changes.Add($"{propertyName} changed from '{originalValue}' to '{currentValue}'");
        //                        }
        //                        break;
        //                }
        //            }

        //            if (changes.Any())
        //            {
        //                var summary = $"[{entry.State}] {entityName}: {string.Join(", ", changes)}";
        //                changeSummaries.Add(summary);
        //            }
        //        }

        //        var changeDetails = changeSummaries.Any()
        //            ? string.Join(" | ", changeSummaries)
        //            : $"Executed {descriptor.ControllerName}/{descriptor.ActionName} with no tracked entity changes.";

        //        await _auditLogger.LogAsync(
        //            action: action.Value,
        //            entityType: parsedEntityType,
        //            isSuccess: resultContext.Exception == null,
        //            details: changeDetails
        //        );
        //    }
        //    else
        //    {
        //        await next();
        //    }
        //}

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var descriptor = context.ActionDescriptor as ControllerActionDescriptor;
            var entityType = descriptor?.ControllerName;

            var resultContext = await next();

            var method = context.HttpContext.Request.Method;
            var action = method switch
            {
                "GET" => AuditAction.View,
                "POST" => AuditAction.Create,
                "PUT" or "PATCH" => AuditAction.Update,
                "DELETE" => AuditAction.Delete,
                _ => (AuditAction?)null
            };

            if (action.HasValue && Enum.TryParse<EntityType>(entityType, out var parsedEntityType))
            {
                string changeDetails;

                // Only inspect state for non-GET (i.e., modifying) actions
                if (action != AuditAction.View)
                {
                    var dbContext = resultContext.HttpContext.RequestServices.GetService<AppDbContext>();

                    var entries = dbContext.ChangeTracker.Entries()
                        .Where(e =>
                            e.State == EntityState.Modified ||
                            e.State == EntityState.Added ||
                            e.State == EntityState.Deleted)
                        .ToList();

                    var changeSummaries = new List<string>();

                    foreach (var entry in entries)
                    {
                        var entityName = entry.Entity.GetType().Name;
                        var changes = new List<string>();

                        foreach (var prop in entry.Properties)
                        {
                            if (prop.Metadata.IsPrimaryKey()) continue;

                            var propertyName = prop.Metadata.Name;
                            var originalValue = prop.OriginalValue?.ToString();
                            var currentValue = prop.CurrentValue?.ToString();

                            switch (entry.State)
                            {
                                case EntityState.Added:
                                    changes.Add($"{propertyName} set to '{currentValue}'");
                                    break;

                                case EntityState.Deleted:
                                    changes.Add($"{propertyName} was '{originalValue}' (deleted)");
                                    break;

                                case EntityState.Modified:
                                    if (originalValue != currentValue)
                                    {
                                        changes.Add($"{propertyName} changed from '{originalValue}' to '{currentValue}'");
                                    }
                                    break;
                            }
                        }

                        if (changes.Any())
                        {
                            var summary = $"[{entry.State}] {entityName}: {string.Join(", ", changes)}";
                            changeSummaries.Add(summary);
                        }
                    }

                    changeDetails = changeSummaries.Any()
                        ? string.Join(" | ", changeSummaries)
                        : $"Executed {descriptor.ControllerName}/{descriptor.ActionName} with no tracked entity changes.";
                }
                else
                {
                    changeDetails = $"Viewed {descriptor.ControllerName}/{descriptor.ActionName}";
                }

                await _auditLogger.LogAsync(
                    action: action.Value,
                    entityType: parsedEntityType,
                    isSuccess: resultContext.Exception == null,
                    details: changeDetails
                );
            }
        }

    }
}