using System.Text.Json;
using Erp101.Application.Abstractions.Auditing;
using Erp101.Application.Common.Pagination;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence.Auditing;

/// <summary>
/// Filters and pages <c>audit_log</c> in the database, newest first (index on <c>at</c>), then names the users of the page and,
/// for rows that do not hold the record's name (an update keeps only the changed columns), finds it in the record's earlier rows.
/// </summary>
internal sealed class AuditLogReader(ApplicationDbContext db) : IAuditLogReader
{
    /// <summary>The columns that name a record, in order of preference.</summary>
    private static readonly string[] NameFields = ["name", "title", "code", "number", "label"];

    public async Task<PagedList<AuditLogItem>> SearchAsync(AuditLogSearch search, PageRequest page, CancellationToken cancellationToken)
    {
        var rows = Filtered(search);

        var total = await rows.CountAsync(cancellationToken);
        var entries = await rows
            .OrderByDescending(e => e.At)
            .ThenByDescending(e => e.Id)
            .Skip(page.Skip)
            .Take(page.Take)
            .ToListAsync(cancellationToken);

        var userNames = await UserNamesAsync(entries, cancellationToken);
        var recordNames = await RecordNamesAsync(entries, cancellationToken);

        var items = entries
            .Select(e => new AuditLogItem(
                e.Id,
                e.At,
                e.Entity,
                e.EntityId,
                (AuditLogAction)(int)e.Action,
                e.UserId is { } id ? new AuditLogUser(id, userNames.GetValueOrDefault(id) ?? string.Empty) : null,
                recordNames.GetValueOrDefault(e.Id) ?? string.Empty,
                Parse(e.Before),
                Parse(e.After)))
            .ToList();

        return new PagedList<AuditLogItem>(items, Math.Clamp(page.Page, 1, PageRequest.MaxPage), page.Take, total);
    }

    private IQueryable<AuditLogEntry> Filtered(AuditLogSearch search)
    {
        var rows = db.Set<AuditLogEntry>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search.Entity))
        {
            var entity = search.Entity.Trim();
            rows = rows.Where(e => e.Entity == entity);
        }

        if (search.Action is { } action)
        {
            var stored = (AuditAction)(int)action;
            rows = rows.Where(e => e.Action == stored);
        }

        if (search.UserId is { } userId)
        {
            rows = rows.Where(e => e.UserId == userId);
        }

        if (search.EntityId is { } entityId)
        {
            rows = rows.Where(e => e.EntityId == entityId);
        }

        if (search.From is { } from)
        {
            var since = from.ToUniversalTime();
            rows = rows.Where(e => e.At >= since);
        }

        if (search.To is { } to)
        {
            var until = to.ToUniversalTime();
            rows = rows.Where(e => e.At < until);
        }

        return rows;
    }

    private async Task<Dictionary<Guid, string>> UserNamesAsync(List<AuditLogEntry> entries, CancellationToken cancellationToken)
    {
        var ids = entries.Where(e => e.UserId is not null).Select(e => e.UserId!.Value).Distinct().ToList();
        return ids.Count == 0
            ? []
            : await db.Employees.IgnoreQueryFilters().AsNoTracking()
                .Where(e => ids.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id, e => e.Name, cancellationToken);
    }

    /// <summary>
    /// The name of each entry's record: from the entry itself, else from the newest earlier row of the same record that holds
    /// one (its insert, or the update that renamed it).
    /// </summary>
    private async Task<Dictionary<Guid, string>> RecordNamesAsync(List<AuditLogEntry> entries, CancellationToken cancellationToken)
    {
        var names = new Dictionary<Guid, string>();
        var missing = new List<AuditLogEntry>();
        foreach (var entry in entries)
        {
            if ((NameIn(entry.After) ?? NameIn(entry.Before)) is { } name)
            {
                names[entry.Id] = name;
            }
            else
            {
                missing.Add(entry);
            }
        }

        if (missing.Count == 0)
        {
            return names;
        }

        var ids = missing.Select(e => e.EntityId).Distinct().ToList();
        var newest = missing.Max(e => e.At);
        var history = await db.Set<AuditLogEntry>().AsNoTracking()
            .Where(e => ids.Contains(e.EntityId) && e.After != null && e.At <= newest)
            .OrderByDescending(e => e.At)
            .Select(e => new { e.Entity, e.EntityId, e.At, e.After })
            .ToListAsync(cancellationToken);

        foreach (var entry in missing)
        {
            var name = history
                .Where(h => h.EntityId == entry.EntityId && h.Entity == entry.Entity && h.At <= entry.At)
                .Select(h => NameIn(h.After))
                .FirstOrDefault(n => n is not null);
            if (name is not null)
            {
                names[entry.Id] = name;
            }
        }

        return names;
    }

    private static string? NameIn(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var field in NameFields)
        {
            if (!document.RootElement.TryGetProperty(field, out var value))
            {
                continue;
            }

            var text = value.ValueKind switch
            {
                JsonValueKind.String => value.GetString()?.Trim(),
                JsonValueKind.Number => value.GetRawText(),
                _ => null,
            };
            if (!string.IsNullOrEmpty(text))
            {
                return text;
            }
        }

        return null;
    }

    private static JsonElement? Parse(string? json)
    {
        if (string.IsNullOrEmpty(json))
        {
            return null;
        }

        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }
}
