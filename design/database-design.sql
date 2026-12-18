-- DESIGN ONLY. Not a migration; never applied by the generator.
-- Run only in separately provisioned EMPTY design databases, if explicitly needed.
-- All timestamps UTC; all amounts whole RUB; application supplies values.
-- No CREATE DATABASE, DROP, cross-database FK or data changes.

USE [IdentityDb];
GO
CREATE TABLE [dbo].[Users] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Username] nvarchar(64) NOT NULL,
    [NormalizedUsername] nvarchar(64) NOT NULL,
    [PasswordHash] nvarchar(512) NOT NULL,
    [Role] varchar(5) NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Users_NormalizedUsername] UNIQUE ([NormalizedUsername]),
    CONSTRAINT [CK_Users_1] CHECK (Role IN ('User', 'Admin')),
    CONSTRAINT [CK_Users_2] CHECK (LEN(LTRIM(RTRIM(Username))) > 0),
    CONSTRAINT [CK_Users_3] CHECK (LEN(NormalizedUsername) > 0)
);
GO
CREATE TABLE [dbo].[UserProfiles] (
    [UserId] int NOT NULL,
    [AvatarUrl] nvarchar(max) NOT NULL,
    [Description] nvarchar(60) NOT NULL,
    [Email] nvarchar(254) NOT NULL,
    [Country] nvarchar(100) NOT NULL,
    [City] nvarchar(100) NOT NULL,
    [Street] nvarchar(200) NOT NULL,
    [House] nvarchar(32) NOT NULL,
    [Apartment] nvarchar(32) NOT NULL,
    [PickupPoint] nvarchar(300) NOT NULL,
    [ShowFavorites] bit NOT NULL,
    [ShowOrderHistory] bit NOT NULL,
    [ShowStats] bit NOT NULL,
    CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([UserId])
);
GO
CREATE TABLE [dbo].[OutboxMessages] (
    [EventId] uniqueidentifier NOT NULL,
    [EventType] varchar(64) NOT NULL,
    [SchemaVersion] int NOT NULL,
    [EntityId] int NOT NULL,
    [ActorUserId] int NULL,
    [OccurredAt] datetime2(3) NOT NULL,
    [PayloadJson] nvarchar(max) NOT NULL,
    [TraceParent] varchar(55) NULL,
    [TraceState] varchar(512) NULL,
    [PublishedAt] datetime2(3) NULL,
    [Attempts] int NOT NULL,
    [NextAttemptAt] datetime2(3) NOT NULL,
    [LastErrorCode] varchar(64) NULL,
    CONSTRAINT [PK_OutboxMessages] PRIMARY KEY ([EventId]),
    CONSTRAINT [CK_OutboxMessages_1] CHECK (SchemaVersion > 0),
    CONSTRAINT [CK_OutboxMessages_2] CHECK (Attempts >= 0),
    CONSTRAINT [CK_OutboxMessages_3] CHECK (ISJSON(PayloadJson) = 1)
);
GO
CREATE INDEX [IX_OutboxMessages_1] ON [dbo].[OutboxMessages] (NextAttemptAt, OccurredAt) WHERE PublishedAt IS NULL;
GO
ALTER TABLE [dbo].[UserProfiles] ADD CONSTRAINT [FK_UserProfiles_UserId] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users] ([Id]) ON DELETE CASCADE;
GO

