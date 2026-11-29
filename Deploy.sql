IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(450) NOT NULL,
    [PasswordHash] nvarchar(max) NOT NULL,
    [Role] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);

CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261110071144_CreateUserTable', N'9.0.22');

ALTER TABLE [Users] ADD [Email] nvarchar(max) NULL DEFAULT N'';

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261115100339_AddEmailToUser', N'9.0.22');

DECLARE @var sysname;
SELECT @var = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Users]') AND [c].[name] = N'Email');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Users] DROP CONSTRAINT [' + @var + '];');
ALTER TABLE [Users] ALTER COLUMN [Email] nvarchar(450) NOT NULL;

CREATE UNIQUE INDEX [IX_Users_Email] ON [Users] ([Email]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261115102118_MakeEmaiIndexAndUnique', N'9.0.22');

DROP INDEX [IX_Users_Username] ON [Users];

DECLARE @var1 sysname;
SELECT @var1 = [d].[name]
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Users]') AND [c].[name] = N'Username');
IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [Users] DROP CONSTRAINT [' + @var1 + '];');
ALTER TABLE [Users] ALTER COLUMN [Username] nvarchar(max) NOT NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261115135400_UpdateUsernameFromUniqueToRequired', N'9.0.22');

CREATE TABLE [PasswordResetTokens] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [TokenHash] nvarchar(max) NOT NULL,
    [ExpiresAt] datetime2 NOT NULL,
    [UsedAt] datetime2 NULL,
    CONSTRAINT [PK_PasswordResetTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_PasswordResetTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_PasswordResetTokens_UserId] ON [PasswordResetTokens] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261115181713_CreatePasswordResetToken', N'9.0.22');

ALTER TABLE [Users] ADD [ProfilePicture] nvarchar(max) NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261117105600_AddProfilePictureToUser', N'9.0.22');

CREATE TABLE [Budgets] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [InitialBalance] decimal(18,2) NOT NULL,
    [StartDate] datetime2 NOT NULL,
    [TargetDate] datetime2 NOT NULL,
    [AllowanceMode] nvarchar(max) NOT NULL,
    [CustomDailyAllowance] decimal(18,2) NULL,
    [Status] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Budgets] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Budgets_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Budgets_UserId] ON [Budgets] ([UserId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261125003647_AddBudgetTable', N'9.0.22');

CREATE TABLE [Expenses] (
    [Id] int NOT NULL IDENTITY,
    [BudgetId] int NOT NULL,
    [Title] nvarchar(max) NOT NULL,
    [Category] nvarchar(max) NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_Expenses] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Expenses_Budgets_BudgetId] FOREIGN KEY ([BudgetId]) REFERENCES [Budgets] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_Expenses_BudgetId] ON [Expenses] ([BudgetId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261125011622_AddExpenseTable', N'9.0.22');

CREATE TABLE [BalanceTransactions] (
    [Id] int NOT NULL IDENTITY,
    [BudgetId] int NOT NULL,
    [Type] int NOT NULL,
    [Amount] decimal(18,2) NOT NULL,
    [Description] nvarchar(max) NULL,
    [CreatedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_BalanceTransactions] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BalanceTransactions_Budgets_BudgetId] FOREIGN KEY ([BudgetId]) REFERENCES [Budgets] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_BalanceTransactions_BudgetId] ON [BalanceTransactions] ([BudgetId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261125023429_AddBalanceTransactionTable', N'9.0.22');

CREATE TABLE [BudgetSlips] (
    [Id] int NOT NULL IDENTITY,
    [BudgetId] int NOT NULL,
    [InitialBalance] decimal(18,2) NOT NULL,
    [TotalAdded] decimal(18,2) NOT NULL,
    [TotalRemoved] decimal(18,2) NOT NULL,
    [TotalExpenses] decimal(18,2) NOT NULL,
    [FinalBalance] decimal(18,2) NOT NULL,
    [CompletedAt] datetime2 NOT NULL,
    CONSTRAINT [PK_BudgetSlips] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BudgetSlips_Budgets_BudgetId] FOREIGN KEY ([BudgetId]) REFERENCES [Budgets] ([Id]) ON DELETE NO ACTION
);

CREATE UNIQUE INDEX [IX_BudgetSlips_BudgetId] ON [BudgetSlips] ([BudgetId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261128061524_AddBudgetSlipTable', N'9.0.22');

ALTER TABLE [Budgets] ADD [CompletedAt] datetime2 NULL;

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261128062024_AddBudgetCompletedAt', N'9.0.22');

CREATE TABLE [BudgetSlipCategories] (
    [Id] int NOT NULL IDENTITY,
    [BudgetSlipId] int NOT NULL,
    [Category] nvarchar(max) NOT NULL,
    [TotalAmount] decimal(18,2) NOT NULL,
    CONSTRAINT [PK_BudgetSlipCategories] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_BudgetSlipCategories_BudgetSlips_BudgetSlipId] FOREIGN KEY ([BudgetSlipId]) REFERENCES [BudgetSlips] ([Id]) ON DELETE CASCADE
);

CREATE INDEX [IX_BudgetSlipCategories_BudgetSlipId] ON [BudgetSlipCategories] ([BudgetSlipId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261128083552_AddBudgetSlipCategoryTable', N'9.0.22');

COMMIT;
GO

