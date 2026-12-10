-- Actividad 2: Consulta SQL original sin optimizar
-- Problemas detectados:
-- 1. Sin índices en Products(Category) ni Orders(ProductID, Quantity), provoca SCAN completo de tablas.
-- 2. Agrupa únicamente por p.ProductName (texto variable, sin usar la clave primaria ProductID).
-- 3. Lee columnas completas desde las filas de tabla en lugar de aprovechar índices cubrientes.

SELECT p.ProductName, SUM(o.Quantity) AS TotalSold
FROM Orders o
JOIN Products p ON o.ProductID = p.ProductID
WHERE p.Category = 'Electronics'
GROUP BY p.ProductName
ORDER BY TotalSold DESC;
