namespace SistemaTurnos.Api.Common;

/// <summary>Nombres de rol para <c>[Authorize(Roles = ...)]</c>. Coinciden con <see cref="Domain.StaffRole"/>.</summary>
public static class Roles
{
    public const string Admin = "Admin";
    public const string Reception = "Reception";
    public const string Doctor = "Doctor";
    public const string Laboratory = "Laboratory";
    public const string Pharmacy = "Pharmacy";

    public const string ClinicalStaff = Doctor + "," + Laboratory + "," + Pharmacy;
    public const string FrontDesk = Admin + "," + Reception;
    public const string AnyStaff = Admin + "," + Reception + "," + Doctor + "," + Laboratory + "," + Pharmacy;
}
