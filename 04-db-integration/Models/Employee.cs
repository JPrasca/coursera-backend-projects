namespace CompanyApi.Models;

public class Employee
{
    public int Id { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;

    // Clave foránea hacia Department
    public int DepartmentId { get; set; }

    // Propiedad de navegación hacia el Department asociado
    public Department? Department { get; set; }
}
