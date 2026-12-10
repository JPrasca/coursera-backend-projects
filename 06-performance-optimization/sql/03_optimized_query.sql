-- Actividad 2: Índices cubrientes de soporte + Consulta SQL revisada y optimizada

-- 1. Índices cubrientes para eliminar escaneos completos de tabla (Full Table Scans)
CREATE INDEX IF NOT EXISTS IX_Products_Category_ProductID_ProductName
    ON Products (Category, ProductID, ProductName);

CREATE INDEX IF NOT EXISTS IX_Orders_ProductID_Quantity
    ON Orders (ProductID, Quantity);

-- 2. Consulta SQL revisada (única consulta optimizada):
--    - Filtra primero los productos de la categoría objetivo mediante CTE (FilteredProducts).
--    - Utiliza INNER JOIN dirigido desde el conjunto filtrado hacia Orders usando IX_Orders_ProductID_Quantity.
--    - Agrupa por fp.ProductID y fp.ProductName para aprovechar el orden del índice y evitar colisiones de nombres.
WITH FilteredProducts AS (
    SELECT ProductID, ProductName
    FROM Products
    WHERE Category = 'Electronics'
)
SELECT
    fp.ProductName,
    SUM(o.Quantity) AS TotalSold
FROM FilteredProducts fp
INNER JOIN Orders o ON fp.ProductID = o.ProductID
GROUP BY fp.ProductID, fp.ProductName
ORDER BY TotalSold DESC, fp.ProductName ASC;
