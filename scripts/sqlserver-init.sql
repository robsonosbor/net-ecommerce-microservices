-- ===========================================
-- SQL Server Initialization Script
-- Databases: SalesDb_Prod, StockDb_Prod
-- Users: admin_sales, admin_stock
-- ===========================================

-- Wait for SQL Server to be fully ready
WAITFOR DELAY '00:00:05'

-- ==========================================
-- 1. CREATE DATABASES
-- ==========================================

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'SalesDb_Prod')
BEGIN
    CREATE DATABASE [SalesDb_Prod]
    ALTER DATABASE [SalesDb_Prod] SET RECOVERY FULL
    PRINT 'Created SalesDb_Prod'
END

IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'StockDb_Prod')
BEGIN
    CREATE DATABASE [StockDb_Prod]
    ALTER DATABASE [StockDb_Prod] SET RECOVERY FULL
    PRINT 'Created StockDb_Prod'
END

-- ==========================================
-- 2. CREATE LOGINS & USERS
-- ==========================================

-- Create login for SalesService
IF NOT EXISTS (SELECT loginname FROM sys.syslogins WHERE name = 'admin_sales')
BEGIN
    CREATE LOGIN [admin_sales] WITH PASSWORD = 'AdminSales123!@#'
    PRINT 'Created login admin_sales'
END

-- Create login for StockService
IF NOT EXISTS (SELECT loginname FROM sys.syslogins WHERE name = 'admin_stock')
BEGIN
    CREATE LOGIN [admin_stock] WITH PASSWORD = 'AdminStock123!@#'
    PRINT 'Created login admin_stock'
END

-- ==========================================
-- 3. CONFIGURE SALESDB_PROD
-- ==========================================

USE [SalesDb_Prod]

-- Create user from login
IF NOT EXISTS (SELECT name FROM sys.database_principals WHERE name = 'admin_sales')
BEGIN
    CREATE USER [admin_sales] FOR LOGIN [admin_sales]
    PRINT 'Created user admin_sales in SalesDb_Prod'
END

-- Grant permissions
ALTER ROLE [db_datareader] ADD MEMBER [admin_sales]
ALTER ROLE [db_datawriter] ADD MEMBER [admin_sales]
ALTER ROLE [db_ddladmin] ADD MEMBER [admin_sales]

-- ==========================================
-- 4. CONFIGURE STOCKDB_PROD
-- ==========================================

USE [StockDb_Prod]

-- Create user from login
IF NOT EXISTS (SELECT name FROM sys.database_principals WHERE name = 'admin_stock')
BEGIN
    CREATE USER [admin_stock] FOR LOGIN [admin_stock]
    PRINT 'Created user admin_stock in StockDb_Prod'
END

-- Grant permissions
ALTER ROLE [db_datareader] ADD MEMBER [admin_stock]
ALTER ROLE [db_datawriter] ADD MEMBER [admin_stock]
ALTER ROLE [db_ddladmin] ADD MEMBER [admin_stock]

-- ==========================================
-- 5. ENABLE RECOVERY & BACKUPS
-- ==========================================

-- Set backups for SalesDb_Prod
ALTER DATABASE [SalesDb_Prod] SET RECOVERY FULL
ALTER DATABASE [SalesDb_Prod] SET MULTI_USER

-- Set backups for StockDb_Prod
ALTER DATABASE [StockDb_Prod] SET RECOVERY FULL
ALTER DATABASE [StockDb_Prod] SET MULTI_USER

PRINT 'SQL Server initialization completed successfully!'
