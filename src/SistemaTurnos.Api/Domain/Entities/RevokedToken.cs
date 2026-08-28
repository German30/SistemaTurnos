namespace SistemaTurnos.Api.Domain.Entities;

/// <summary>
/// Token (por su <c>jti</c>) revocado antes de expirar. Se consulta en cada request
/// autenticado para hacer efectivo el "cerrar sesión". Las filas se purgan cuando pasan
/// su <see cref="ExpiresAt"/>.
/// </summary>
public class RevokedToken
{
    public string Jti { get; set; } = null!;
    public int StaffUserId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime RevokedAt { get; set; }
}
