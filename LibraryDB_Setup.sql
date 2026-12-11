-- Run this in SSMS (New Query > Execute) to create the database the app expects.
-- Inferred from the app's queries; compare with your original schema if you have one.
IF DB_ID('LibraryDB') IS NULL CREATE DATABASE LibraryDB;
GO
USE LibraryDB;
GO

CREATE TABLE TBL_Category (
    Category_ID   INT IDENTITY PRIMARY KEY,
    Category_Name VARCHAR(100) NOT NULL
);
CREATE TABLE TBL_Books (
    Book_ID     INT IDENTITY PRIMARY KEY,
    Title       VARCHAR(200) NOT NULL,
    Author      VARCHAR(150),
    Category_ID INT NOT NULL REFERENCES TBL_Category(Category_ID),
    Description VARCHAR(MAX)
);
CREATE TABLE TBL_Book_Copies (
    Copy_ID INT IDENTITY PRIMARY KEY,
    Book_ID INT NOT NULL REFERENCES TBL_Books(Book_ID),
    Status  VARCHAR(20) NOT NULL DEFAULT 'Available'   -- Available / Borrowed / Lost
);
CREATE TABLE TBL_Users (
    User_ID       INT IDENTITY PRIMARY KEY,
    FirstName     VARCHAR(100),
    LastName      VARCHAR(100),
    ContactNumber VARCHAR(20),
    Student_ID    VARCHAR(30)
);
CREATE TABLE TBL_Records (
    Record_ID   INT IDENTITY PRIMARY KEY,
    User_ID     INT NOT NULL REFERENCES TBL_Users(User_ID),
    Copy_ID     INT NOT NULL REFERENCES TBL_Book_Copies(Copy_ID),
    Borrow_Date  DATE,
    Due_Date     DATE,                              -- deadline
    Return_Date  DATE NULL,                         -- day it actually came back (empty until returned)
    Is_Lost      BIT NOT NULL DEFAULT 0,            -- 1 = reported lost (kept for history)
    Lost_Date    DATE NULL,                         -- day it was reported lost
    Return_Notes NVARCHAR(500) NULL                 -- how a lost book was returned
);
GO

-- Categories (must match the names in the app's dropdowns)
INSERT INTO TBL_Category (Category_Name)
VALUES ('IT'), ('Fictions'), ('History'), ('Science'), ('Non-Fictions');

-- A little sample data so the main screen isn't empty
INSERT INTO TBL_Books (Title, Author, Category_ID, Description)
VALUES ('Clean Code', 'Robert C. Martin', 1, 'A handbook of agile software craftsmanship.'),
       ('Noli Me Tangere', 'Jose Rizal', 2, 'A novel about colonial Philippines.');
INSERT INTO TBL_Book_Copies (Book_ID) VALUES (1), (1), (2);
INSERT INTO TBL_Users (FirstName, LastName, ContactNumber, Student_ID)
VALUES ('Juan', 'Dela Cruz', '09123456789', '2024-0001');
GO
