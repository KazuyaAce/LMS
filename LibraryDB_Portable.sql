/* ------------------------------------------------------------------
   LibraryDB - portable setup script (works on any SQL Server Express)
   Run in SSMS: File > Open > File, then press Execute.
   Safe to run more than once: it never overwrites existing tables or data.
   ------------------------------------------------------------------ */
USE [master]
GO
IF DB_ID(N'LibraryDB') IS NULL
    CREATE DATABASE [LibraryDB];
GO
USE [LibraryDB]
GO

/* ---------- Tables (parents first) ---------- */
IF OBJECT_ID(N'dbo.TBL_Category', N'U') IS NULL
CREATE TABLE [dbo].[TBL_Category](
    [Category_ID]   [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Category_Name] [varchar](100) NOT NULL
);
GO
IF OBJECT_ID(N'dbo.TBL_Books', N'U') IS NULL
CREATE TABLE [dbo].[TBL_Books](
    [Book_ID]     [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Title]       [varchar](200) NOT NULL,
    [Author]      [varchar](150) NULL,
    [Category_ID] [int] NOT NULL FOREIGN KEY REFERENCES [dbo].[TBL_Category]([Category_ID]),
    [Description] [varchar](max) NULL
);
GO
IF OBJECT_ID(N'dbo.TBL_Book_Copies', N'U') IS NULL
CREATE TABLE [dbo].[TBL_Book_Copies](
    [Copy_ID] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [Book_ID] [int] NOT NULL FOREIGN KEY REFERENCES [dbo].[TBL_Books]([Book_ID]),
    [Status]  [varchar](20) NOT NULL DEFAULT ('Available')
);
GO
IF OBJECT_ID(N'dbo.TBL_Users', N'U') IS NULL
CREATE TABLE [dbo].[TBL_Users](
    [User_ID]       [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [FirstName]     [varchar](100) NULL,
    [LastName]      [varchar](100) NULL,
    [ContactNumber] [varchar](20) NULL,
    [Student_ID]    [varchar](30) NULL
);
GO
IF OBJECT_ID(N'dbo.TBL_Records', N'U') IS NULL
CREATE TABLE [dbo].[TBL_Records](
    [Record_ID]   [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [User_ID]     [int] NOT NULL FOREIGN KEY REFERENCES [dbo].[TBL_Users]([User_ID]),
    [Copy_ID]     [int] NOT NULL FOREIGN KEY REFERENCES [dbo].[TBL_Book_Copies]([Copy_ID]),
    [Borrow_Date]  [date] NULL,
    [Due_Date]     [date] NULL,
    [Return_Date]  [date] NULL,
    [Is_Lost]      [bit] NOT NULL DEFAULT (0),
    [Lost_Date]    [date] NULL,
    [Return_Notes] [nvarchar](500) NULL
);
GO

/* ---------- Starting data (only inserted into empty tables) ---------- */
IF NOT EXISTS (SELECT 1 FROM [dbo].[TBL_Category])
BEGIN
    SET IDENTITY_INSERT [dbo].[TBL_Category] ON;
    INSERT [dbo].[TBL_Category] ([Category_ID], [Category_Name]) VALUES (1, N'IT');
    INSERT [dbo].[TBL_Category] ([Category_ID], [Category_Name]) VALUES (2, N'Fictions');
    INSERT [dbo].[TBL_Category] ([Category_ID], [Category_Name]) VALUES (3, N'History');
    INSERT [dbo].[TBL_Category] ([Category_ID], [Category_Name]) VALUES (4, N'Science');
    INSERT [dbo].[TBL_Category] ([Category_ID], [Category_Name]) VALUES (5, N'Non-Fictions');
    SET IDENTITY_INSERT [dbo].[TBL_Category] OFF;
END
GO
IF NOT EXISTS (SELECT 1 FROM [dbo].[TBL_Books])
BEGIN
    SET IDENTITY_INSERT [dbo].[TBL_Books] ON;
    INSERT [dbo].[TBL_Books] ([Book_ID], [Title], [Author], [Category_ID], [Description]) VALUES (1, N'Clean Code', N'Robert C. Martin', 1, N'A handbook of agile software craftsmanship.');
    INSERT [dbo].[TBL_Books] ([Book_ID], [Title], [Author], [Category_ID], [Description]) VALUES (2, N'Noli Me Tangere', N'Jose Rizal', 2, N'A novel about colonial Philippines.');
    SET IDENTITY_INSERT [dbo].[TBL_Books] OFF;
END
GO
IF NOT EXISTS (SELECT 1 FROM [dbo].[TBL_Book_Copies])
BEGIN
    SET IDENTITY_INSERT [dbo].[TBL_Book_Copies] ON;
    INSERT [dbo].[TBL_Book_Copies] ([Copy_ID], [Book_ID], [Status]) VALUES (1, 1, N'Available');
    INSERT [dbo].[TBL_Book_Copies] ([Copy_ID], [Book_ID], [Status]) VALUES (2, 1, N'Available');
    INSERT [dbo].[TBL_Book_Copies] ([Copy_ID], [Book_ID], [Status]) VALUES (3, 2, N'Available');
    SET IDENTITY_INSERT [dbo].[TBL_Book_Copies] OFF;
END
GO
IF NOT EXISTS (SELECT 1 FROM [dbo].[TBL_Users])
BEGIN
    SET IDENTITY_INSERT [dbo].[TBL_Users] ON;
    INSERT [dbo].[TBL_Users] ([User_ID], [FirstName], [LastName], [ContactNumber], [Student_ID]) VALUES (1, N'Juan', N'Dela Cruz', N'09123456789', N'2024-0001');
    SET IDENTITY_INSERT [dbo].[TBL_Users] OFF;
END
GO
