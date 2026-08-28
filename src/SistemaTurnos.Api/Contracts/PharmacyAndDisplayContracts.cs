using SistemaTurnos.Api.Domain;

namespace SistemaTurnos.Api.Contracts;

// ----- Farmacia (RF-06) --------------------------------------------------------
public sealed record PharmacyQueueItemResponse(
    long JourneyId,
    int TicketId,
    string DisplayCode,
    string MaskedPatient,
    PharmacyStage Stage,
    PriorityLevel Priority,
    int WaitedMinutes,
    DateTime CreatedAt);

// ----- Pantallas / Displays (RF-04, RNF privacidad) --------------------------
public sealed record NowServingItem(
    string DisplayCode,
    string ServicePointName,
    string MaskedPatient,
    DateTime CalledAt);

public sealed record WaitingRoomResponse(
    int DepartmentId,
    string DepartmentName,
    IReadOnlyList<NowServingItem> NowServing,
    IReadOnlyList<NowServingItem> LastCalls,
    int Waiting,
    string Voice,
    int Volume,
    string Locale);

public sealed record ClinicSummaryItem(
    int DepartmentId,
    string DepartmentName,
    string CodePrefix,
    int Waiting,
    int InProgress,
    string? LastCalledCode);

public sealed record ClinicSummaryResponse(
    int ClinicId,
    string ClinicName,
    DateTime GeneratedAt,
    IReadOnlyList<ClinicSummaryItem> Departments);
