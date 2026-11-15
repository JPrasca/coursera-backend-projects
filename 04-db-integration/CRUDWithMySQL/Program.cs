using CRUDWithMySQL.Models;

using var context = new ApplicationDbContext();

Console.WriteLine("=== 1. CREATE (Crear producto) ===");
var newProduct = new Product
{
    Name = "Laptop Gamer",
    Price = 1200.50m
};

context.Products.Add(newProduct);
context.SaveChanges();
Console.WriteLine($"Producto creado exitosamente con ID: {newProduct.Id}, Nombre: {newProduct.Name}, Precio: ${newProduct.Price}");

Console.WriteLine("\n=== 2. READ (Leer productos) ===");
// Recuperar todos los productos con ToList
var allProducts = context.Products.ToList();
Console.WriteLine($"Total de productos en la base de datos: {allProducts.Count}");
foreach (var p in allProducts)
{
    Console.WriteLine($" - ID: {p.Id} | Nombre: {p.Name} | Precio: ${p.Price}");
}

// Recuperar un único producto por Id con Find
var foundProduct = context.Products.Find(newProduct.Id);
if (foundProduct != null)
{
    Console.WriteLine($"Producto encontrado por ID ({newProduct.Id}): {foundProduct.Name} - ${foundProduct.Price}");
}

Console.WriteLine("\n=== 3. UPDATE (Actualizar producto) ===");
// Recuperar mediante Find y modificar propiedad
var productToUpdate = context.Products.Find(newProduct.Id);
if (productToUpdate != null)
{
    Console.WriteLine($"Precio anterior: ${productToUpdate.Price}");
    productToUpdate.Price = 1099.99m;
    productToUpdate.Name = "Laptop Gamer Pro";
    context.SaveChanges();
    Console.WriteLine($"Producto actualizado: {productToUpdate.Name} con nuevo precio: ${productToUpdate.Price}");
}

Console.WriteLine("\n=== 4. DELETE (Eliminar producto) ===");
// Recuperar mediante Find y eliminar con Remove
var productToDelete = context.Products.Find(newProduct.Id);
if (productToDelete != null)
{
    context.Products.Remove(productToDelete);
    context.SaveChanges();
    Console.WriteLine($"Producto con ID {newProduct.Id} eliminado exitosamente.");
}

// Verificar que ya no exista
var deletedCheck = context.Products.Find(newProduct.Id);
Console.WriteLine($"¿El producto aún existe en la base de datos?: {(deletedCheck != null ? "Sí" : "No")}");
