-- Create database
CREATE DATABASE [adonet2];
GO

USE [AixORMTest];
GO

-- Create Categories table
CREATE TABLE [Categories] (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [CategoryName] nvarchar(100) NOT NULL
);
GO

-- Create Products table
CREATE TABLE [Products] (
    [Id] int IDENTITY(1,1) PRIMARY KEY,
    [ProductName] nvarchar(200) NOT NULL,
    [Price] decimal(18,2) NOT NULL,
    [CategoryId] int NOT NULL,
    CONSTRAINT [FK_Products_Categories] FOREIGN KEY ([CategoryId]) REFERENCES [Categories]([Id])
);
GO

-- Insert sample data
INSERT INTO [Categories] ([CategoryName]) VALUES 
('Electronics'),
('Books'),
('Clothing');
GO

INSERT INTO [Products] ([ProductName], [Price], [CategoryId]) VALUES 
('Laptop', 999.99, 1),
('Mouse', 29.99, 1),
('Programming Book', 49.99, 2),
('T-Shirt', 19.99, 3);
GO

-- Create stored procedure for cross-schema testing
CREATE SCHEMA [reporting];
GO

CREATE PROCEDURE [reporting].[GetProductsByCategory]
    @CategoryId int
AS
BEGIN
    SELECT p.[Id], p.[ProductName], p.[Price], c.[CategoryName]
    FROM [Products] p
    INNER JOIN [Categories] c ON p.[CategoryId] = c.[Id]
    WHERE p.[CategoryId] = @CategoryId;
END;
GO
