using Microsoft.Extensions.Options;
using SistemaTurnos.Api.Common;
using SistemaTurnos.Api.Domain.Entities;

namespace SistemaTurnos.Api.Services;

/// <summary>Motor de ponderación de colas (RF-03): combina prioridad, espera y cita agendada.</summary>
public interface IQueuePrioritizer
{
    double Score(TicketJourney journey, Ticket ticket, DateTime now);
    IEnumerable<(TicketJourney journey, Ticket ticket, double score)> Order(
        IEnumerable<(TicketJourney journey, Ticket ticket)> pending, DateTime now);
}

public sealed class WeightedQueuePrioritizer(IOptions<QueueOptions> options) : IQueuePrioritizer
{
    private readonly QueueOptions _o = options.Value;

    public double Score(TicketJourney journey, Ticket ticket, DateTime now)
    {
        var waitedMinutes = Math.Max(0, (now - journey.CreatedAt).TotalMinutes);
        var priorityComponent = (int)journey.Priority * _o.PriorityWeight;
        var waitComponent = waitedMinutes * _o.WaitMinuteWeight;
        var scheduledComponent = ticket.IsScheduled ? _o.ScheduledBonus : 0d;
        return priorityComponent + waitComponent + scheduledComponent;
    }

    public IEnumerable<(TicketJourney journey, Ticket ticket, double score)> Order(
        IEnumerable<(TicketJourney journey, Ticket ticket)> pending, DateTime now) =>
        pending
            .Select(p => (p.journey, p.ticket, score: Score(p.journey, p.ticket, now)))
            .OrderByDescending(x => x.score)
            .ThenBy(x => x.journey.CreatedAt);
}
