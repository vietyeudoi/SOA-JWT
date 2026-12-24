-- ================================================================
-- File   : database_setup.sql
-- Mô tả  : Khởi tạo database riêng cho Reporting Service
--          (Bài thực hành 5 - SOA)
--          Database: SOA_Reports
--          Bảng    : orders_reports, product_reports
-- Chạy   : SQL Server Management Studio hoặc Azure Data Studio
-- ================================================================

-- ----------------------------------------------------------------
-- 1. Tạo database riêng (nếu chưa tồn tại)
-- ----------------------------------------------------------------
IF NOT EXISTS (
    SELECT name FROM sys.databases WHERE name = 'SOA_Reports'
)
BEGIN
    CREATE DATABASE SOA_Reports;
END
GO

USE SOA_Reports;
GO

-- ----------------------------------------------------------------
-- 2. Bảng orders_reports (báo cáo theo đơn hàng)
-- ----------------------------------------------------------------
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'orders_reports'
)
BEGIN
    CREATE TABLE orders_reports (
        id            INT             IDENTITY(1,1) PRIMARY KEY,
        order_id      INT             NOT NULL,
        total_revenue DECIMAL(18, 2)  NOT NULL DEFAULT 0,
        total_cost    DECIMAL(18, 2)  NOT NULL DEFAULT 0,
        total_profit  DECIMAL(18, 2)  NOT NULL DEFAULT 0
    );
END
GO

-- ----------------------------------------------------------------
-- 3. Bảng product_reports (báo cáo theo sản phẩm)
-- ----------------------------------------------------------------
IF NOT EXISTS (
    SELECT * FROM INFORMATION_SCHEMA.TABLES
    WHERE TABLE_NAME = 'product_reports'
)
BEGIN
    CREATE TABLE product_reports (
        id              INT             IDENTITY(1,1) PRIMARY KEY,
        order_report_id INT             NOT NULL,
        product_id      INT             NOT NULL,
        total_sold      INT             NOT NULL DEFAULT 0,
        revenue         DECIMAL(18, 2)  NOT NULL DEFAULT 0,
        cost            DECIMAL(18, 2)  NOT NULL DEFAULT 0,
        profit          DECIMAL(18, 2)  NOT NULL DEFAULT 0,
        CONSTRAINT FK_product_reports_orders_reports FOREIGN KEY (order_report_id)
            REFERENCES orders_reports(id) ON DELETE CASCADE
    );
END
GO

-- ----------------------------------------------------------------
-- 4. Dữ liệu mẫu (liên kết order_id với database SOA_Orders)
-- ----------------------------------------------------------------
IF NOT EXISTS (SELECT 1 FROM orders_reports)
BEGIN
    DECLARE @report1 INT;
    DECLARE @report2 INT;

    -- Đơn hàng 1: doanh thu 38.000.000, chi phí 30.000.000, lợi nhuận 8.000.000
    INSERT INTO orders_reports (order_id, total_revenue, total_cost, total_profit)
    VALUES (1, 38000000.00, 30000000.00, 8000000.00);
    SET @report1 = SCOPE_IDENTITY();

    -- Đơn hàng 2: doanh thu 27.000.000, chi phí 21.000.000, lợi nhuận 6.000.000
    INSERT INTO orders_reports (order_id, total_revenue, total_cost, total_profit)
    VALUES (2, 27000000.00, 21000000.00, 6000000.00);
    SET @report2 = SCOPE_IDENTITY();

    INSERT INTO product_reports (order_report_id, product_id, total_sold, revenue, cost, profit)
    VALUES
        (@report1, 1, 1, 25000000.00, 20000000.00, 5000000.00),
        (@report1, 5, 2, 13000000.00, 10000000.00, 3000000.00),
        (@report2, 3, 1, 27000000.00, 21000000.00, 6000000.00);
END
GO

-- ----------------------------------------------------------------
-- 5. Kiểm tra kết quả
-- ----------------------------------------------------------------
SELECT * FROM orders_reports;
SELECT * FROM product_reports;
