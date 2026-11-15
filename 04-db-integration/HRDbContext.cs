using Microsoft.EntityFrameworkCore;
using CompanyApi.Models;

namespace CompanyApi;

public class HRDbContext : DbContext
{
    // DbSet para las tablas de la base de datos
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();

    public HRDbContext()
    {
    }

    public HRDbContext(DbContextOptions<HRDbContext> options) : base(options)
    {
    }

    // Configuración de la conexión SQLite
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=hr.db");
        }
    }

    // Configuración de relaciones y datos iniciales (Seed Data)
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Definición explícita de la relación Employee -> Department (Muchos a Uno)
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.Department)
                  .WithMany(d => d.Employees)
                  .HasForeignKey(e => e.DepartmentId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Configuración de Department
        modelBuilder.Entity<Department>(entity =>
        {
            entity.HasKey(d => d.Id);
        });

        // Datos iniciales (Seeding) para Departments
        modelBuilder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Recursos Humanos" },
            new Department { Id = 2, Name = "Tecnología" },
            new Department { Id = 3, Name = "Finanzas" }
        );

        // Datos iniciales (Seeding) para Employees
        modelBuilder.Entity<Employee>().HasData(
            new Employee
            {
                Id = 1,
                FirstName = "Carlos",
                LastName = "Gómez",
                DepartmentId = 1
            },
            new Employee
            {
                Id = 2,
                FirstName = "Ana",
                LastName = "Martínez",
                DepartmentId = 2
            },
            new Employee
            {
                Id = 3,
                FirstName = "Luis",
                LastName = "Rodríguez",
                DepartmentId = 2
            },
            new Employee
            {
                Id = 4,
                FirstName = "Sofía",
                LastName = "Pérez",
                DepartmentId = 3
            }
        );
    }
}
