-- WarehouseX: Esquema base para SQLite (compatible con los modelos EF Core Product y Order)

CREATE TABLE IF NOT EXISTS Products (
    ProductID   INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductName TEXT    NOT NULL,
    Category    TEXT    NOT NULL,
    Stock       INTEGER NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS Orders (
    OrderID   INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductID INTEGER NOT NULL,
    Quantity  INTEGER NOT NULL,
    OrderDate TEXT    NOT NULL DEFAULT (datetime('now')),
    FOREIGN KEY (ProductID) REFERENCES Products(ProductID) ON DELETE RESTRICT
);

-- Datos de ejemplo representativos
INSERT INTO Products (ProductName, Category, Stock) VALUES
('Sensor RFID Industrial', 'Electronics', 250),
('Escáner Código Barras Pro', 'Electronics', 180),
('Impresora Etiquetas Térmica', 'Electronics', 95),
('Estantería Modular Acero', 'Storage', 60),
('Transpaleta Manual 2500kg', 'Logistics', 25);

INSERT INTO Orders (ProductID, Quantity, OrderDate) VALUES
(1, 12, '2026-12-01T10:00:00Z'),
(1, 8,  '2026-12-02T11:30:00Z'),
(2, 15, '2026-12-02T14:15:00Z'),
(3, 5,  '2026-12-03T09:45:00Z'),
(4, 3,  '2026-12-03T16:20:00Z');
