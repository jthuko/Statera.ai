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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [Assignments] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NULL,
        [FacilityState] nvarchar(2) NOT NULL,
        [StartUtc] datetime2 NOT NULL,
        [EndUtc] datetime2 NOT NULL,
        [Notes] nvarchar(256) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Assignments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Assignment_EndAfterStart] CHECK ([EndUtc] > [StartUtc])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ActorUserId] nvarchar(max) NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [EntityType] nvarchar(max) NOT NULL,
        [EntityId] uniqueidentifier NULL,
        [TimestampUtc] datetime2 NOT NULL,
        [DataJson] nvarchar(max) NULL,
        [IpAddress] nvarchar(max) NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [DemandTemplates] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NULL,
        [Name] nvarchar(max) NOT NULL,
        [Role] nvarchar(100) NULL,
        [Notes] nvarchar(1000) NULL,
        [Status] int NOT NULL,
        [CreatedOn] datetime2 NOT NULL,
        [UpdatedOn] datetime2 NULL,
        [RowVersion] rowversion NULL,
        CONSTRAINT [PK_DemandTemplates] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [Facilities] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NOT NULL,
        [City] nvarchar(max) NOT NULL,
        [State] nvarchar(max) NOT NULL,
        [Zip] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Facilities] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [OvertimeRules] (
        [Id] uniqueidentifier NOT NULL,
        [DailyHoursThreshold] int NOT NULL,
        [WeeklyHoursThreshold] int NOT NULL,
        [OvertimeMultiplier] float NOT NULL,
        [HardBlock] bit NOT NULL,
        [PenaltyWeight] float NOT NULL,
        CONSTRAINT [PK_OvertimeRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [RolesCatalog] (
        [Id] uniqueidentifier NOT NULL,
        [Position] nvarchar(50) NOT NULL,
        [Description] nvarchar(max) NULL,
        CONSTRAINT [PK_RolesCatalog] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [RuleConstraints] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [Scope] int NOT NULL,
        [UnitId] uniqueidentifier NULL,
        [Role] nvarchar(max) NULL,
        [Type] int NOT NULL,
        [Value] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(max) NULL,
        [CreatedOn] datetime2 NOT NULL,
        [UpdatedOn] datetime2 NULL,
        CONSTRAINT [PK_RuleConstraints] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [ShiftSwaps] (
        [Id] uniqueidentifier NOT NULL,
        [ShiftId] uniqueidentifier NOT NULL,
        [FromStaffId] uniqueidentifier NOT NULL,
        [ToStaffId] uniqueidentifier NOT NULL,
        [RequestedUtc] datetime2 NOT NULL,
        [ApprovedUtc] datetime2 NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_ShiftSwaps] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [Staff] (
        [Id] uniqueidentifier NOT NULL,
        [FirstName] nvarchar(max) NOT NULL,
        [LastName] nvarchar(max) NOT NULL,
        [Email] nvarchar(450) NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NULL,
        [Role] nvarchar(max) NOT NULL,
        [EmploymentType] nvarchar(20) NOT NULL,
        [Active] bit NOT NULL,
        CONSTRAINT [PK_Staff] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [DemandTemplateDays] (
        [Id] uniqueidentifier NOT NULL,
        [DemandTemplateId] uniqueidentifier NOT NULL,
        [Day] int NOT NULL,
        [Required] int NOT NULL,
        CONSTRAINT [PK_DemandTemplateDays] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_DemandTemplateDays_DemandTemplates_DemandTemplateId] FOREIGN KEY ([DemandTemplateId]) REFERENCES [DemandTemplates] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [Schedules] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Start] date NOT NULL,
        [End] date NOT NULL,
        CONSTRAINT [PK_Schedules] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Schedules_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [Units] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Type] nvarchar(100) NULL,
        [Floor] nvarchar(50) NULL,
        [Capacity] int NULL,
        [Notes] nvarchar(1000) NULL,
        [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
        CONSTRAINT [PK_Units] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Units_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [StaffAvailabilities] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [DayOfWeek] int NOT NULL,
        [StartLocal] time NOT NULL,
        [EndLocal] time NOT NULL,
        CONSTRAINT [PK_StaffAvailabilities] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Availability_EndAfterStart] CHECK ([EndLocal] > [StartLocal]),
        CONSTRAINT [FK_StaffAvailabilities_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staff] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [StaffLicenses] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [IssuingState] nvarchar(2) NOT NULL,
        [LicenseType] nvarchar(450) NOT NULL,
        [LicenseNumber] nvarchar(32) NULL,
        [IssuedOn] date NULL,
        [ExpiresOn] date NULL,
        [IsActive] bit NOT NULL,
        [VerificationUrl] nvarchar(256) NULL,
        CONSTRAINT [PK_StaffLicenses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_StaffLicenses_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staff] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [TimeOffRequests] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [Type] nvarchar(max) NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [StartUtc] datetime2 NOT NULL,
        [EndUtc] datetime2 NOT NULL,
        [Reason] nvarchar(max) NULL,
        CONSTRAINT [PK_TimeOffRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_TimeOff_EndAfterStart] CHECK ([EndUtc] > [StartUtc]),
        CONSTRAINT [FK_TimeOffRequests_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staff] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE TABLE [ShiftTemplates] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Type] nvarchar(max) NOT NULL,
        [StartLocal] time NOT NULL,
        [EndLocal] time NOT NULL,
        [RequiredCount] int NOT NULL,
        [QualificationsCsv] nvarchar(max) NULL,
        CONSTRAINT [PK_ShiftTemplates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ShiftTemplates_Units_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [Units] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Assignments_StaffId_StartUtc] ON [Assignments] ([StaffId], [StartUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Assignments_UnitId] ON [Assignments] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DemandTemplateDays_DemandTemplateId_Day] ON [DemandTemplateDays] ([DemandTemplateId], [Day]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RolesCatalog_Position] ON [RolesCatalog] ([Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Schedules_FacilityId] ON [Schedules] ([FacilityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Schedules_UnitId] ON [Schedules] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ShiftTemplates_UnitId] ON [ShiftTemplates] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Staff_Email] ON [Staff] ([Email]) WHERE [Email] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Staff_UnitId] ON [Staff] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StaffAvailabilities_StaffId_DayOfWeek_StartLocal] ON [StaffAvailabilities] ([StaffId], [DayOfWeek], [StartLocal]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_StaffLicenses_StaffId_IssuingState_LicenseType_IsActive] ON [StaffLicenses] ([StaffId], [IssuingState], [LicenseType], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TimeOffRequests_StaffId_StartUtc] ON [TimeOffRequests] ([StaffId], [StartUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Units_FacilityId_Name] ON [Units] ([FacilityId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251118052931_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251118052931_InitialCreate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    IF SCHEMA_ID(N'staff') IS NULL EXEC(N'CREATE SCHEMA [staff];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    ALTER TABLE [Assignments] ADD [RoleId] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    ALTER TABLE [AspNetUsers] ADD [SystemRole] nvarchar(20) NOT NULL DEFAULT N'FacilityAdmin';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [ChatRooms] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NULL,
        [Type] nvarchar(10) NOT NULL DEFAULT N'Direct',
        [CreatedByUserId] nvarchar(max) NOT NULL,
        [CreatedUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ChatRooms] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [HelpArticles] (
        [Id] uniqueidentifier NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [TagsJson] nvarchar(max) NOT NULL DEFAULT N'[]',
        [SectionsJson] nvarchar(max) NOT NULL DEFAULT N'[]',
        [SortOrder] int NOT NULL,
        CONSTRAINT [PK_HelpArticles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [staff].[OpenShifts] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NULL,
        [Role] nvarchar(64) NOT NULL,
        [StartUtc] datetime2 NOT NULL,
        [EndUtc] datetime2 NOT NULL,
        [Notes] nvarchar(512) NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'Open',
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_OpenShifts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OpenShift_EndAfterStart] CHECK ([EndUtc] > [StartUtc])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [TimeClockEntries] (
        [Id] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [UnitId] uniqueidentifier NULL,
        [ClockInUtc] datetime2 NOT NULL,
        [ClockOutUtc] datetime2 NULL,
        [LunchOutUtc] datetime2 NULL,
        [LunchInUtc] datetime2 NULL,
        [IsManual] bit NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'ClockedIn',
        [Notes] nvarchar(500) NULL,
        [AdminNotes] nvarchar(500) NULL,
        [ReviewedByUserId] nvarchar(max) NULL,
        [ReviewedUtc] datetime2 NULL,
        [CorrectionNotes] nvarchar(max) NULL,
        [CorrectedClockInUtc] datetime2 NULL,
        [CorrectedClockOutUtc] datetime2 NULL,
        [CorrectedLunchOutUtc] datetime2 NULL,
        [CorrectedLunchInUtc] datetime2 NULL,
        CONSTRAINT [PK_TimeClockEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TimeClockEntries_Staff_StaffId] FOREIGN KEY ([StaffId]) REFERENCES [Staff] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [UserFacilityRoles] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [FacilityRole] nvarchar(30) NOT NULL,
        [AssignedUtc] datetime2 NOT NULL,
        [AssignedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_UserFacilityRoles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserFacilityRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_UserFacilityRoles_Facilities_FacilityId] FOREIGN KEY ([FacilityId]) REFERENCES [Facilities] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [ChatMessages] (
        [Id] uniqueidentifier NOT NULL,
        [RoomId] uniqueidentifier NOT NULL,
        [SenderUserId] nvarchar(max) NOT NULL,
        [Content] nvarchar(4000) NOT NULL,
        [SentUtc] datetime2 NOT NULL,
        [IsDeleted] bit NOT NULL,
        CONSTRAINT [PK_ChatMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChatMessages_ChatRooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [ChatRooms] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [ChatRoomMembers] (
        [Id] uniqueidentifier NOT NULL,
        [RoomId] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [JoinedUtc] datetime2 NOT NULL,
        [LastReadUtc] datetime2 NULL,
        CONSTRAINT [PK_ChatRoomMembers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ChatRoomMembers_ChatRooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [ChatRooms] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE TABLE [staff].[OpenShiftRequests] (
        [Id] uniqueidentifier NOT NULL,
        [OpenShiftId] uniqueidentifier NOT NULL,
        [StaffId] uniqueidentifier NOT NULL,
        [Status] nvarchar(20) NOT NULL DEFAULT N'Pending',
        [RequestedUtc] datetime2 NOT NULL,
        [ReviewedByUserId] nvarchar(450) NULL,
        [ReviewedUtc] datetime2 NULL,
        [Notes] nvarchar(512) NULL,
        CONSTRAINT [PK_OpenShiftRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OpenShiftRequests_OpenShifts_OpenShiftId] FOREIGN KEY ([OpenShiftId]) REFERENCES [staff].[OpenShifts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_ChatMessages_RoomId_SentUtc] ON [ChatMessages] ([RoomId], [SentUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ChatRoomMembers_RoomId_UserId] ON [ChatRoomMembers] ([RoomId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_HelpArticles_Category_SortOrder] ON [HelpArticles] ([Category], [SortOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OpenShiftRequests_OpenShiftId_StaffId] ON [staff].[OpenShiftRequests] ([OpenShiftId], [StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_OpenShiftRequests_StaffId] ON [staff].[OpenShiftRequests] ([StaffId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_OpenShifts_FacilityId_StartUtc] ON [staff].[OpenShifts] ([FacilityId], [StartUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_OpenShifts_Status] ON [staff].[OpenShifts] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_TimeClockEntries_FacilityId] ON [TimeClockEntries] ([FacilityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_TimeClockEntries_StaffId_ClockInUtc] ON [TimeClockEntries] ([StaffId], [ClockInUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE INDEX [IX_UserFacilityRoles_FacilityId] ON [UserFacilityRoles] ([FacilityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UserFacilityRoles_UserId_FacilityId] ON [UserFacilityRoles] ([UserId], [FacilityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225025628_AddOpenShifts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260225025628_AddOpenShifts', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [Phone] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [Address1] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [Address2] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [City] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [State] nvarchar(2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [Zip] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [DateOfBirth] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [EmergencyContactName] nvarchar(120) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [EmergencyContactPhone] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    ALTER TABLE [Staff] ADD [PhotoUrl] nvarchar(512) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260225143000_AddStaffProfile'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260225143000_AddStaffProfile', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    ALTER TABLE [Staff] ADD [CprExpiresOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    ALTER TABLE [Staff] ADD [GustoEmployeeId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    ALTER TABLE [Staff] ADD [LicenseExpiresOn] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    ALTER TABLE [Staff] ADD [LicenseNumber] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    ALTER TABLE [Staff] ADD [QuickBooksEmployeeId] nvarchar(128) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    CREATE TABLE [FacilityIntegrations] (
        [Id] uniqueidentifier NOT NULL,
        [FacilityId] uniqueidentifier NOT NULL,
        [Provider] nvarchar(40) NOT NULL,
        [AccessToken] nvarchar(max) NOT NULL,
        [RefreshToken] nvarchar(max) NULL,
        [ExpiresUtc] datetime2 NULL,
        [ExternalCompanyId] nvarchar(128) NULL,
        [MetadataJson] nvarchar(max) NULL,
        [CreatedUtc] datetime2 NOT NULL,
        [UpdatedUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FacilityIntegrations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FacilityIntegrations_FacilityId_Provider] ON [FacilityIntegrations] ([FacilityId], [Provider]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260227171207_AddStaffLicenseFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260227171207_AddStaffLicenseFields', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301000000_AddFacilityTrial'
)
BEGIN
    ALTER TABLE [Facilities] ADD [PlanStatus] nvarchar(20) NOT NULL DEFAULT N'Trial';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301000000_AddFacilityTrial'
)
BEGIN
    ALTER TABLE [Facilities] ADD [TrialEndsUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301000000_AddFacilityTrial'
)
BEGIN
    ALTER TABLE [Facilities] ADD [TrialStartUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301000000_AddFacilityTrial'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260301000000_AddFacilityTrial', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301120000_AddStripeTofacility'
)
BEGIN
    ALTER TABLE [Facilities] ADD [StripeCustomerId] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301120000_AddStripeTofacility'
)
BEGIN
    ALTER TABLE [Facilities] ADD [StripeSubscriptionId] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260301120000_AddStripeTofacility'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260301120000_AddStripeTofacility', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260302000000_AddPlanTierToFacility'
)
BEGIN
    ALTER TABLE [Facilities] ADD [PlanTier] nvarchar(20) NOT NULL DEFAULT N'Growth';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260302000000_AddPlanTierToFacility'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260302000000_AddPlanTierToFacility', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214173522_AddDemoLeads'
)
BEGIN
    CREATE TABLE [DemoLeads] (
        [Id] uniqueidentifier NOT NULL,
        [SubmittedUtc] datetime2 NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [FullName] nvarchar(100) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [Phone] nvarchar(32) NOT NULL,
        [Facility] nvarchar(150) NOT NULL,
        [FacilityType] nvarchar(80) NOT NULL,
        [Employees] int NOT NULL,
        [Message] nvarchar(1000) NULL,
        [Ref] nvarchar(48) NULL,
        [UtmSource] nvarchar(120) NULL,
        [UtmMedium] nvarchar(120) NULL,
        [UtmCampaign] nvarchar(120) NULL,
        [UtmTerm] nvarchar(120) NULL,
        [UtmContent] nvarchar(120) NULL,
        CONSTRAINT [PK_DemoLeads] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214173522_AddDemoLeads'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214173522_AddDemoLeads', N'10.0.16');
END;

COMMIT;
GO

