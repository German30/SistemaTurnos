namespace SistemaTurnos.Api.Domain;

/// <summary>Rol del personal para el control de acceso (RBAC).</summary>
public enum StaffRole
{
    Admin = 0,
    Reception = 1,
    Doctor = 2,
    Laboratory = 3,
    Pharmacy = 4
}

/// <summary>Tipo funcional de un área / departamento. Determina el enrutamiento de derivaciones.</summary>
public enum DepartmentKind
{
    Reception = 0,
    Medical = 1,
    Laboratory = 2,
    Pharmacy = 3,
    Other = 4
}

/// <summary>Nivel de prioridad del turno. Coincide con <c>priority_level</c> del esquema.</summary>
public enum PriorityLevel
{
    Normal = 1,
    Preferential = 2,
    Urgency = 3
}

/// <summary>Estado global del ticket a lo largo de todo el Patient Journey.</summary>
public enum TicketStatus
{
    Waiting = 0,
    Called = 1,
    InProgress = 2,
    Completed = 3,
    Absent = 4,
    Cancelled = 5
}

/// <summary>Estado de una etapa concreta del recorrido (una fila de <c>ticket_journey</c>).</summary>
public enum JourneyStatus
{
    Pending = 0,
    Called = 1,
    InProgress = 2,
    Completed = 3,
    Absent = 4,
    Skipped = 5
}

/// <summary>Sub-estado de la cola de farmacia (RF-06). Doble pantalla: interna y pública.</summary>
public enum PharmacyStage
{
    None = 0,
    Preparing = 1,
    Ready = 2,
    Delivered = 3
}

/// <summary>Estado operativo de un puesto de atención / consultorio / ventanilla.</summary>
public enum ServicePointStatus
{
    Closed = 0,
    Open = 1,
    Paused = 2
}

/// <summary>Medio por el cual el paciente fue identificado en el check-in (RF-01).</summary>
public enum IdentificationMethod
{
    Document = 0,
    ManualSearch = 1,
    QrAppointment = 2
}

/// <summary>Estado de una cita previa (para el flujo de QR del CU-01).</summary>
public enum AppointmentStatus
{
    Scheduled = 0,
    Used = 1,
    Cancelled = 2,
    Expired = 3
}
