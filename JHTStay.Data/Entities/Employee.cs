namespace JHTStay.Data.Entities;

public class Employee
{
    public int Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public EmployeeRole Role { get; set; } = EmployeeRole.Receptionist;
    public bool IsActive { get; set; } = true;
}