USE [StoreDb];
GO
CREATE TABLE [dbo].[Books] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Title] nvarchar(300) NOT NULL,
    [Author] nvarchar(200) NOT NULL,
    [Price] bigint NOT NULL,
    [Stock] int NOT NULL,
    [Description] nvarchar(1000) NOT NULL,
    [ImageUrl] nvarchar(max) NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL,
    [IsHidden] bit NOT NULL,
    [DeletedAt] datetime2(3) NULL,
    [RowVersion] rowversion NOT NULL,
    CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Books_1] CHECK (Price >= 0),
    CONSTRAINT [CK_Books_2] CHECK (Stock >= 0),
    CONSTRAINT [CK_Books_3] CHECK (LEN(LTRIM(RTRIM(Title))) > 0),
    CONSTRAINT [CK_Books_4] CHECK (LEN(LTRIM(RTRIM(Author))) > 0)
);
GO
CREATE TABLE [dbo].[Orders] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [Date] datetime2(3) NOT NULL,
    [TotalPrice] bigint NOT NULL,
    [DeliveryAddress] nvarchar(1000) NOT NULL,
    [IdempotencyKey] uniqueidentifier NOT NULL,
    [RequestHash] binary(32) NOT NULL,
    [StatisticsEventId] uniqueidentifier NOT NULL,
    CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Orders_UserId_IdempotencyKey] UNIQUE ([UserId], [IdempotencyKey]),
    CONSTRAINT [CK_Orders_1] CHECK (TotalPrice >= 0),
    CONSTRAINT [CK_Orders_2] CHECK (LEN(LTRIM(RTRIM(DeliveryAddress))) > 0)
);
GO
CREATE INDEX [IX_Orders_1] ON [dbo].[Orders] (UserId, Date DESC);
GO
CREATE TABLE [dbo].[OrderItems] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [OrderId] int NOT NULL,
    [BookId] int NOT NULL,
    [Quantity] int NOT NULL,
    [PriceAtMoment] bigint NOT NULL,
    CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_OrderItems_OrderId_BookId] UNIQUE ([OrderId], [BookId]),
    CONSTRAINT [CK_OrderItems_1] CHECK (Quantity > 0),
    CONSTRAINT [CK_OrderItems_2] CHECK (PriceAtMoment >= 0)
);
GO
CREATE INDEX [IX_OrderItems_1] ON [dbo].[OrderItems] (BookId);
GO
CREATE TABLE [dbo].[OutboxMessages] (
    [EventId] uniqueidentifier NOT NULL,
    [EventType] varchar(64) NOT NULL,
    [SchemaVersion] int NOT NULL,
    [EntityId] int NOT NULL,
    [ActorUserId] int NULL,
    [OccurredAt] datetime2(3) NOT NULL,
    [PayloadJson] nvarchar(max) NOT NULL,
    [TraceParent] varchar(55) NULL,
    [TraceState] varchar(512) NULL,
    [PublishedAt] datetime2(3) NULL,
    [Attempts] int NOT NULL,
    [NextAttemptAt] datetime2(3) NOT NULL,
    [LastErrorCode] varchar(64) NULL,
    CONSTRAINT [PK_OutboxMessages] PRIMARY KEY ([EventId]),
    CONSTRAINT [CK_OutboxMessages_1] CHECK (SchemaVersion > 0),
    CONSTRAINT [CK_OutboxMessages_2] CHECK (Attempts >= 0),
    CONSTRAINT [CK_OutboxMessages_3] CHECK (ISJSON(PayloadJson) = 1)
);
GO
CREATE INDEX [IX_OutboxMessages_1] ON [dbo].[OutboxMessages] (NextAttemptAt, OccurredAt) WHERE PublishedAt IS NULL;
GO
ALTER TABLE [dbo].[OrderItems] ADD CONSTRAINT [FK_OrderItems_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [dbo].[Orders] ([Id]) ON DELETE NO ACTION;
GO
ALTER TABLE [dbo].[OrderItems] ADD CONSTRAINT [FK_OrderItems_BookId] FOREIGN KEY ([BookId]) REFERENCES [dbo].[Books] ([Id]) ON DELETE NO ACTION;
GO

USE [CommunityDb];
GO
CREATE TABLE [dbo].[BookStates] (
    [BookId] int NOT NULL,
    [IsDeleted] bit NOT NULL,
    CONSTRAINT [PK_BookStates] PRIMARY KEY ([BookId])
);
GO
CREATE TABLE [dbo].[Comments] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [BookId] int NOT NULL,
    [UserId] int NOT NULL,
    [Author] nvarchar(64) NOT NULL,
    [Text] nvarchar(1000) NOT NULL,
    [Rating] tinyint NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL,
    [Version] bigint NOT NULL,
    CONSTRAINT [PK_Comments] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_Comments_BookId_UserId] UNIQUE ([BookId], [UserId]),
    CONSTRAINT [CK_Comments_1] CHECK (Rating BETWEEN 0 AND 10),
    CONSTRAINT [CK_Comments_2] CHECK (Version > 0)
);
GO
CREATE INDEX [IX_Comments_1] ON [dbo].[Comments] (UserId);
GO
CREATE TABLE [dbo].[CommentVotes] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CommentId] int NOT NULL,
    [UserId] int NOT NULL,
    [Value] smallint NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_CommentVotes] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_CommentVotes_CommentId_UserId] UNIQUE ([CommentId], [UserId]),
    CONSTRAINT [CK_CommentVotes_1] CHECK (Value IN (-1, 1))
);
GO
CREATE TABLE [dbo].[CommentReports] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CommentId] int NOT NULL,
    [UserId] int NOT NULL,
    [Status] varchar(16) NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_CommentReports] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_CommentReports_CommentId_UserId] UNIQUE ([CommentId], [UserId]),
    CONSTRAINT [CK_CommentReports_1] CHECK (Status = 'Open')
);
GO
CREATE TABLE [dbo].[FavoriteBooks] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [BookId] int NOT NULL,
    [UserId] int NOT NULL,
    [CreatedAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_FavoriteBooks] PRIMARY KEY ([Id]),
    CONSTRAINT [UQ_FavoriteBooks_UserId_BookId] UNIQUE ([UserId], [BookId])
);
GO
CREATE INDEX [IX_FavoriteBooks_1] ON [dbo].[FavoriteBooks] (BookId);
GO
CREATE TABLE [dbo].[OutboxMessages] (
    [EventId] uniqueidentifier NOT NULL,
    [EventType] varchar(64) NOT NULL,
    [SchemaVersion] int NOT NULL,
    [EntityId] int NOT NULL,
    [ActorUserId] int NULL,
    [OccurredAt] datetime2(3) NOT NULL,
    [PayloadJson] nvarchar(max) NOT NULL,
    [TraceParent] varchar(55) NULL,
    [TraceState] varchar(512) NULL,
    [PublishedAt] datetime2(3) NULL,
    [Attempts] int NOT NULL,
    [NextAttemptAt] datetime2(3) NOT NULL,
    [LastErrorCode] varchar(64) NULL,
    CONSTRAINT [PK_OutboxMessages] PRIMARY KEY ([EventId]),
    CONSTRAINT [CK_OutboxMessages_1] CHECK (SchemaVersion > 0),
    CONSTRAINT [CK_OutboxMessages_2] CHECK (Attempts >= 0),
    CONSTRAINT [CK_OutboxMessages_3] CHECK (ISJSON(PayloadJson) = 1)
);
GO
CREATE INDEX [IX_OutboxMessages_1] ON [dbo].[OutboxMessages] (NextAttemptAt, OccurredAt) WHERE PublishedAt IS NULL;
GO
CREATE TABLE [dbo].[ProcessedMessages] (
    [EventId] uniqueidentifier NOT NULL,
    [EventType] varchar(64) NOT NULL,
    [ActorUserId] int NULL,
    [ProcessedAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_ProcessedMessages] PRIMARY KEY ([EventId])
);
GO
ALTER TABLE [dbo].[Comments] ADD CONSTRAINT [FK_Comments_BookId] FOREIGN KEY ([BookId]) REFERENCES [dbo].[BookStates] ([BookId]) ON DELETE NO ACTION;
GO
ALTER TABLE [dbo].[FavoriteBooks] ADD CONSTRAINT [FK_FavoriteBooks_BookId] FOREIGN KEY ([BookId]) REFERENCES [dbo].[BookStates] ([BookId]) ON DELETE NO ACTION;
GO
ALTER TABLE [dbo].[CommentVotes] ADD CONSTRAINT [FK_CommentVotes_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [dbo].[Comments] ([Id]) ON DELETE CASCADE;
GO
ALTER TABLE [dbo].[CommentReports] ADD CONSTRAINT [FK_CommentReports_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [dbo].[Comments] ([Id]) ON DELETE CASCADE;
GO

USE [StatisticsDb];
GO
CREATE TABLE [dbo].[RegisteredUsers] (
    [UserId] int NOT NULL,
    [RegisteredAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_RegisteredUsers] PRIMARY KEY ([UserId])
);
GO
CREATE TABLE [dbo].[OrderFacts] (
    [OrderId] int NOT NULL,
    [UserId] int NOT NULL,
    [OrderedAt] datetime2(3) NOT NULL,
    [TotalPrice] bigint NOT NULL,
    [BooksCount] int NOT NULL,
    CONSTRAINT [PK_OrderFacts] PRIMARY KEY ([OrderId]),
    CONSTRAINT [CK_OrderFacts_1] CHECK (TotalPrice >= 0),
    CONSTRAINT [CK_OrderFacts_2] CHECK (BooksCount > 0)
);
GO
CREATE INDEX [IX_OrderFacts_1] ON [dbo].[OrderFacts] (UserId);
GO
CREATE TABLE [dbo].[ReviewFacts] (
    [CommentId] int NOT NULL,
    [UserId] int NOT NULL,
    [BookId] int NOT NULL,
    [Rating] tinyint NOT NULL,
    [Version] bigint NOT NULL,
    [IsDeleted] bit NOT NULL,
    [OccurredAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_ReviewFacts] PRIMARY KEY ([CommentId]),
    CONSTRAINT [CK_ReviewFacts_1] CHECK (Rating BETWEEN 0 AND 10),
    CONSTRAINT [CK_ReviewFacts_2] CHECK (Version > 0)
);
GO
CREATE INDEX [IX_ReviewFacts_1] ON [dbo].[ReviewFacts] (UserId) WHERE IsDeleted = 0;
GO
CREATE TABLE [dbo].[ProcessedMessages] (
    [EventId] uniqueidentifier NOT NULL,
    [EventType] varchar(64) NOT NULL,
    [ActorUserId] int NULL,
    [ProcessedAt] datetime2(3) NOT NULL,
    CONSTRAINT [PK_ProcessedMessages] PRIMARY KEY ([EventId])
);
GO
