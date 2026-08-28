using System.ComponentModel.DataAnnotations;
using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Contracts;

/// <summary>Una entrada en la cola de un área, ya ordenada por el motor de ponderación (RF-03).</summary>
public sealed record QueueEntryResponse(
    long JourneyId,
    int TicketId,
    string DisplayCode,
    string MaskedPatient,
    PriorityLevel Priority,
    JourneyStatus Status,
    bool IsScheduled,
    int WaitedMinutes,
    double Score,
    int Position);

public sealed record CallNextRequest([Required] int ServicePointId);

public sealed record DeriveRequest(
    // Áreas destino de la derivación (Laboratorio y/o Farmacia u otras).
    [Required, MinLength(1)] int[] TargetDepartmentIds,
    string? Notes,
    // Incremento de prioridad; si es null se usa el valor por defecto de configuración.
    int? PriorityBump);

public sealed record JourneyActionRequest(string? Notes);

/// <summary>Evento en tiempo real emitido a las pantallas y paneles vía SignalR (RF-04).</summary>
public sealed record RealtimeTicketEvent(
    string Type,
    int ClinicId,
    int DepartmentId,
    long JourneyId,
    int TicketId,
    string DisplayCode,
    string MaskedPatient,
    JourneyStatus Status,
    string? ServicePointName,
    string? DepartmentName,
    string TtsText,
    string Voice,
    int Volume,
    DateTime Timestamp);
