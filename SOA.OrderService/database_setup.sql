-- ================================================================
-- File   : database_setup.sql
-- Mô tả  : Khởi tạo database riêng cho Order Management Service
--          (Bài thực hành 4 - SOA)
--          Database: SOA_Orders
--          Bảng    : orders, order_items
-- Chạy   : SQL Server Management Studio hoặc Azure Data Studio
-- ================================================================

-- ----------------------------------------------------------------
-- 1. Tạo database riêng (nếu chưa tồn tại)
-- ----------------------------------------------------------------
IF NOT EXISTS (
    SELECT name FROM sys.databases WHERE name = 'SOA_Orders'
)
BEGIN
    CREATE DATABASE SOA_Orders;
END
GO

USE SOA_Orders;
GO

-- ----------------------------------------------------------------
-- 2. Bảng orders (đơn hàng)
-- ----------------------------------------------------------------
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'orders'
)
BEGIN
    CREATE TABLE orders (
        id             INT             IDENTITY(1,1) PRIMARY KEY,
        customer_name  NVARCHAR(255)   NOT NULL,
        customer_email NVARCHAR(255)   NOT NULL,
        total_amount   DECIMAL(18, 2)  NOT NULL DEFAULT 0,
        status         VARCHAR(50)     NOT NULL DEFAULT 'pending',
        created_at     DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
        updated_at     DATETIME2       NOT NULL DEFAULT GETUTCDATE(),
        CONSTRAINT CK_orders_status CHECK (status IN ('pending', 'completed', 'cancelled'))
    );
END
GO

-- ----------------------------------------------------------------
-- 3. Bảng order_items (chi tiết đơn hàng)
-- ----------------------------------------------------------------
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'order_items'
)
BEGIN
    CREATE TABLE order_items (
        id           INT             IDENTITY(1,1) PRIMARY KEY,
        order_id     INT             NOT NULL,
        product_id   INT             NOT NULL,
        product_name NVARCHAR(255)   NOT NULL,
        quantity     INT             NOT NULL,
        unit_price   DECIMAL(18, 2)  NOT NULL,
        total_price  DECIMAL(18, 2)  NOT NULL,
        CONSTRAINT FK_order_items_orders FOREIGN KEY (order_id)
            REFERENCES orders(id) ON DELETE CASCADE,
        CONSTRAINT CK_order_items_quantity CHECK (quantity > 0)
    );
END
GO

-- ----------------------------------------------------------------
-- 4. Dữ liệu mẫu (product_id tham chiếu tới bảng Products ở database SOA)
-- ----------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM orders)
BEGIN
    DECLARE @order1 INT;
    DECLARE @order2 INT;
    DECLARE @order3 INT;

    INSERT INTO orders (customer_name, customer_email, total_amount, status, created_at, updated_at)
    VALUES (N'Nguyễn Văn A', 'nguyenvana@example.com', 38000000.00, 'completed', GETUTCDATE(), GETUTCDATE());
    SET @order1 = SCOPE_IDENTITY();

    INSERT INTO orders (customer_name, customer_email, total_amount, status, created_at, updated_at)
    VALUES (N'Trần Thị B', 'tranthib@example.com', 27000000.00, 'pending', GETUTCDATE(), GETUTCDATE());
    SET @order2 = SCOPE_IDENTITY();

    INSERT INTO orders (customer_name, customer_email, total_amount, status, created_at, updated_at)
    VALUES (N'Lê Văn C', 'levanc@example.com', 13000000.00, 'cancelled', GETUTCDATE(), GETUTCDATE());
    SET @order3 = SCOPE_IDENTITY();

    INSERT INTO order_items (order_id, product_id, product_name, quantity, unit_price, total_price)
    VALUES
        (@order1, 1, N'Laptop Dell XPS 15',   1, 25000000.00, 25000000.00),
        (@order1, 5, N'Tai nghe Sony WH-1000', 2,  6500000.00, 13000000.00),
        (@order2, 3, N'iPhone 15 Pro',         1, 27000000.00, 27000000.00),
        (@order3, 5, N'Tai nghe Sony WH-1000', 2,  6500000.00, 13000000.00);
END
GO

-- ----------------------------------------------------------------
-- 5. Kiểm tra kết quả
-- ----------------------------------------------------------------
SELECT * FROM orders;
SELECT * FROM order_items;
