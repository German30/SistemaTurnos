namespace SistemaTurnos.Api.Common;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "SistemaTurnos";
    public string Audience { get; set; } = "SistemaTurnos";
    public string SigningKey { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 480;
}

/// <summary>Pesos del motor de colas (RF-03). Puntaje = prioridad·P + minutosEspera·W + (agendado ? B : 0).</summary>
public sealed class QueueOptions
{
    public const string SectionName = "Queue";
    public double PriorityWeight { get; set; } = 1000;
    public double WaitMinuteWeight { get; set; } = 5;
    public double ScheduledBonus { get; set; } = 250;

    /// <summary>Incremento de prioridad por defecto al derivar a otra área (CU-03).</summary>
    public int DerivationPriorityBump { get; set; } = 1;
}

/// <summary>Configuración de las pantallas y del anuncio por voz (RF-04).</summary>
public sealed class DisplayOptions
{
    public const string SectionName = "Display";
    public string Voice { get; set; } = "es-ES-Standard-A";
    public int Volume { get; set; } = 80;
    public string Locale { get; set; } = "es-AR";
    public int LastCallsCount { get; set; } = 5;
}

/// <summary>
/// Solo controla la carga de datos de catálogo de ejemplo. NO define credenciales:
/// los usuarios se crean vía API y viven únicamente en la base.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";
    public bool DemoData { get; set; }
}
