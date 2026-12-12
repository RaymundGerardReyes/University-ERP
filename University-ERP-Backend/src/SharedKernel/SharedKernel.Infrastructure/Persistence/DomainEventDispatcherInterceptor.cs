namespace SharedKernel.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SharedKernel.Domain.Primitives;
using SharedKernel.Infrastructure.Outbox;
using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

public sealed class DomainEventDispatcherInterceptor : SaveChangesInterceptor
{
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        var dbContext = eventData.Context;
        if (dbContext is null || dbContext.Model.FindEntityType(typeof(OutboxMessage)) is null)
        {
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

        var outboxMessages = dbContext.ChangeTracker
            .Entries()
            .Where(e => e.Entity.GetType().BaseType is { IsGenericType: true } bt &&
                        bt.GetGenericTypeDefinition() == typeof(AggregateRoot<>))
            .SelectMany(e =>
            {
                var getMethod = e.Entity.GetType().GetMethod(nameof(AggregateRoot<Guid>.GetDomainEvents));
                var clearMethod = e.Entity.GetType().GetMethod(nameof(AggregateRoot<Guid>.ClearDomainEvents));
                var events = getMethod?.Invoke(e.Entity, null) as System.Collections.Generic.IEnumerable<IDomainEvent>
                             ?? Array.Empty<IDomainEvent>();
                var list = events.ToList();
                clearMethod?.Invoke(e.Entity, null);
                return list;
            })
            .Select(domainEvent => new OutboxMessage
            {
                Id = domainEvent.EventId == Guid.Empty ? Guid.NewGuid() : domainEvent.EventId,
                OccurredOnUtc = domainEvent.OccurredOnUtc == default ? DateTime.UtcNow : domainEvent.OccurredOnUtc,
                Type = domainEvent.GetType().AssemblyQualifiedName ?? domainEvent.GetType().FullName ?? domainEvent.GetType().Name,
                Content = JsonSerializer.Serialize(domainEvent, domainEvent.GetType())
            })
            .ToList();

        if (outboxMessages.Count > 0)
        {
            dbContext.Set<OutboxMessage>().AddRange(outboxMessages);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }
}
