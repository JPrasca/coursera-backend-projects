namespace CompanyApi.Models;

public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;

    // Propiedad de navegación inversa: Un departamento tiene muchos empleados
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
