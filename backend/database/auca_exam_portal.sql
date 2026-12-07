-- AUCA Exam Portal: the whole database, tables and demo data, for SQL Server.
--
-- How to use it in SSMS:
--   1. Connect to (localdb)\MSSQLLocalDB (or your own SQL Server).
--   2. Open this file (File, Open, File) and press Execute (F5).
--   3. It creates the auca_exam_portal database with 45 tables and the demo accounts from backend/docs/accounts.md.
--
-- Running it again is safe: existing tables are kept and the demo data is only added to an empty database.
-- The portal creates the same database by itself on first start, so this file is only needed to look at or
-- load the data without running the portal. Regenerate it after a new migration (see "Database Script" in the README).

IF DB_ID(N'auca_exam_portal') IS NULL
    CREATE DATABASE [auca_exam_portal];
GO
USE [auca_exam_portal];
GO

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO

-- Tables, from the Entity Framework migrations.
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [StudentNumber] nvarchar(20) NULL,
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditEntries] (
        [Id] bigint NOT NULL IDENTITY,
        [OccurredAt] datetimeoffset NOT NULL,
        [UserId] nvarchar(max) NULL,
        [UserName] nvarchar(256) NULL,
        [Action] nvarchar(100) NOT NULL,
        [EntityType] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(100) NOT NULL,
        [Details] nvarchar(2000) NULL,
        CONSTRAINT [PK_AuditEntries] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [EmailMessages] (
        [Id] bigint NOT NULL IDENTITY,
        [To] nvarchar(256) NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Body] nvarchar(4000) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [SentAt] datetimeoffset NULL,
        [Attempts] int NOT NULL,
        [LastError] nvarchar(1000) NULL,
        CONSTRAINT [PK_EmailMessages] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Faculties] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(150) NOT NULL,
        CONSTRAINT [PK_Faculties] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [IntegrityDefaults] (
        [Id] int NOT NULL,
        [DefaultPreset] nvarchar(20) NOT NULL,
        [CampusNetworkRange] nvarchar(100) NULL,
        CONSTRAINT [PK_IntegrityDefaults] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [PortalSettings] (
        [Id] int NOT NULL,
        [InstitutionName] nvarchar(150) NOT NULL,
        [ShortName] nvarchar(20) NOT NULL,
        [AcademicYear] nvarchar(20) NOT NULL,
        [Semester] int NOT NULL,
        [AppealWindowDays] int NOT NULL,
        [EmailOnResultsPublished] bit NOT NULL,
        [EmailOnAppealDecided] bit NOT NULL,
        [MinimumPasswordLength] int NOT NULL,
        [Announcement] nvarchar(300) NULL,
        [AnnouncementEnabled] bit NOT NULL,
        [LogoBytes] varbinary(max) NULL,
        [LogoContentType] nvarchar(50) NULL,
        [LogoUpdatedAt] datetimeoffset NULL,
        CONSTRAINT [PK_PortalSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Rooms] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [Capacity] int NOT NULL,
        CONSTRAINT [PK_Rooms] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Accommodations] (
        [StudentId] nvarchar(450) NOT NULL,
        [ExtraTimePercent] int NOT NULL,
        [Note] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_Accommodations] PRIMARY KEY ([StudentId]),
        CONSTRAINT [FK_Accommodations_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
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
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Transcripts] (
        [Id] int NOT NULL IDENTITY,
        [StudentId] nvarchar(450) NOT NULL,
        [VerificationCode] nchar(12) NOT NULL,
        [IssuedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Transcripts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Transcripts_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Departments] (
        [Id] int NOT NULL IDENTITY,
        [FacultyId] int NOT NULL,
        [Name] nvarchar(150) NOT NULL,
        CONSTRAINT [PK_Departments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Departments_Faculties_FacultyId] FOREIGN KEY ([FacultyId]) REFERENCES [Faculties] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Courses] (
        [Id] int NOT NULL IDENTITY,
        [DepartmentId] int NOT NULL,
        [Code] nvarchar(16) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Credits] int NOT NULL,
        CONSTRAINT [PK_Courses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Courses_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [CourseLecturer] (
        [CourseId] int NOT NULL,
        [LecturerId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_CourseLecturer] PRIMARY KEY ([CourseId], [LecturerId]),
        CONSTRAINT [FK_CourseLecturer_AspNetUsers_LecturerId] FOREIGN KEY ([LecturerId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CourseLecturer_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Enrollment] (
        [CourseId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [EnrolledAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_Enrollment] PRIMARY KEY ([CourseId], [StudentId]),
        CONSTRAINT [FK_Enrollment_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Enrollment_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ExamSessions] (
        [Id] int NOT NULL IDENTITY,
        [CourseId] int NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [StartsAt] datetimeoffset NOT NULL,
        [DurationMinutes] int NOT NULL,
        [EndsAt] datetimeoffset NOT NULL,
        [RoomId] int NOT NULL,
        CONSTRAINT [PK_ExamSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExamSessions_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ExamSessions_Rooms_RoomId] FOREIGN KEY ([RoomId]) REFERENCES [Rooms] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Questions] (
        [Id] int NOT NULL IDENTITY,
        [CourseId] int NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        [Type] int NOT NULL,
        [Topic] nvarchar(100) NOT NULL,
        [Difficulty] int NOT NULL,
        [Marks] decimal(12,2) NOT NULL,
        [CreatedById] nvarchar(450) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [Status] int NOT NULL,
        [ReturnComment] nvarchar(2000) NULL,
        [NumericAnswer] decimal(18,6) NULL,
        [NumericTolerance] decimal(18,6) NULL,
        [TrueFalseAnswer] bit NULL,
        [MarkingGuidance] nvarchar(max) NULL,
        CONSTRAINT [PK_Questions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Questions_AspNetUsers_CreatedById] FOREIGN KEY ([CreatedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Questions_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Appeals] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [Reason] nvarchar(2000) NOT NULL,
        [SubmittedAt] datetimeoffset NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Response] nvarchar(2000) NULL,
        [DecidedById] nvarchar(max) NULL,
        [DecidedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Appeals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Appeals_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appeals_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [AttendanceRecords] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [MarkedById] nvarchar(450) NOT NULL,
        [MarkedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_AttendanceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AttendanceRecords_AspNetUsers_MarkedById] FOREIGN KEY ([MarkedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceRecords_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AttendanceRecords_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ExamIntegrityPolicies] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [PresetLevel] nvarchar(20) NOT NULL,
        [RandomizeQuestions] bit NOT NULL,
        [BlockCopyPaste] bit NOT NULL,
        [TrackTabSwitches] bit NOT NULL,
        [MaxTabSwitchesAllowed] int NULL,
        [EnforceFullscreen] bit NOT NULL,
        [ShowWatermark] bit NOT NULL,
        [RequireIpMatch] bit NOT NULL,
        [AllowedIpRange] nvarchar(100) NULL,
        CONSTRAINT [PK_ExamIntegrityPolicies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExamIntegrityPolicies_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Exams] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [CourseId] int NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [PublishedAt] datetimeoffset NULL,
        [PublishedContentJson] nvarchar(max) NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_Exams] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Exams_Courses_CourseId] FOREIGN KEY ([CourseId]) REFERENCES [Courses] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Exams_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [IncidentReports] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NULL,
        [Category] nvarchar(30) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [ReportedById] nvarchar(450) NOT NULL,
        [OccurredAt] datetimeoffset NOT NULL,
        [ReportedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_IncidentReports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IncidentReports_AspNetUsers_ReportedById] FOREIGN KEY ([ReportedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IncidentReports_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IncidentReports_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [IntegrityCases] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [Outcome] nvarchar(20) NOT NULL,
        [Notes] nvarchar(1000) NOT NULL,
        [DecidedById] nvarchar(450) NOT NULL,
        [DecidedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_IntegrityCases] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IntegrityCases_AspNetUsers_DecidedById] FOREIGN KEY ([DecidedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IntegrityCases_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IntegrityCases_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ResultEntries] (
        [Id] bigint NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [Score] decimal(7,2) NOT NULL,
        [MaxScore] decimal(7,2) NOT NULL,
        [RecordedAt] datetimeoffset NOT NULL,
        [RecordedById] nvarchar(max) NOT NULL,
        [Reason] nvarchar(300) NOT NULL,
        [PreviousHash] nchar(64) NOT NULL,
        [Hash] nchar(64) NOT NULL,
        CONSTRAINT [PK_ResultEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ResultEntries_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ResultEntries_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ResultPublications] (
        [ExamSessionId] int NOT NULL,
        [PublishedById] nvarchar(max) NOT NULL,
        [PublishedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ResultPublications] PRIMARY KEY ([ExamSessionId]),
        CONSTRAINT [FK_ResultPublications_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [SessionInvigilator] (
        [ExamSessionId] int NOT NULL,
        [InvigilatorId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_SessionInvigilator] PRIMARY KEY ([ExamSessionId], [InvigilatorId]),
        CONSTRAINT [FK_SessionInvigilator_AspNetUsers_InvigilatorId] FOREIGN KEY ([InvigilatorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SessionInvigilator_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [QuestionAcceptedAnswer] (
        [Id] int NOT NULL IDENTITY,
        [QuestionId] int NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_QuestionAcceptedAnswer] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_QuestionAcceptedAnswer_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [QuestionOption] (
        [Id] int NOT NULL IDENTITY,
        [QuestionId] int NOT NULL,
        [Text] nvarchar(max) NOT NULL,
        [DisplayOrder] int NOT NULL,
        [IsCorrect] bit NOT NULL,
        CONSTRAINT [PK_QuestionOption] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_QuestionOption_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [QuestionRubricCriterion] (
        [Id] int NOT NULL IDENTITY,
        [QuestionId] int NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [Marks] decimal(12,2) NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_QuestionRubricCriterion] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_QuestionRubricCriterion_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ExamPapers] (
        [Id] uniqueidentifier NOT NULL,
        [ExamId] int NOT NULL,
        [ExamSessionId] int NOT NULL,
        [CourseId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [SnapshotJson] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_ExamPapers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExamPapers_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ExamPapers_Exams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [Exams] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ExamSection] (
        [Id] int NOT NULL IDENTITY,
        [ExamId] int NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [DisplayOrder] int NOT NULL,
        CONSTRAINT [PK_ExamSection] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExamSection_Exams_ExamId] FOREIGN KEY ([ExamId]) REFERENCES [Exams] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [TranscriptLine] (
        [TranscriptId] int NOT NULL,
        [ResultEntryId] bigint NOT NULL,
        [ResultHash] nchar(64) NOT NULL,
        CONSTRAINT [PK_TranscriptLine] PRIMARY KEY ([TranscriptId], [ResultEntryId]),
        CONSTRAINT [FK_TranscriptLine_ResultEntries_ResultEntryId] FOREIGN KEY ([ResultEntryId]) REFERENCES [ResultEntries] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TranscriptLine_Transcripts_TranscriptId] FOREIGN KEY ([TranscriptId]) REFERENCES [Transcripts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [Attempts] (
        [Id] int NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [PaperId] uniqueidentifier NOT NULL,
        [Status] nvarchar(30) NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [SubmittedAt] datetimeoffset NULL,
        [SubmissionReference] nvarchar(32) NULL,
        [SessionToken] nvarchar(64) NOT NULL,
        [ExtraMinutes] int NOT NULL,
        [IpAddress] nvarchar(45) NULL,
        CONSTRAINT [PK_Attempts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Attempts_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Attempts_ExamPapers_PaperId] FOREIGN KEY ([PaperId]) REFERENCES [ExamPapers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Attempts_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [GradingSubmissions] (
        [Id] uniqueidentifier NOT NULL,
        [ExamSessionId] int NOT NULL,
        [CourseId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [AnswersJson] nvarchar(max) NOT NULL,
        [SubmittedAt] datetimeoffset NOT NULL,
        [RecordedAt] datetimeoffset NULL,
        [Version] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_GradingSubmissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_GradingSubmissions_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_GradingSubmissions_ExamPapers_Id] FOREIGN KEY ([Id]) REFERENCES [ExamPapers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ExamSectionQuestion] (
        [Id] int NOT NULL IDENTITY,
        [ExamSectionId] int NOT NULL,
        [QuestionId] int NOT NULL,
        CONSTRAINT [PK_ExamSectionQuestion] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExamSectionQuestion_ExamSection_ExamSectionId] FOREIGN KEY ([ExamSectionId]) REFERENCES [ExamSection] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ExamSectionQuestion_Questions_QuestionId] FOREIGN KEY ([QuestionId]) REFERENCES [Questions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [ExamSelectionRule] (
        [Id] int NOT NULL IDENTITY,
        [ExamSectionId] int NOT NULL,
        [Topic] nvarchar(100) NOT NULL,
        [Difficulty] int NOT NULL,
        [Count] int NOT NULL,
        [QuestionMarks] decimal(12,2) NOT NULL,
        [Type] int NULL,
        CONSTRAINT [PK_ExamSelectionRule] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ExamSelectionRule_ExamSection_ExamSectionId] FOREIGN KEY ([ExamSectionId]) REFERENCES [ExamSection] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [AttemptAnswers] (
        [Id] int NOT NULL IDENTITY,
        [AttemptId] int NOT NULL,
        [QuestionId] uniqueidentifier NOT NULL,
        [OptionIds] nvarchar(max) NOT NULL,
        [AnswerText] nvarchar(max) NULL,
        [LastSavedAt] datetimeoffset NOT NULL,
        CONSTRAINT [PK_AttemptAnswers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AttemptAnswers_Attempts_AttemptId] FOREIGN KEY ([AttemptId]) REFERENCES [Attempts] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [IntegrityEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [ExamSessionId] int NOT NULL,
        [StudentId] nvarchar(450) NOT NULL,
        [AttemptId] int NOT NULL,
        [EventType] nvarchar(30) NOT NULL,
        [Timestamp] datetimeoffset NOT NULL,
        [Details] nvarchar(500) NOT NULL,
        [Reviewed] bit NOT NULL,
        [ReviewedById] nvarchar(450) NULL,
        [ReviewedAt] datetimeoffset NULL,
        [ReviewNotes] nvarchar(1000) NULL,
        CONSTRAINT [PK_IntegrityEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_IntegrityEvents_AspNetUsers_ReviewedById] FOREIGN KEY ([ReviewedById]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IntegrityEvents_AspNetUsers_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IntegrityEvents_Attempts_AttemptId] FOREIGN KEY ([AttemptId]) REFERENCES [Attempts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_IntegrityEvents_ExamSessions_ExamSessionId] FOREIGN KEY ([ExamSessionId]) REFERENCES [ExamSessions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE TABLE [QuestionGrade] (
        [Id] int NOT NULL IDENTITY,
        [GradingSubmissionId] uniqueidentifier NOT NULL,
        [PaperQuestionId] uniqueidentifier NOT NULL,
        [Type] int NOT NULL,
        [MaxScore] decimal(12,2) NOT NULL,
        [Score] decimal(12,2) NULL,
        [Feedback] nvarchar(2000) NULL,
        [RubricScoresJson] nvarchar(max) NULL,
        CONSTRAINT [PK_QuestionGrade] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_QuestionGrade_GradingSubmissions_GradingSubmissionId] FOREIGN KEY ([GradingSubmissionId]) REFERENCES [GradingSubmissions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appeals_ExamSessionId_StudentId] ON [Appeals] ([ExamSessionId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appeals_Status] ON [Appeals] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Appeals_StudentId] ON [Appeals] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AspNetUsers_StudentNumber] ON [AspNetUsers] ([StudentNumber]) WHERE [StudentNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AttemptAnswers_AttemptId_QuestionId] ON [AttemptAnswers] ([AttemptId], [QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Attempts_ExamSessionId] ON [Attempts] ([ExamSessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Attempts_ExamSessionId_StudentId] ON [Attempts] ([ExamSessionId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Attempts_PaperId] ON [Attempts] ([PaperId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Attempts_StudentId] ON [Attempts] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Attempts_SubmissionReference] ON [Attempts] ([SubmissionReference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_AttendanceRecords_ExamSessionId_StudentId] ON [AttendanceRecords] ([ExamSessionId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_MarkedById] ON [AttendanceRecords] ([MarkedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AttendanceRecords_StudentId] ON [AttendanceRecords] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_EntityType_EntityId] ON [AuditEntries] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditEntries_OccurredAt] ON [AuditEntries] ([OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CourseLecturer_LecturerId] ON [CourseLecturer] ([LecturerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Courses_Code] ON [Courses] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Courses_DepartmentId] ON [Courses] ([DepartmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Departments_FacultyId_Name] ON [Departments] ([FacultyId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EmailMessages_SentAt_Attempts] ON [EmailMessages] ([SentAt], [Attempts]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Enrollment_StudentId] ON [Enrollment] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExamIntegrityPolicies_ExamSessionId] ON [ExamIntegrityPolicies] ([ExamSessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamPapers_CourseId] ON [ExamPapers] ([CourseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamPapers_ExamId] ON [ExamPapers] ([ExamId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExamPapers_ExamSessionId_StudentId] ON [ExamPapers] ([ExamSessionId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamPapers_StudentId] ON [ExamPapers] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Exams_CourseId] ON [Exams] ([CourseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Exams_ExamSessionId] ON [Exams] ([ExamSessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Exams_PublishedAt] ON [Exams] ([PublishedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamSection_ExamId_DisplayOrder] ON [ExamSection] ([ExamId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ExamSectionQuestion_ExamSectionId_QuestionId] ON [ExamSectionQuestion] ([ExamSectionId], [QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamSectionQuestion_QuestionId] ON [ExamSectionQuestion] ([QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamSelectionRule_ExamSectionId] ON [ExamSelectionRule] ([ExamSectionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamSessions_CourseId_StartsAt] ON [ExamSessions] ([CourseId], [StartsAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamSessions_RoomId_StartsAt] ON [ExamSessions] ([RoomId], [StartsAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ExamSessions_StartsAt] ON [ExamSessions] ([StartsAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Faculties_Name] ON [Faculties] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_GradingSubmissions_CourseId_RecordedAt_SubmittedAt] ON [GradingSubmissions] ([CourseId], [RecordedAt], [SubmittedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_GradingSubmissions_ExamSessionId] ON [GradingSubmissions] ([ExamSessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_GradingSubmissions_StudentId] ON [GradingSubmissions] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IncidentReports_ExamSessionId_OccurredAt] ON [IncidentReports] ([ExamSessionId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IncidentReports_ReportedById] ON [IncidentReports] ([ReportedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IncidentReports_StudentId] ON [IncidentReports] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityCases_DecidedById] ON [IntegrityCases] ([DecidedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_IntegrityCases_ExamSessionId_StudentId] ON [IntegrityCases] ([ExamSessionId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityCases_StudentId] ON [IntegrityCases] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityEvents_AttemptId_Timestamp] ON [IntegrityEvents] ([AttemptId], [Timestamp]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityEvents_ExamSessionId_Timestamp] ON [IntegrityEvents] ([ExamSessionId], [Timestamp]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityEvents_Reviewed] ON [IntegrityEvents] ([Reviewed]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityEvents_ReviewedById] ON [IntegrityEvents] ([ReviewedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_IntegrityEvents_StudentId] ON [IntegrityEvents] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QuestionAcceptedAnswer_QuestionId] ON [QuestionAcceptedAnswer] ([QuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_QuestionGrade_GradingSubmissionId_PaperQuestionId] ON [QuestionGrade] ([GradingSubmissionId], [PaperQuestionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QuestionGrade_Score] ON [QuestionGrade] ([Score]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QuestionOption_QuestionId_DisplayOrder] ON [QuestionOption] ([QuestionId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_QuestionRubricCriterion_QuestionId_DisplayOrder] ON [QuestionRubricCriterion] ([QuestionId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Questions_CourseId_Status_Topic_Difficulty] ON [Questions] ([CourseId], [Status], [Topic], [Difficulty]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Questions_CreatedById] ON [Questions] ([CreatedById]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Questions_Status] ON [Questions] ([Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ResultEntries_ExamSessionId_StudentId] ON [ResultEntries] ([ExamSessionId], [StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ResultEntries_Hash] ON [ResultEntries] ([Hash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ResultEntries_PreviousHash] ON [ResultEntries] ([PreviousHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ResultEntries_StudentId] ON [ResultEntries] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Rooms_Name] ON [Rooms] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SessionInvigilator_InvigilatorId] ON [SessionInvigilator] ([InvigilatorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_TranscriptLine_ResultEntryId] ON [TranscriptLine] ([ResultEntryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Transcripts_StudentId] ON [Transcripts] ([StudentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Transcripts_VerificationCode] ON [Transcripts] ([VerificationCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130161949_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130161949_InitialCreate', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    ALTER TABLE [AuditEntries] ADD [ChainPosition] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    ALTER TABLE [AuditEntries] ADD [Hash] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    ALTER TABLE [AuditEntries] ADD [IpAddress] nvarchar(45) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    ALTER TABLE [AuditEntries] ADD [PreviousHash] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    ALTER TABLE [AuditEntries] ADD [RequestId] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_AuditEntries_ChainPosition] ON [AuditEntries] ([ChainPosition]) WHERE [ChainPosition] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130201220_AuditChainAndAddress'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130201220_AuditChainAndAddress', N'10.0.15');
END;

COMMIT;
GO


BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261207131128_AddResultChainCheckpoint')
BEGIN
    CREATE TABLE [dbo].[ResultChainCheckpoints] (
        [Id] int NOT NULL,
        [EntryCount] int NOT NULL,
        [LastHash] nchar(64) NOT NULL,
        CONSTRAINT [PK_ResultChainCheckpoints] PRIMARY KEY ([Id])
    );

    INSERT INTO [dbo].[ResultChainCheckpoints] ([Id], [EntryCount], [LastHash])
    SELECT 1, COUNT(*), COALESCE(
        (SELECT TOP (1) [Hash] FROM [dbo].[ResultEntries] ORDER BY [Id] DESC),
        REPLICATE(N'0', 64))
    FROM [dbo].[ResultEntries];

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207131128_AddResultChainCheckpoint', N'10.0.15');
END;
COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM [__EFMigrationsHistory] WHERE [MigrationId] = N'20261207132629_EnableExternalResultCheckpoint')
BEGIN
    ALTER TABLE [dbo].[ResultChainCheckpoints] ADD [ExternalCheckpointEnabled] bit NOT NULL DEFAULT CAST(0 AS bit);

    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207132629_EnableExternalResultCheckpoint', N'10.0.15');
END;
COMMIT;
GO

IF EXISTS (SELECT 1 FROM [dbo].[AspNetUsers])
BEGIN
    PRINT 'auca_exam_portal already has data, so the demo data was not added.';
    SET NOEXEC ON;
END
GO
-- Demo data. Foreign keys are switched off while loading so tables can load in any order.
EXEC sp_MSforeachtable 'ALTER TABLE ? NOCHECK CONSTRAINT ALL';
GO
-- Accommodations (2 rows)
INSERT INTO [dbo].[Accommodations] ([StudentId], [ExtraTimePercent], [Note]) VALUES
(N'1852708a-aeb5-42e2-8739-5b84c9bb4533', 25, N'Student support office reference SSO-2026-014'),
(N'37af797c-202f-4244-883c-a8d66f4e5207', 50, N'Student support office reference SSO-2026-021');
GO
-- Appeals (3 rows)
SET IDENTITY_INSERT [dbo].[Appeals] ON;
INSERT INTO [dbo].[Appeals] ([Id], [ExamSessionId], [StudentId], [Reason], [SubmittedAt], [Status], [Response], [DecidedById], [DecidedAt]) VALUES
(1, 1, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'Question 6 accepted only one spelling of the keyword. I wrote the same keyword in capitals.', '2026-11-22T07:00:00.0000000+00:00', N'Rejected', N'Answers are compared without regard to capitals, and question 6 was marked correctly. The mark stands.', N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', '2026-11-24T07:00:00.0000000+00:00'),
(2, 1, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', N'My essay on interfaces received 4 of 10, but the rubric criteria for examples appear fully met. Please review question 8.', '2026-11-28T16:45:45.7486630+00:00', N'Open', NULL, NULL, NULL),
(3, 1, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', N'I believe my numeric answer of 4 bytes for question 5 was marked wrong. Please check it against the answer key.', '2026-11-29T16:45:45.7486646+00:00', N'Open', NULL, NULL, NULL);
SET IDENTITY_INSERT [dbo].[Appeals] OFF;
GO
-- AspNetRoles (6 rows)
INSERT INTO [dbo].[AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp]) VALUES
(N'1a896c22-75e3-4057-a9bb-5e3a6b5fb5e2', N'Administrator', N'ADMINISTRATOR', NULL),
(N'335a2067-6807-4554-a52a-2536904373d0', N'Student', N'STUDENT', NULL),
(N'44212113-fa73-42b9-a4ed-2d55d146c7ed', N'Moderator', N'MODERATOR', NULL),
(N'6cbde080-c2e4-4266-9f52-1ad97c14f4c4', N'Lecturer', N'LECTURER', NULL),
(N'8286858c-35a3-485c-865e-86f64075c843', N'ExamOfficer', N'EXAMOFFICER', NULL),
(N'99dacaac-b0d6-4e60-ad8f-ed489ccfbe01', N'Invigilator', N'INVIGILATOR', NULL);
GO
-- AspNetUserRoles (30 rows)
INSERT INTO [dbo].[AspNetUserRoles] ([UserId], [RoleId]) VALUES
(N'1b20aa07-d160-48e2-9aba-217923c1211f', N'1a896c22-75e3-4057-a9bb-5e3a6b5fb5e2'),
(N'14cf6bb3-ff12-49d2-9bba-58112508d150', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'171b46a5-df3b-4974-b741-a821d56e0e65', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'1852708a-aeb5-42e2-8739-5b84c9bb4533', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'2f9efe17-ed2e-40d3-a442-fc221655a291', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'37af797c-202f-4244-883c-a8d66f4e5207', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'4630270c-696b-4874-89ee-e96f30a7b14b', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'4aa1f335-2d3f-424f-93d0-7149eb691abc', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'58ff1034-ab7e-46fb-a305-ff1b1635922d', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'5f232997-53ef-4fcb-a326-90c33cbe76b2', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'71d7feaa-15ea-4f2b-bd7a-350b0888c817', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'7792f70a-c833-4df7-90ce-7966e6d903ed', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'aece9ec5-603f-49a7-803d-a897cda667fd', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'bc601537-c77e-470b-b4b4-83b4434973ff', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'd4a91a9a-2d84-436e-a979-a164e4ed6527', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'd6e62f6e-0f13-4323-b493-df2fc91d742c', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'e9983342-9d02-4610-9a1a-dd8c533b1e70', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'f39a6692-e419-458a-b8cd-cfd841580739', N'335a2067-6807-4554-a52a-2536904373d0'),
(N'e8d26554-6e03-4497-be5c-3048b9d764f4', N'44212113-fa73-42b9-a4ed-2d55d146c7ed'),
(N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'6cbde080-c2e4-4266-9f52-1ad97c14f4c4'),
(N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'8286858c-35a3-485c-865e-86f64075c843'),
(N'607bc14a-bebc-44c3-a726-ae946d3b6de4', N'99dacaac-b0d6-4e60-ad8f-ed489ccfbe01');
GO
-- AspNetUsers (30 rows)
INSERT INTO [dbo].[AspNetUsers] ([Id], [FullName], [StudentNumber], [UserName], [NormalizedUserName], [Email], [NormalizedEmail], [EmailConfirmed], [PasswordHash], [SecurityStamp], [ConcurrencyStamp], [PhoneNumber], [PhoneNumberConfirmed], [TwoFactorEnabled], [LockoutEnd], [LockoutEnabled], [AccessFailedCount]) VALUES
(N'14cf6bb3-ff12-49d2-9bba-58112508d150', N'Grace Uwera', N'25139', N's25139@auca.ac.rw', N'S25139@AUCA.AC.RW', N's25139@auca.ac.rw', N'S25139@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEN1xmbAmSQBJt1wdQz70IhMzzqpNW+B6oFpkCwLgTaMgTyzkgH79kI33ldQa1q39hg==', N'7X2XQV73IU75UTMJCDQEWY4OSYTAZ6FJ', N'c0cd4d85-b930-4a95-a031-6f86ef79c507', NULL, 0, 0, NULL, 1, 0),
(N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Jean Habimana', NULL, N'lecturer@auca.ac.rw', N'LECTURER@AUCA.AC.RW', N'lecturer@auca.ac.rw', N'LECTURER@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEKZV/mPdwYrdjm3I2gjzGB/GFm/adT7uR9rJ9tZSRbtBBweH6K01Vw1f6NiR8Gdu3Q==', N'PZTNJX6KO2IWWXHKX3WPS5YQ3AZYNIJD', N'653ee55e-825a-4418-b56f-1d80c1e0b4e7', NULL, 0, 0, NULL, 1, 0),
(N'171b46a5-df3b-4974-b741-a821d56e0e65', N'Olivier Habimana', N'25128', N's25128@auca.ac.rw', N'S25128@AUCA.AC.RW', N's25128@auca.ac.rw', N'S25128@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEJNiwgYu4fWjis66AJA5mHJZQSEugg5Pj5OIHksIkERKAUIbqlcz/ow4emVPw4Z/Aw==', N'X3KF4K4IGGABEH2XYL4ARJHHFPKU4S54', N'23dab1bd-7f0d-4b69-8cfb-3023a2f238ae', NULL, 0, 0, NULL, 1, 0),
(N'1852708a-aeb5-42e2-8739-5b84c9bb4533', N'Claudine Mukeshimana', N'25127', N's25127@auca.ac.rw', N'S25127@AUCA.AC.RW', N's25127@auca.ac.rw', N'S25127@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEP8pXSpSWzFb0wm2LC1X/y9wnJKfFaYhr/24AEOEdeeQSaMGn26Uz86AAkHB2WDgDQ==', N'N6NT5FG2VYZOOVT56D3SHXFU4KHM7663', N'31f5a54e-9226-41f6-b275-99af3ab8a236', NULL, 0, 0, NULL, 1, 0),
(N'1b20aa07-d160-48e2-9aba-217923c1211f', N'System Administrator', NULL, N'admin@auca.ac.rw', N'ADMIN@AUCA.AC.RW', N'admin@auca.ac.rw', N'ADMIN@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEFNH9GqOgCl2M5mX41mOBw0UPdQjLd2lqlKr2b7Pboh/UOb1iRB6q/Ax6Evj5MYPYQ==', N'ZZIVB42NXXWQK52JFIKWAIOKP2I5T65W', N'd139efe8-54ec-4efa-bbe1-b13076f8763b', NULL, 0, 0, NULL, 1, 0),
(N'2f9efe17-ed2e-40d3-a442-fc221655a291', N'Eric Mugisha', N'25124', N's25124@auca.ac.rw', N'S25124@AUCA.AC.RW', N's25124@auca.ac.rw', N'S25124@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEA2AuG+XXnjJfxln4FrYGk5K+BlyDXK8EfuUme+dZw5axuQGXUr64aldoD/GyxtzSg==', N'UMR2B6IFSMMTON2IKT2R4A4K6CMCTEAB', N'11963b1d-1f3a-430b-969c-8b4ffa7e454f', NULL, 0, 0, NULL, 1, 0),
(N'37af797c-202f-4244-883c-a8d66f4e5207', N'Divine Umutoni', N'25133', N's25133@auca.ac.rw', N'S25133@AUCA.AC.RW', N's25133@auca.ac.rw', N'S25133@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEOY6kA4CR3IOqnmIlb5tf0G0otlKqeLS7RxbbQo3r0Ry4bEqfXzY/p0EVDV5jwm9MQ==', N'3UWY6YYYQLWXA36WWISB35CW5AWHPILG', N'd3e76d3d-ab45-49bb-8184-36537b4f077a', NULL, 0, 0, NULL, 1, 0),
(N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'Grace Uwase', NULL, N'officer@auca.ac.rw', N'OFFICER@AUCA.AC.RW', N'officer@auca.ac.rw', N'OFFICER@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEB7pupijDiHNdjd6GlKkwBFXV6zsVd0Xx/xY2D3iwudyPkGVhqjB7wtUqaI+8IldxA==', N'22GRW6V2IWSPUC2EMWFDUYWECW3DABJH', N'b78125e4-1579-4fe8-945e-65af75d733e7', NULL, 0, 0, NULL, 1, 0),
(N'4630270c-696b-4874-89ee-e96f30a7b14b', N'Thierry Mugabo', N'25138', N's25138@auca.ac.rw', N'S25138@AUCA.AC.RW', N's25138@auca.ac.rw', N'S25138@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEGQPsvA6cPkZazYNLNYF/JkFWZaFmAsaE9rSwKQWd5WxTTfcdbV6AScUIkNAfGmVsA==', N'HTH5UU43SNXZ3HIUA7HHGK65VVHZB6G3', N'eee6e57f-805a-43bb-8af4-bbcdc0de8b46', NULL, 0, 0, NULL, 1, 0),
(N'4aa1f335-2d3f-424f-93d0-7149eb691abc', N'Sandrine Ingabire', N'25129', N's25129@auca.ac.rw', N'S25129@AUCA.AC.RW', N's25129@auca.ac.rw', N'S25129@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEBU2VFwcWBlnpGiZDTgxEFE/1mU0ZpXZyX2MIui0WVnNDgjK91eMvJRldFgUJfyavw==', N'BQUD4TDAS4RFCUG2V2DSGSVQ4NHLCUDX', N'838849c7-bdd6-4937-a3ef-0e8cad5c9807', NULL, 0, 0, NULL, 1, 0),
(N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', N'Diane Uwimana', N'25125', N's25125@auca.ac.rw', N'S25125@AUCA.AC.RW', N's25125@auca.ac.rw', N'S25125@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEBPIQWkrTqAW4eGU6vsD7cqb6sCVUT/fPsyoecwuLHL3duWHKP0dzjCci3ypsCxWNQ==', N'OJS4UIE2YFEC7A32VNNXVJ6SZD4XRR2Y', N'd87d91a6-022b-47d7-bf82-1aba79e9197a', NULL, 0, 0, NULL, 1, 0),
(N'58ff1034-ab7e-46fb-a305-ff1b1635922d', N'Christian Manzi', N'25146', N's25146@auca.ac.rw', N'S25146@AUCA.AC.RW', N's25146@auca.ac.rw', N'S25146@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEKclpJSI0sDwwaZmXyBC/FRkzMHZYWfGV/LXZ2hgGjRgZCcDYwwwc1U3EC7MqHUIOw==', N'UWECWT5CS3OCHLL2TQXN3CXXSYTDRAGQ', N'6ac3a4d3-5b17-49b2-8006-bd14bc174e87', NULL, 0, 0, NULL, 1, 0),
(N'5f232997-53ef-4fcb-a326-90c33cbe76b2', N'Patrick Nshimiyimana', N'25130', N's25130@auca.ac.rw', N'S25130@AUCA.AC.RW', N's25130@auca.ac.rw', N'S25130@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAENWQhH8a4U9e4FpxEBILTUQOcJE1hlaXwhEFsjrf3ybFTNazy+ufuTfRE6mHhpgdPA==', N'CYVDZX33VCQLHRLIAHWFBPC5RSRA23QV', N'e5187b49-7a6b-4aae-98b0-5e38a678a8b3', NULL, 0, 0, NULL, 1, 0),
(N'607bc14a-bebc-44c3-a726-ae946d3b6de4', N'Patrick Niyonzima', NULL, N'invigilator@auca.ac.rw', N'INVIGILATOR@AUCA.AC.RW', N'invigilator@auca.ac.rw', N'INVIGILATOR@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAECzTJrKFIRUyngkA32Ye59WUvQDV4frcsQBNzRYD0rtRZoi4k0K5UeqaZ2Et64THUA==', N'OPPKXEXMCJJKLKPQ3QNIARTT7SKDW5O6', N'917dc452-70a3-4202-8e83-16c069eeb0b9', NULL, 0, 0, NULL, 1, 0),
(N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', N'Fabrice Iradukunda', N'25136', N's25136@auca.ac.rw', N'S25136@AUCA.AC.RW', N's25136@auca.ac.rw', N'S25136@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEEK6R0lZbtnVsjIiUewK3KuRcWXgIxWZCfzrSisW6ELp22TAAexT9ecdKHiNLjRIgQ==', N'LQOMXRSJLBSNKH64WMZUDI2DQ2N6UTOH', N'16b3e790-df17-4743-aaac-c59b09f3d736', NULL, 0, 0, NULL, 1, 0),
(N'71d7feaa-15ea-4f2b-bd7a-350b0888c817', N'Nadine Uwamahoro', N'25147', N's25147@auca.ac.rw', N'S25147@AUCA.AC.RW', N's25147@auca.ac.rw', N'S25147@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEEFcgvbncSOGzzUlrAUhbxbU25XugBBaKKvSgt8Hz8EEhIr3fZd7bHQNFwqVSGKP0g==', N'IL3PK66DOV4KKLNR5ZUBEH7E4JXW2YUM', N'8abf60e8-2a45-49fd-9697-bd4422122215', NULL, 0, 0, NULL, 1, 0),
(N'7792f70a-c833-4df7-90ce-7966e6d903ed', N'Liliane Umuhoza', N'25145', N's25145@auca.ac.rw', N'S25145@AUCA.AC.RW', N's25145@auca.ac.rw', N'S25145@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEDHUUuTSVDc/r5Z79TSIGs5ZvRPEMwedd0jyhi3wk4EH0gcQ99W0XTl01SHw8vgc+w==', N'O3ONJPPWG5KEAWYGDV2MT246Q46R4NU2', N'59401381-d9b8-493d-b8db-dfbb47526058', NULL, 0, 0, NULL, 1, 0),
(N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', N'Aimee Kayitesi', N'25141', N's25141@auca.ac.rw', N'S25141@AUCA.AC.RW', N's25141@auca.ac.rw', N'S25141@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEPpVirsZwsjlQXd+mD+/aOtgh+7uqZcvtMZc+4rl5oub3yF+w6aOYVx6lmTeuJ3zig==', N'FAA22BDYG3QNLSTDN3ZKCX2MSBKR6LWQ', N'3fd32bf1-5ac6-469b-b2a9-b5a6aafe07a8', NULL, 0, 0, NULL, 1, 0),
(N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'Kevin Ndayisaba', N'25126', N's25126@auca.ac.rw', N'S25126@AUCA.AC.RW', N's25126@auca.ac.rw', N'S25126@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEJGssEyIdnSNNvkUw5+3T16m05nokinVaF5BJHU4vPlPUbKLSpCaUkz9vD6aHhkQcg==', N'D2B74I5K25XVQLKB4B53THAYW45EWJCL', N'd755b030-3965-444e-bddb-fcf6c9bf0a37', NULL, 0, 0, NULL, 1, 0),
(N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', N'Aline Iradukunda', N'25123', N'student@auca.ac.rw', N'STUDENT@AUCA.AC.RW', N'student@auca.ac.rw', N'STUDENT@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEKTMsYeE1AEbUKdISx461m9P8I56niHnji4VsEp5CxA1SWoL93coUhhIiyNmcvVTVA==', N'7MDEPLFZHXG6M6U3QDMIRQERWBA4IPVH', N'64cd6655-6150-4600-ac63-166ff02653bc', NULL, 0, 0, NULL, 1, 0),
(N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', N'Jean Paul Twizeyimana', N'25140', N's25140@auca.ac.rw', N'S25140@AUCA.AC.RW', N's25140@auca.ac.rw', N'S25140@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEKBFuVHnYyBrOPY8AfPHEN4hNDQF8+gDWkIjYP1v6q98kPVX55okzv2Q8rTX/rXolw==', N'HZIMNPVTIDUYUWK5O6QRZ5QA73J37ZA5', N'19c84b49-dbdf-490d-aa02-6c644bbe5f85', NULL, 0, 0, NULL, 1, 0),
(N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', N'Clarisse Nyirahabimana', N'25137', N's25137@auca.ac.rw', N'S25137@AUCA.AC.RW', N's25137@auca.ac.rw', N'S25137@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAECGEuXIszY+AakTEWrS/CmAWjD36tSck0qItuqo+j+/qocJxXf0qHaZ2ZHzz4erRXw==', N'4I24CODBSLXPKFP6XDD3X77BQNTJZ4FH', N'4d68575a-ac37-46c7-a19d-2b00d15e6c6c', NULL, 0, 0, NULL, 1, 0),
(N'aece9ec5-603f-49a7-803d-a897cda667fd', N'Samuel Ndikumana', N'25144', N's25144@auca.ac.rw', N'S25144@AUCA.AC.RW', N's25144@auca.ac.rw', N'S25144@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEJCwaaz/TYwwv2cNagt02ImbvEA4UmGkwbadedzl1rDelyUJZ0qOF+kz2DJeAhKSrw==', N'JLGQGPTKLSZHLDONVIS6XRIGMFQRJI4O', N'cd7e9c52-1fc3-44e3-9817-a76704c4978b', NULL, 0, 0, NULL, 1, 0),
(N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', N'Emmanuel Hakizimana', N'25134', N's25134@auca.ac.rw', N'S25134@AUCA.AC.RW', N's25134@auca.ac.rw', N'S25134@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEJDii5x7Qtmlq4PBZWWetALZjXkiFrgFndEeXM+WxpLMd0taYGbKtaQhezjJhjFypw==', N'5UPW2HUR6K5D7I4UH37W3NWBGVSURZHK', N'338b4a60-426f-43a1-ad2e-8da4faef688d', NULL, 0, 0, NULL, 1, 0),
(N'bc601537-c77e-470b-b4b4-83b4434973ff', N'Esperance Mukamana', N'25143', N's25143@auca.ac.rw', N'S25143@AUCA.AC.RW', N's25143@auca.ac.rw', N'S25143@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEEjk20NkbCsuUf+T/ujnxbz3J88FuEsvx2ZsAwql7aviL6VEZO1ITOxrRmPxQaQyMw==', N'MFK26JBQKONGL5I7GDOCHL5QJ6DHCQDV', N'8ac01d5b-3cdb-44bb-a94d-ccc6febe51bf', NULL, 0, 0, NULL, 1, 0),
(N'd4a91a9a-2d84-436e-a979-a164e4ed6527', N'Yves Niyigena', N'25132', N's25132@auca.ac.rw', N'S25132@AUCA.AC.RW', N's25132@auca.ac.rw', N'S25132@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAELGMl7ccFSEABfnuIgdjLZ09WPwQsoloGL/avdIgzdmlGIT4JNx8k9c434gujC5+rA==', N'4XP4DKDBKD3JZXRQ2YWILZ2FEPKK23JS', N'ed844731-3eb6-46d9-9aa0-827f8ecd4d30', NULL, 0, 0, NULL, 1, 0),
(N'd6e62f6e-0f13-4323-b493-df2fc91d742c', N'Ange Mutoni', N'25135', N's25135@auca.ac.rw', N'S25135@AUCA.AC.RW', N's25135@auca.ac.rw', N'S25135@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEDKQDQzViG+IIisBQ3KQjAWYSeX4K0L0ahaunkJRpjNZyXlw3DbuopqXq2DF6oqBJQ==', N'RDCSIT3F6EGWFF2VZHWDJPHB75HHKSEK', N'd3e60c52-a3ea-4f51-a2d7-1621487e6667', NULL, 0, 0, NULL, 1, 0),
(N'e8d26554-6e03-4497-be5c-3048b9d764f4', N'Esther Mukamana', NULL, N'moderator@auca.ac.rw', N'MODERATOR@AUCA.AC.RW', N'moderator@auca.ac.rw', N'MODERATOR@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEDTr5MohHfy8d4XYBH4F5mbmfRYKOLvrRcYplHK1BqHHtime1keZ830x16dL1LA4Ng==', N'W5CUYHB6Q4METJINTD6C4VQGICQSVOME', N'beece8a9-226f-41b2-a02a-3fbdd331ea86', NULL, 0, 0, NULL, 1, 0),
(N'e9983342-9d02-4610-9a1a-dd8c533b1e70', N'Didier Bizimana', N'25142', N's25142@auca.ac.rw', N'S25142@AUCA.AC.RW', N's25142@auca.ac.rw', N'S25142@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAEG1vf8E9NuOc6yMTRVafnq0dgQR1J3S+Entr7sa8WxFO9PllV65a4jk7/oP7fEkYog==', N'EAUEVMW6Z7FC4JTCFXJQOW7JNGROFRS4', N'785b567f-122e-4923-8ae3-2aa51995a958', NULL, 0, 0, NULL, 1, 0),
(N'f39a6692-e419-458a-b8cd-cfd841580739', N'Josiane Uwase', N'25131', N's25131@auca.ac.rw', N'S25131@AUCA.AC.RW', N's25131@auca.ac.rw', N'S25131@AUCA.AC.RW', 1, N'AQAAAAIAAYagAAAAECXIlDaLtMbVtefC/sooQW+zdb5PSee7/pqASRtSce6okWWwJ0YZKINFHVixVWdoMw==', N'WAWR2Z6QE37S7U24KGFZCSKMY4DL55HT', N'58c6cceb-583c-42be-998c-6b660fcd73e2', NULL, 0, 0, NULL, 1, 0);
GO
-- AttemptAnswers (232 rows)
SET IDENTITY_INSERT [dbo].[AttemptAnswers] ON;
INSERT INTO [dbo].[AttemptAnswers] ([Id], [AttemptId], [QuestionId], [OptionIds], [AnswerText], [LastSavedAt]) VALUES
(1, 1, '56058119-e23f-4a26-874b-cc8594a5fc63', N'["47287aa5-0e82-48f0-a7ed-bfdafa37a2d0","eab0fe71-c15d-4219-9e1e-a1416f6b5aac"]', NULL, '2026-11-28T07:41:00.0000000+00:00'),
(2, 1, '1d520eb9-386d-40fe-a84f-f7831cfc06d2', N'["3fa87e95-987d-4d75-8cc3-ba44c84a39ca"]', NULL, '2026-11-28T07:41:00.0000000+00:00'),
(3, 1, '9fbb6ad6-86a1-4d58-bed2-d301e786033d', N'[]', N'4.000000', '2026-11-28T07:41:00.0000000+00:00'),
(4, 1, 'c1978057-d177-4fbd-9a75-f0e3be43a755', N'[]', N'True', '2026-11-28T07:41:00.0000000+00:00'),
(5, 1, '02af5a27-b9cd-4e2d-ad99-10460428f965', N'[]', N'base', '2026-11-28T07:41:00.0000000+00:00'),
(6, 1, '93af177e-4d01-4b6b-8a97-bc3aaf180b7b', N'["851ada1d-2ce6-4a50-b429-04e479f8997b"]', NULL, '2026-11-28T07:41:00.0000000+00:00'),
(7, 1, '7dfc9060-6666-43e9-8755-d43d0ba35a1d', N'[]', N'Singleton', '2026-11-28T07:41:00.0000000+00:00'),
(8, 1, 'a6d2182c-5eac-43b7-98cd-bd49297ff3f1', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:41:00.0000000+00:00'),
(9, 2, '52263645-e30c-4270-80b9-284c5eb02639', N'[]', N'4.000000', '2026-11-28T07:46:00.0000000+00:00'),
(10, 2, '18b8e35c-93fa-4868-87e1-5bfface9c35f', N'[]', N'False', '2026-11-28T07:46:00.0000000+00:00'),
(11, 2, 'fb6aea4f-c69c-4240-8a77-2776f4a850cd', N'[]', N'Singleton', '2026-11-28T07:46:00.0000000+00:00'),
(12, 2, '8998204f-047d-45b6-9068-be33acfd0922', N'["0d313312-ac0d-4705-9b37-1924568da89a","dfa66107-df23-4bd1-8755-ba3cc88735de"]', NULL, '2026-11-28T07:46:00.0000000+00:00'),
(13, 2, 'fc3e3e05-b9bc-49e5-8971-486923b17191', N'["613d480e-8ed4-4594-b384-8ad0d5647a30"]', NULL, '2026-11-28T07:46:00.0000000+00:00'),
(14, 2, '908f59fb-45ed-4d18-8317-0b8678fb7af2', N'[]', N'base', '2026-11-28T07:46:00.0000000+00:00'),
(15, 2, '5fefaec6-e034-4155-839a-0237c1776c10', N'["6bbbd392-4223-4f54-91da-b4485c60350f"]', NULL, '2026-11-28T07:46:00.0000000+00:00'),
(16, 2, 'a5873567-de3a-4d68-bc5e-155fbc97b76d', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:46:00.0000000+00:00'),
(17, 3, '374dc78d-7ea9-4f73-a275-7fa19a63ce05', N'[]', N'not sure', '2026-11-28T07:55:00.0000000+00:00'),
(18, 3, '6fd5a6a5-8c88-47e7-99ce-a9442c0ae6c7', N'[]', N'False', '2026-11-28T07:55:00.0000000+00:00'),
(19, 3, '4db2e145-c9fb-4856-aea8-f4dc65c3196f', N'[]', N'6.000000', '2026-11-28T07:55:00.0000000+00:00'),
(20, 3, '9e1b15b8-94d7-43e1-b7aa-abf1bb4badf9', N'["dad9cc1c-fa5b-4a8e-990a-8a80e9b2a731"]', NULL, '2026-11-28T07:55:00.0000000+00:00'),
(21, 3, '624c5305-b8ae-4de4-827a-b5aad172b638', N'[]', N'base', '2026-11-28T07:55:00.0000000+00:00'),
(22, 3, '9b039cb8-56c5-42db-9fce-00220478b2f0', N'["88c9ba0e-3498-4cca-8de2-6c1213f5e55f"]', NULL, '2026-11-28T07:55:00.0000000+00:00'),
(23, 3, '76c1f217-047d-4f16-beba-f82b7a21d5c7', N'["5ad379b3-006a-49af-a913-cff97322ecec","f49a872f-0659-4e72-aaf0-97b73ab51ad9"]', NULL, '2026-11-28T07:55:00.0000000+00:00'),
(24, 3, 'a23d3035-b34c-478f-840f-d36d213c6f79', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:55:00.0000000+00:00'),
(25, 4, '24467bf2-f11f-467a-8e5c-64e837f61bd2', N'[]', N'not sure', '2026-11-28T07:36:00.0000000+00:00'),
(26, 4, '9f341686-9d70-4bb4-8b84-c1b2b6a2e887', N'["97a8d4e0-a77c-4105-9248-37ee36494916"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(27, 4, '589cb3cb-a4ad-4eac-9696-9f162bea5789', N'[]', N'False', '2026-11-28T07:36:00.0000000+00:00'),
(28, 4, '51bdaf3a-96b1-418c-b367-a85daee63221', N'[]', N'Singleton', '2026-11-28T07:36:00.0000000+00:00'),
(29, 4, '49275176-6d2d-4476-b980-ac8587beb582', N'[]', N'6.000000', '2026-11-28T07:36:00.0000000+00:00'),
(30, 4, 'b04146f4-513a-4263-8f3f-3c129ce4d9d8', N'["597f205b-e592-48b1-a47e-233f6a0f72bb"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(31, 4, '15093c7c-c6f4-4b2d-b499-ed90259265a9', N'["623d13b1-ee64-4209-814a-6bb15ab488e6","dedf6070-b6c3-4561-b1c8-4c69319a8702"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(32, 4, '50ab693f-2feb-4e97-841c-60225fa6d238', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:36:00.0000000+00:00'),
(33, 5, '9078d04e-8299-4000-99a6-131c37cd4cf1', N'[]', N'4.000000', '2026-11-28T07:36:00.0000000+00:00'),
(34, 5, 'c8772cb1-e0de-41f0-8c2e-6cc2302ca288', N'[]', N'base', '2026-11-28T07:36:00.0000000+00:00'),
(35, 5, '6f789556-efde-4868-acf2-8ac09682d09a', N'["d5ecfd5a-df0a-40ed-b511-b896d86bc6c4","0e75e6d7-e638-4ff4-b923-fa292a82782f"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(36, 5, '9242f009-166a-42a6-bf1d-cc5950961d76', N'["fee27e3a-4f16-4900-927b-fd05b951dadf"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(37, 5, '5115dc44-2f28-4616-a4d8-33084be2ce9f', N'[]', N'True', '2026-11-28T07:36:00.0000000+00:00'),
(38, 5, 'd71c5133-b4b0-422a-b6a7-fd4f5f9fe8a0', N'[]', N'Singleton', '2026-11-28T07:36:00.0000000+00:00'),
(39, 5, '636c9b43-b241-4c35-959a-9518bb164efb', N'["0fb3fef9-1ce5-43bb-a2ce-3f3ff24ba12c"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(40, 5, '3a6d6982-a075-4774-8601-cd6b70fc3719', N'[]', N'Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.', '2026-11-28T07:36:00.0000000+00:00'),
(41, 6, '2a031d2a-9132-4db6-a5df-2fb88781bcc5', N'["dc5905de-2d8f-4fed-9d54-66be449d1e64"]', NULL, '2026-11-28T07:44:00.0000000+00:00'),
(42, 6, 'aa6f9832-0f25-4e20-81c5-7f98068c9582', N'[]', N'base', '2026-11-28T07:44:00.0000000+00:00'),
(43, 6, 'fe1d5fed-65f3-4734-88d6-72a2bd2bf5cb', N'["21a7536f-9ab1-42b7-8a32-ef1a277bebd5"]', NULL, '2026-11-28T07:44:00.0000000+00:00'),
(44, 6, '5a228dd6-0949-4afb-a18f-ccc92cdc2f6f', N'["a56b8bac-37f1-445b-b44e-227539a6468e","8771ca43-8ea0-4ff7-93aa-70eea26868c0"]', NULL, '2026-11-28T07:44:00.0000000+00:00'),
(45, 6, '5d0de82c-0c9c-49cd-8129-63658c44e244', N'[]', N'4.000000', '2026-11-28T07:44:00.0000000+00:00'),
(46, 6, '6c4f996e-f2cc-4d23-9bdc-769d766c9dc2', N'[]', N'Singleton', '2026-11-28T07:44:00.0000000+00:00'),
(47, 6, 'ac7a2be9-5af2-407a-b380-26fc2d2e84b4', N'[]', N'False', '2026-11-28T07:44:00.0000000+00:00'),
(48, 6, '899aa2aa-8607-4063-aaac-620f6fc6700b', N'[]', N'Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.', '2026-11-28T07:44:00.0000000+00:00'),
(49, 7, '95450035-8775-4d30-adf0-adc47e583d7f', N'[]', N'Singleton', '2026-11-28T07:45:00.0000000+00:00'),
(50, 7, '7d96fb31-7a61-4404-8916-596edc05b960', N'["7b42cb51-1ec3-490b-bd63-ea36c8c071c6"]', NULL, '2026-11-28T07:45:00.0000000+00:00'),
(51, 7, 'aebc65a0-0238-499c-950d-b7a7be68d032', N'["16c76881-733e-499d-9466-66fe62f2d39c"]', NULL, '2026-11-28T07:45:00.0000000+00:00'),
(52, 7, '1c51ef24-6a7e-42e3-9294-bccdadb4133f', N'[]', N'base', '2026-11-28T07:45:00.0000000+00:00'),
(53, 7, 'fc57f659-4735-46a5-b4b2-d12ffef31a10', N'[]', N'False', '2026-11-28T07:45:00.0000000+00:00'),
(54, 7, '0cc903ba-34b9-49c2-8730-68480360a032', N'["4919c956-22ff-491f-988b-51a0ba812d4f"]', NULL, '2026-11-28T07:45:00.0000000+00:00'),
(55, 7, '4e496878-3ec8-4a2b-8221-221bf83032af', N'[]', N'6.000000', '2026-11-28T07:45:00.0000000+00:00'),
(56, 7, 'fca2762c-5d88-4ac4-a87a-b5c33880829a', N'[]', N'Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.', '2026-11-28T07:45:00.0000000+00:00'),
(57, 8, '656ab756-9739-409a-9638-f5342e800ee6', N'[]', N'False', '2026-11-28T07:44:00.0000000+00:00'),
(58, 8, '3e5af771-261a-42ec-8e64-e2129c90f896', N'["28497edc-d0a8-4785-938c-579b49fe7384"]', NULL, '2026-11-28T07:44:00.0000000+00:00'),
(59, 8, '7216d220-48d1-45d7-995b-d2251d8f0000', N'[]', N'Singleton', '2026-11-28T07:44:00.0000000+00:00'),
(60, 8, 'ee05ca3e-a41e-49dd-b239-b29eaa86be56', N'[]', N'base', '2026-11-28T07:44:00.0000000+00:00'),
(61, 8, '292a9555-7f45-4f49-b2f6-d7f41c17d78e', N'[]', N'4.000000', '2026-11-28T07:44:00.0000000+00:00'),
(62, 8, '034a2692-154c-4c34-83f1-e6b2f6aaef68', N'["d7fc86b2-c71b-4950-bcbe-cbe06807ad02","829aca6b-5256-4c71-a72c-94ca812d1436"]', NULL, '2026-11-28T07:44:00.0000000+00:00'),
(63, 8, 'bdcf922f-c565-44cc-a575-5ce374fe2c21', N'["bb45c6e9-a100-4bc6-9cdf-35a3ef1b137d"]', NULL, '2026-11-28T07:44:00.0000000+00:00'),
(64, 8, 'd8b56362-0bce-44bc-a33f-ef9101174237', N'[]', N'Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.', '2026-11-28T07:44:00.0000000+00:00'),
(65, 9, 'd1dae058-bfe5-4bb9-8ed1-de604e3531c7', N'[]', N'Singleton', '2026-11-28T07:46:00.0000000+00:00'),
(66, 9, '3be8445f-898e-4fcb-8e57-dbeb37a7d59b', N'["cb17af39-164a-4636-aeff-de7305ed8945"]', NULL, '2026-11-28T07:46:00.0000000+00:00'),
(67, 9, '484cb34a-4c70-4a44-bfcf-fe1051434f4d', N'["c8748dfc-0d17-463d-b938-b40e4074a4ca","ef71b583-f6d5-4218-a3e6-ff5b1ff1e740","0ba80dac-7e26-4dee-b251-5360731327bb"]', NULL, '2026-11-28T07:46:00.0000000+00:00'),
(68, 9, 'fd8b513f-3222-46f9-8369-1da874c7111a', N'[]', N'True', '2026-11-28T07:46:00.0000000+00:00'),
(69, 9, '18bc7fd3-c4c3-4ac4-854c-0c9398a128cf', N'[]', N'6.000000', '2026-11-28T07:46:00.0000000+00:00'),
(70, 9, '2f475d9e-f597-430e-82fd-0b16e4e71c08', N'["5059a4d0-23be-4885-b345-5d286da1679f"]', NULL, '2026-11-28T07:46:00.0000000+00:00'),
(71, 9, '00a9d962-e7b0-41b0-ada5-57703d892972', N'[]', N'not sure', '2026-11-28T07:46:00.0000000+00:00'),
(72, 9, 'dd2abe63-451c-4c80-9554-ff88f48776bc', N'[]', N'I think interfaces are like abstract classes without code. Use interfaces most of the time.', '2026-11-28T07:46:00.0000000+00:00'),
(73, 10, '25496325-0343-428a-a28c-102a91eab2a5', N'["5cb1045f-4944-407c-9dbc-137df1283e1e","1cdcb820-f59d-493a-bbc5-9a7b3f527137"]', NULL, '2026-11-28T07:47:00.0000000+00:00'),
(74, 10, '1ccdb4e3-bba3-44fe-a3c4-8d7be7ac03d0', N'[]', N'Singleton', '2026-11-28T07:47:00.0000000+00:00'),
(75, 10, 'b01f634c-c484-4519-9140-ed5dd35f3289', N'[]', N'6.000000', '2026-11-28T07:47:00.0000000+00:00'),
(76, 10, 'ee5f8886-5b7f-43d6-b005-e53e62109146', N'["d8f7d175-f7aa-4133-ab01-d12e54b65d56"]', NULL, '2026-11-28T07:47:00.0000000+00:00'),
(77, 10, '7aee9e61-966f-4af6-b9e2-ed67b9972b1b', N'["b46976c7-689c-4f58-9d0b-ccd346cb2f9a"]', NULL, '2026-11-28T07:47:00.0000000+00:00'),
(78, 10, 'fb6e9e8a-085e-4efe-9957-c1535acaca25', N'[]', N'True', '2026-11-28T07:47:00.0000000+00:00'),
(79, 10, '1c0ccb08-dae7-4fe6-a5d1-932b6bcd0ad9', N'[]', N'base', '2026-11-28T07:47:00.0000000+00:00'),
(80, 10, 'd46ed6b2-e406-481d-947d-b51e4f46ae2b', N'[]', N'Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.', '2026-11-28T07:47:00.0000000+00:00'),
(81, 11, 'ccb5742b-5135-45da-b778-906629cd7bcc', N'[]', N'not sure', '2026-11-28T07:43:00.0000000+00:00'),
(82, 11, 'b2daf0dd-f1bb-4fc8-8db8-c1e30866b0bc', N'["e7f8d044-0787-4552-9983-07a829f37a2f"]', NULL, '2026-11-28T07:43:00.0000000+00:00'),
(83, 11, '1dd3c0df-eda2-454d-9495-d946ea6890ca', N'[]', N'Singleton', '2026-11-28T07:43:00.0000000+00:00'),
(84, 11, '5dc3c438-daa0-4e8b-99aa-2b022bfc9fbd', N'["6acdc38f-1fdb-4636-9a98-2f5790df22d3"]', NULL, '2026-11-28T07:43:00.0000000+00:00'),
(85, 11, '8dd2fa53-8541-419a-8876-04c52720e0c6', N'[]', N'False', '2026-11-28T07:43:00.0000000+00:00'),
(86, 11, 'e52a8cd7-e2af-45fe-913e-2ef1508613c1', N'["0f2c120b-01cc-4428-8cff-a0a04768e6b7","5b06568d-7ace-49e9-9f53-756f3f33215d"]', NULL, '2026-11-28T07:43:00.0000000+00:00'),
(87, 11, '1ee5c703-04b2-4192-b274-69734d8cb461', N'[]', N'4.000000', '2026-11-28T07:43:00.0000000+00:00'),
(88, 11, 'cffeead5-c38f-4122-844a-00250c9ce7f1', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:43:00.0000000+00:00'),
(89, 12, 'afdb8bad-395c-4e46-b507-5febee5ce6a3', N'["8a0c1e7e-8b20-45fa-a448-8d8d5cfb2fe1"]', NULL, '2026-11-28T07:49:00.0000000+00:00'),
(90, 12, '7ed101f2-d322-44c5-8ccd-23f478453023', N'[]', N'Singleton', '2026-11-28T07:49:00.0000000+00:00'),
(91, 12, 'cf520695-968a-41c2-8d02-373f0b475a94', N'[]', N'6.000000', '2026-11-28T07:49:00.0000000+00:00'),
(92, 12, '22396d9a-12b2-4cb4-ab83-01fba9f0c0e3', N'["27ae3d6e-f6b3-4d2a-8e11-79cee861aebe"]', NULL, '2026-11-28T07:49:00.0000000+00:00'),
(93, 12, '215a0ace-47f8-4804-b647-9ab21fa3af41', N'[]', N'False', '2026-11-28T07:49:00.0000000+00:00'),
(94, 12, '1b824517-519f-4dee-ab3e-dd1b20d3e0c0', N'[]', N'not sure', '2026-11-28T07:49:00.0000000+00:00'),
(95, 12, '0c82d2b0-74f4-49e7-8a4d-5ffbc0d126e7', N'["51436fc2-f720-4f36-8d56-9787cfd3b013","c9697030-0cd9-465d-9c36-6f2a327500d5"]', NULL, '2026-11-28T07:49:00.0000000+00:00'),
(96, 12, '815e0369-c071-405b-a031-6ab2e18b4916', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:49:00.0000000+00:00'),
(97, 13, '2550ce4f-bc79-45f8-9cd1-317de4e0dcb2', N'[]', N'True', '2026-11-28T07:42:00.0000000+00:00'),
(98, 13, '3fd1c428-70d7-4fa6-9699-9ca9bf549b4a', N'["d2de2213-bade-44d6-82f5-6ce5a71c8c26"]', NULL, '2026-11-28T07:42:00.0000000+00:00'),
(99, 13, '5df85502-611c-4472-a35f-2262f51ab958', N'[]', N'base', '2026-11-28T07:42:00.0000000+00:00'),
(100, 13, 'c101bb66-e9a3-4afd-abb4-3a46b4d5f8fc', N'[]', N'6.000000', '2026-11-28T07:42:00.0000000+00:00'),
(101, 13, '6e0594e2-b0a1-4661-80cd-421ed8033e2c', N'[]', N'not sure', '2026-11-28T07:42:00.0000000+00:00'),
(102, 13, '0c5bd40e-41e6-4ef8-978c-27eccd23b3ff', N'["2eaa6a79-9992-4f12-9681-b90ba3c9c5d0"]', NULL, '2026-11-28T07:42:00.0000000+00:00'),
(103, 13, '70d5d4a7-8031-4cd8-9d53-e7c2eefc941f', N'["d6efee47-3968-4447-a9e5-84cd7ec81705"]', NULL, '2026-11-28T07:42:00.0000000+00:00'),
(104, 13, '83ea171b-53c1-4565-af2c-2d45989cf2e4', N'[]', N'An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability.', '2026-11-28T07:42:00.0000000+00:00'),
(105, 14, '78f5df64-5a54-4f7b-b502-ab722cf4dc99', N'["08cb3997-f892-4222-9642-5c06bf55a75d"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(106, 14, '02c0dc66-983c-45cc-93f5-740172f13f28', N'[]', N'4.000000', '2026-11-28T07:37:00.0000000+00:00'),
(107, 14, '7f705bad-5fcd-48c5-b57d-3012d67d0b73', N'["4264c4e6-1fcf-473e-bc5b-b315589e9c8b","1edff897-624b-4a0a-aabf-d3c381fa9a29"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(108, 14, 'a5b2c375-6215-4529-9959-d0f4208dc861', N'[]', N'base', '2026-11-28T07:37:00.0000000+00:00'),
(109, 14, '98725464-97be-48a6-b341-82254cb798b1', N'[]', N'False', '2026-11-28T07:37:00.0000000+00:00'),
(110, 14, '1fd2a602-db2d-4dd8-9ecb-cb436439efc9', N'[]', N'not sure', '2026-11-28T07:37:00.0000000+00:00'),
(111, 14, 'c980abd0-38b6-4913-8835-769f7de9cf26', N'["4873ec50-5d19-4675-91c8-f312176b39d6"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(112, 14, 'de6e6755-0cb7-4d68-9976-9b2d4fdf2395', N'[]', N'Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.', '2026-11-28T07:37:00.0000000+00:00'),
(113, 15, '1fba9a69-d23a-49b8-b72f-206f13c6035b', N'["7dc78993-965d-4a0d-bfad-6e334c93c198"]', NULL, '2026-11-28T07:48:00.0000000+00:00'),
(114, 15, 'e6d3aa31-a1c5-4629-86ff-90621ad1cdf8', N'[]', N'base', '2026-11-28T07:48:00.0000000+00:00'),
(115, 15, 'dc598643-0221-4f8a-96e8-0eb4b6a39808', N'[]', N'True', '2026-11-28T07:48:00.0000000+00:00'),
(116, 15, 'fd76c1b0-9a8b-46cf-b1e5-46119b921c92', N'["54695bc9-bee3-439b-a3d3-9d6c6a1ef5c6","3f6a6409-b988-4d16-82d5-04ba97bfb330"]', NULL, '2026-11-28T07:48:00.0000000+00:00'),
(117, 15, '36f8b300-de4b-46b9-89f4-3cd30a011903', N'[]', N'4.000000', '2026-11-28T07:48:00.0000000+00:00'),
(118, 15, 'e7afbd14-33f2-40f9-bf0b-f2803e205313', N'[]', N'not sure', '2026-11-28T07:48:00.0000000+00:00'),
(119, 15, 'ffeb87af-0522-4713-81ad-03fe9e4b1f1b', N'["7257e3c4-d97b-45c7-a881-6d388c61a342"]', NULL, '2026-11-28T07:48:00.0000000+00:00'),
(120, 15, '4f2e2143-8b74-455a-8373-1b7ddc459c83', N'[]', N'Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.', '2026-11-28T07:48:00.0000000+00:00'),
(121, 16, '396ddfc8-7900-43df-b64b-d571bb77745f', N'[]', N'not sure', '2026-11-28T07:34:00.0000000+00:00'),
(122, 16, 'a1236ecf-3716-4eba-bf2f-45f447155bb6', N'[]', N'False', '2026-11-28T07:34:00.0000000+00:00'),
(123, 16, '9364e61a-c201-446c-bf20-9f75df8b6ffa', N'["1bbef8f5-4dac-4329-83e9-e855b9900a42"]', NULL, '2026-11-28T07:34:00.0000000+00:00'),
(124, 16, 'c1c2c18c-9eb5-46c2-a6d6-437f8012226b', N'["9d37f231-63b2-474e-b29f-bf74d5a12832"]', NULL, '2026-11-28T07:34:00.0000000+00:00'),
(125, 16, '6076e9e8-4b0d-4bd2-a0cb-69d9aaac2e9c', N'["51e7c0df-84aa-4861-9dbf-c328a042c92d","67d67966-f346-467c-bb87-d1676646ee7f","6976e4fa-f7c1-4dc9-a27d-a6a98e972215"]', NULL, '2026-11-28T07:34:00.0000000+00:00'),
(126, 16, '3886bbff-b885-4894-99c9-a6e2747aae32', N'[]', N'not sure', '2026-11-28T07:34:00.0000000+00:00'),
(127, 16, 'c0fc1edb-cab0-44de-8a4e-06dca69ee031', N'[]', N'6.000000', '2026-11-28T07:34:00.0000000+00:00'),
(128, 16, 'db765733-f735-4b52-8d7d-75c98ac5c9a6', N'[]', N'Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.', '2026-11-28T07:34:00.0000000+00:00'),
(129, 17, 'f43f090d-921d-47e2-92f9-a6273df9d49b', N'[]', N'not sure', '2026-11-28T07:37:00.0000000+00:00'),
(130, 17, '2a6400f1-3d7e-4678-9ad2-88c5c1d34ae7', N'[]', N'False', '2026-11-28T07:37:00.0000000+00:00'),
(131, 17, 'cbc3fad9-10f1-4fac-ad4b-6c52de3860ef', N'[]', N'6.000000', '2026-11-28T07:37:00.0000000+00:00'),
(132, 17, '41aad07b-0a64-4b63-a89b-30e7d157837c', N'["ff6d59b8-253e-484e-8ca3-9ff799c2b3dc"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(133, 17, '6008b1a6-7ae4-4cb6-ab56-069ab0bf7122', N'[]', N'Singleton', '2026-11-28T07:37:00.0000000+00:00'),
(134, 17, '91857f75-6207-4d15-8ffd-17115ecd5aee', N'["3a21eae4-30e0-419a-b4a1-a4eb7916bb6e","1481f3b6-15f6-4632-9acc-f4e72d24430d","fd5e35be-a6e4-4cb5-a128-bc3091755c99"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(135, 17, 'cac74910-740c-493a-a637-fa583f315fd0', N'["22c8d512-2137-47f5-8015-9249d19a7ca6"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(136, 17, '0c6288d3-b4bb-4a6b-93a7-c7dc794ac590', N'[]', N'Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation.', '2026-11-28T07:37:00.0000000+00:00'),
(137, 18, 'f11c1dd8-6fac-4004-824e-72b6b9e76194', N'[]', N'False', '2026-11-28T07:37:00.0000000+00:00'),
(138, 18, 'ede77e06-b355-4ffe-b79e-398832c128ce', N'[]', N'not sure', '2026-11-28T07:37:00.0000000+00:00'),
(139, 18, 'caf2cbc8-a0c8-4c64-8225-a73de1499402', N'["ea9b3505-2b0d-469f-a79e-c3ce6cddf6f1"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(140, 18, 'd1de18ba-0583-4399-a0dc-4e92cb44d1ac', N'["35cc5461-db39-4a03-9761-433ce9005b09"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(141, 18, 'bf40bf9f-8209-475c-b52d-8f5310b6c16f', N'[]', N'4.000000', '2026-11-28T07:37:00.0000000+00:00'),
(142, 18, 'c0b2a488-8c2f-434b-88a1-939c0f4e4e0e', N'[]', N'not sure', '2026-11-28T07:37:00.0000000+00:00'),
(143, 18, 'aaa7a6e2-5f1a-47fa-b2f0-a0c7eb5d94e3', N'["e8539fff-d61f-4d5c-a2de-a7b2eec26f9d","92938fec-d673-4fd2-a650-a02a50c01ca4"]', NULL, '2026-11-28T07:37:00.0000000+00:00'),
(144, 18, '8bdf6618-50d9-41e2-8b09-48287d136015', N'[]', N'I think interfaces are like abstract classes without code. Use interfaces most of the time.', '2026-11-28T07:37:00.0000000+00:00'),
(145, 19, 'b356fb8c-894e-4a45-b0d7-6175f9f05905', N'["21db3d0f-1389-47cc-9373-61313228dce8"]', NULL, '2026-11-28T07:41:00.0000000+00:00'),
(146, 19, '1d9157c3-8228-4b26-ac61-74cb0eb95b5f', N'["75090bd5-59ed-42cd-8920-cb73bd383271","db290fc7-6309-42b0-bbc1-88572f01d201"]', NULL, '2026-11-28T07:41:00.0000000+00:00'),
(147, 19, 'd4c0d15c-889b-4873-b605-5d82489ea2be', N'[]', N'False', '2026-11-28T07:41:00.0000000+00:00'),
(148, 19, '4636e74d-1199-4abc-8ca1-3cf46e9f7cac', N'[]', N'6.000000', '2026-11-28T07:41:00.0000000+00:00'),
(149, 19, 'e277841a-669d-4f92-9a7c-fa03a7331c87', N'[]', N'Singleton', '2026-11-28T07:41:00.0000000+00:00'),
(150, 19, '71204ae6-f255-444b-b6cb-83fe2c816474', N'[]', N'base', '2026-11-28T07:41:00.0000000+00:00'),
(151, 19, 'fffa6c0f-62ef-4a6f-aaad-48346327ba20', N'["3e8c96a5-4f3c-4efc-8d30-c7a3d531c839"]', NULL, '2026-11-28T07:41:00.0000000+00:00'),
(152, 19, 'fcf65cd1-64ce-4493-b476-ffb1367759d8', N'[]', N'I think interfaces are like abstract classes without code. Use interfaces most of the time.', '2026-11-28T07:41:00.0000000+00:00'),
(153, 20, '94d3bc16-d22d-4873-b4fd-50a408fe95a5', N'[]', N'6.000000', '2026-11-28T07:36:00.0000000+00:00'),
(154, 20, '77be6a75-8a32-4fdf-8ce2-884ccb31bf08', N'["206054a2-7f83-44e9-bfff-7446b9321680"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(155, 20, '0c2bce87-4ad6-4e35-bd42-52d7f6bca1dd', N'[]', N'not sure', '2026-11-28T07:36:00.0000000+00:00'),
(156, 20, '8a4ff54c-7213-4473-8e5b-98c5030e00b7', N'["9639b761-8803-4103-95ca-296705f6de57"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(157, 20, '240b7786-50e4-4fd7-81e7-dde1784e7368', N'[]', N'True', '2026-11-28T07:36:00.0000000+00:00'),
(158, 20, 'a0e0d64a-d939-4610-8398-2fe881867654', N'[]', N'not sure', '2026-11-28T07:36:00.0000000+00:00'),
(159, 20, 'c09d9add-741a-42de-a2b3-6071b45db31e', N'["ee9e7151-a303-468d-862e-92a3b6395873"]', NULL, '2026-11-28T07:36:00.0000000+00:00'),
(160, 20, '2638108c-1329-4352-97e6-b21667aec55e', N'[]', N'Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.', '2026-11-28T07:36:00.0000000+00:00'),
(161, 21, 'ca2d9cda-cf1b-4430-b3f0-32e3af296bc8', N'[]', N'padding', '2026-11-30T16:38:45.8513128+00:00'),
(162, 21, 'e620c30f-902b-41f5-bc6f-1f4d7e9f77a3', N'[]', N'not sure', '2026-11-30T16:38:45.8513128+00:00'),
(163, 21, '8a19f7f8-bd44-41ea-9d69-07dd2bdf0ea3', N'[]', N'445.000000', '2026-11-30T16:38:45.8513128+00:00'),
(164, 21, '7d1ad8d0-f87e-400d-b445-a9d8122653f0', N'["8d1f021a-217f-4e04-a31d-89e969509258"]', NULL, '2026-11-30T16:31:00.0000000+00:00'),
(165, 21, 'f29f08d7-6369-41c7-a096-ad2ce6b876de', N'[]', N'True', '2026-11-30T16:38:45.8513128+00:00'),
(166, 21, '4ce19f60-86e1-4287-9d35-1789301ec015', N'["30a3355a-4c0c-4d5b-b5f7-0db1cd9a9be5","61bbbb2d-dc3f-4a1a-9a83-73391b2bd479"]', NULL, '2026-11-30T16:38:45.8513128+00:00'),
(167, 21, '527423e5-da59-497f-9f23-476555012df5', N'["5c8bd5d3-5fff-4642-8d37-ac69651f3bde"]', NULL, '2026-11-30T16:38:45.8513128+00:00'),
(168, 21, '8fa01157-ec3c-42c1-8155-c0064e7b0378', N'[]', N'I think interfaces are like abstract classes without code. Use interfaces most of the time.', '2026-11-30T16:38:45.8513128+00:00'),
(169, 22, 'f7d13615-5ca6-4e53-b510-b845516383d6', N'[]', N'443.000000', '2026-11-30T16:42:00.0000000+00:00'),
(170, 22, '9f56f971-976c-4e01-89c7-0ee58046f467', N'["3a7c1b00-b0a8-4fcb-bffe-1a50ea794bbd"]', NULL, '2026-11-30T16:37:45.8513128+00:00'),
(171, 22, 'c829824f-55d5-4fe8-b702-f0a560ccc8d3', N'[]', N'True', '2026-11-30T16:37:45.8513128+00:00'),
(172, 22, '3cbac584-443b-4ddb-9802-fcf9a8013951', N'[]', N'padding', '2026-11-30T16:37:45.8513128+00:00'),
(173, 22, '509c39c2-7e6f-4a70-9143-e1c2d5a817ef', N'["1732ebf1-d6a3-42f4-91e9-377620d0c2da","81446c87-3fcc-4824-ba4d-ed07b0999bef","6172dbac-5b14-4e01-94ea-9157faf65b92"]', NULL, '2026-11-30T16:37:45.8513128+00:00'),
(174, 22, '509dacb7-09d4-4bd6-8d55-da721cd20c78', N'["fe84bc30-c8e7-480f-b16b-46bc24c9afa1"]', NULL, '2026-11-30T16:37:45.8513128+00:00'),
(175, 22, '5ed0f04f-b372-4357-8408-c2574b7337c4', N'[]', N'Cross-Origin Resource Sharing', '2026-11-30T16:37:45.8513128+00:00'),
(176, 22, '6639cbc7-726f-47fa-b098-45d529052ed4', N'[]', N'Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.', '2026-11-30T16:37:45.8513128+00:00'),
(177, 23, 'e70db107-ec59-4fe7-a1cb-ae6c118e01fa', N'["751738b8-19c5-4808-85ee-d23a9ee62a57"]', NULL, '2026-11-30T16:28:00.0000000+00:00'),
(178, 23, 'cccc48f3-6fb3-41c2-9797-1af964d55973', N'["f3d68d36-970c-4ee5-a480-8545b0301e6d"]', NULL, '2026-11-30T16:42:00.0000000+00:00'),
(179, 23, 'e9655d4d-9ba8-4b64-b3ba-f017c77f4d15', N'["64d5d88c-1182-42ee-8d7b-b23291fc48b3","159fa031-230e-44aa-a114-48550ce475ac","7e271c07-8524-4c64-90e5-9984d7c52ef9"]', NULL, '2026-11-30T16:42:00.0000000+00:00'),
(180, 23, '84a9f396-b238-4cb6-b6a3-fed21aa2d939', N'[]', N'not sure', '2026-11-30T16:34:00.0000000+00:00'),
(181, 23, '66f7d5da-205f-4a6c-94b0-afb833cd4e0d', N'[]', N'False', '2026-11-30T16:38:45.8513128+00:00'),
(182, 23, 'aee5ffa3-aef8-4ffb-aaae-c2084f33b03a', N'[]', N'Cross-Origin Resource Sharing', '2026-11-30T16:38:45.8513128+00:00'),
(183, 23, '6932dd0a-28b2-49a5-a03e-9335a4aa0292', N'[]', N'445.000000', '2026-11-30T16:38:45.8513128+00:00'),
(184, 23, '63a49da4-2571-4c3a-a999-0c4447e0798f', N'[]', N'Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class.', '2026-11-30T16:38:45.8513128+00:00'),
(185, 24, '23ff9ed8-9dcc-4eb0-b3a5-5e3ece0decc6', N'[]', N'445.000000', '2026-11-30T16:42:00.0000000+00:00'),
(186, 24, '0bbe2d53-c152-4b41-9552-1f05f4c4f535', N'["f28c1fa8-8207-429e-86fc-37194816f732","2f02521b-3f1b-481b-9b47-13727eeb42c4","75b5865a-5e90-487e-a806-8bd053f3269a"]', NULL, '2026-11-30T16:41:00.0000000+00:00'),
(187, 24, '71b6383e-b91b-424c-bb00-2cf8cedd5561', N'[]', N'Cross-Origin Resource Sharing', '2026-11-30T16:40:00.0000000+00:00'),
(188, 24, 'c0352c91-222d-4454-a8f0-b066fca3e7b3', N'["6fb09ec2-fe8d-4311-8cba-96dfe221ecba"]', NULL, '2026-11-30T16:31:00.0000000+00:00'),
(189, 24, 'd761a094-e255-4254-b2f9-3f98d2e45f7f', N'[]', N'True', '2026-11-30T16:34:00.0000000+00:00'),
(190, 25, '966d84ca-1acf-486f-96b4-51f595c32491', N'["fca2468d-cc08-4ad9-a3a5-e87d9dd8a804","47811ea8-4c29-4547-b580-cb464de69ddf","1d9464b1-2ffc-4cf3-888d-a4920f1a6b63"]', NULL, '2026-11-30T16:40:00.0000000+00:00'),
(191, 25, '24ac4f7c-de98-46ef-9cc2-1ca511a0a562', N'[]', N'443.000000', '2026-11-30T16:38:00.0000000+00:00'),
(192, 26, '00f451c9-78a6-4230-bd46-f0325f194386', N'[]', N'443.000000', '2026-11-30T16:42:00.0000000+00:00'),
(193, 26, 'b2b6086c-a146-4d95-b89d-67d2ab3b0013', N'["98d9f3aa-35e8-45a0-9c24-b355c2cb79a7"]', NULL, '2026-11-30T16:29:00.0000000+00:00'),
(194, 26, '321ccd34-766e-491d-a140-5d7151819c6c', N'[]', N'True', '2026-11-30T16:38:00.0000000+00:00'),
(195, 26, '9a2851b5-7fc3-4f85-9d5b-5d8b2def4e1c', N'["b1a4d17a-055b-4c04-b099-1569c98589c2"]', NULL, '2026-11-30T16:30:00.0000000+00:00'),
(196, 27, 'd4556628-1727-47f7-83d6-a3dc26243578', N'["5d84dff0-6357-4d31-8e22-10c7d611b1d5"]', NULL, '2026-11-30T16:29:00.0000000+00:00'),
(197, 27, '6c7c37a2-7409-435c-9d8f-a09045bb04bb', N'["cc4d97d0-35ae-40b0-adaf-1de653f7658e","a8d3d357-b1e8-4932-988d-6614bbe03e6c","7a25b3d4-ef44-4966-8dc3-2799c2969ed1","0119f2fe-2212-457f-bf79-04653fad7ea8"]', NULL, '2026-11-30T16:40:00.0000000+00:00'),
(198, 27, '495a89f7-5de1-4013-bbce-9b0ded52d1b1', N'[]', N'padding', '2026-11-30T16:31:00.0000000+00:00'),
(199, 27, '62c8164c-7ef2-4703-990d-580950e23c15', N'[]', N'443.000000', '2026-11-30T16:28:00.0000000+00:00'),
(200, 28, 'ee41c8d6-aa6b-4811-b484-365968c1b2c0', N'["e0cf1c87-e9d7-4256-a63d-115e1d761c55"]', NULL, '2026-11-30T16:33:00.0000000+00:00'),
(201, 28, '90285377-8d57-491e-8a0f-0cead72a4943', N'["8c56c3a1-6170-4dad-b10b-80a82d086e01"]', NULL, '2026-11-30T16:42:00.0000000+00:00'),
(202, 28, '2fe203ef-b685-4d6f-95ee-e2da524f7745', N'[]', N'True', '2026-11-30T16:32:00.0000000+00:00'),
(203, 29, '4bd2d5db-8e08-4c1b-aad0-92cd81f8df4a', N'["399dd124-228b-4d4c-8542-cc1c08716d37","d9cb9361-3631-4461-8c4f-c5b74fbdcddf","e27a4c0f-6be0-471c-ac31-139bba0f5c2d"]', NULL, '2026-11-30T16:28:00.0000000+00:00'),
(204, 29, '50e4b899-89f6-4379-9ade-1907af76d3e9', N'[]', N'not sure', '2026-11-30T16:42:00.0000000+00:00'),
(205, 29, 'db9ad630-90f9-4dfb-bc0f-29d8b4eef3e5', N'["01477381-d70d-4ee5-bd73-efb0991438cf"]', NULL, '2026-11-30T16:28:00.0000000+00:00'),
(206, 29, '5bf1eafc-5515-4a4f-8e3b-f948cd3226dc', N'[]', N'Cross-Origin Resource Sharing', '2026-11-30T16:38:00.0000000+00:00'),
(207, 30, '3aa58e94-ec2f-4fac-b7d2-d8a34d989e22', N'[]', N'False', '2026-11-30T16:35:00.0000000+00:00'),
(208, 30, '917cd265-5ee6-4d82-8b1f-9011cb976677', N'["4b72d29a-f556-456f-a7a7-43c92e166c91"]', NULL, '2026-11-30T16:35:00.0000000+00:00'),
(209, 30, '52a20569-1f20-4747-bfe1-69b6a0ea610a', N'[]', N'padding', '2026-11-30T16:33:00.0000000+00:00'),
(210, 30, '6dd0c74b-6dd4-480d-b998-70d16358faf8', N'["bea0062a-fda3-41e1-b4e3-bf1e8294378f","6198dbf2-025d-4a14-a798-caf007a7675c","b6211bc5-b010-4e72-84a8-164f1b8a885d"]', NULL, '2026-11-30T16:29:00.0000000+00:00'),
(211, 30, 'd7de1406-cdc5-4e2b-b4b3-87cbc852c31a', N'["8939f3d9-b80b-4a30-b773-3aca2e616919"]', NULL, '2026-11-30T16:36:00.0000000+00:00'),
(212, 31, '3f92676b-e334-4e46-8a23-4eb117de6d6d', N'["f0ae037a-8cfd-44c3-aacf-2cfb876cd224"]', NULL, '2026-11-30T16:34:00.0000000+00:00'),
(213, 31, 'c71436b3-f147-4b8f-9a9e-7424aa513c49', N'[]', N'445.000000', '2026-11-30T16:30:00.0000000+00:00'),
(214, 31, '4ffb0f63-bdf5-44a8-9050-51026873af7c', N'["f8c64f9c-0111-4f99-a925-fde44d435235","d14282c8-8a4d-4b38-88d3-56532bc02173","e0f32bee-0fdd-4f2b-ac2e-47e522affc74"]', NULL, '2026-11-30T16:37:00.0000000+00:00'),
(215, 31, 'dc4b7814-5e47-4cdb-bfdd-f0b263590359', N'[]', N'not sure', '2026-11-30T16:43:00.0000000+00:00'),
(216, 32, '57e7383c-3a82-43d9-b640-9657ee6b51e1', N'[]', N'443.000000', '2026-11-30T16:28:00.0000000+00:00'),
(217, 32, '146cc75c-c9d3-4b99-9c10-04083eae0bd6', N'["60404102-47f2-487a-853e-9c77425cf98c"]', NULL, '2026-11-30T16:30:00.0000000+00:00'),
(218, 32, '741de5a5-149b-4061-a369-7cb66f944bb2', N'[]', N'not sure', '2026-11-30T16:39:00.0000000+00:00'),
(219, 33, '9225eb37-a656-4f9e-aae5-5a26ff8294c5', N'[]', N'Cross-Origin Resource Sharing', '2026-11-30T16:37:00.0000000+00:00'),
(220, 33, '1627151e-53b5-4675-8401-0c0617cf1a69', N'["2a3a522d-b300-4f71-ba2e-be8b90448c4e","466cd665-8fd8-4bc4-b9bf-ff4b342e8302","165858cd-a968-4ceb-9f92-698d87de99eb"]', NULL, '2026-11-30T16:42:00.0000000+00:00'),
(221, 34, 'ca2ed863-fefb-4114-a388-e0f648067830', N'[]', N'443.000000', '2026-11-30T16:34:00.0000000+00:00'),
(222, 34, 'd1c305d4-cc78-4230-a5f9-e0cd5458b595', N'[]', N'True', '2026-11-30T16:36:00.0000000+00:00'),
(223, 35, '186aad75-a8ce-4766-9c70-a9316e97d2d6', N'[]', N'Cross-Origin Resource Sharing', '2026-11-30T16:36:00.0000000+00:00'),
(224, 35, '3207108a-8b99-4bf7-9347-9177c998c9e4', N'["ae7e92ca-b33d-40ac-9488-6c54bf495b25"]', NULL, '2026-11-30T16:29:00.0000000+00:00'),
(225, 36, '3f0d04fb-aa2e-4a86-b5d2-11226b954de9', N'["228776e4-4ccf-4120-931b-4d048b1812ac"]', NULL, '2026-11-30T16:38:00.0000000+00:00'),
(226, 36, '4e9e4de0-7369-46e9-bb50-df6134a662a1', N'[]', N'445.000000', '2026-11-30T16:31:00.0000000+00:00'),
(227, 36, '6fc3028c-f963-48c6-8918-cff906c99262', N'[]', N'padding', '2026-11-30T16:30:00.0000000+00:00'),
(228, 36, '0ac69f1e-c838-43f2-8d1c-a2491d0328b9', N'[]', N'not sure', '2026-11-30T16:40:00.0000000+00:00'),
(229, 36, '8aef8f89-1d38-4f4d-8341-c2da6cc2309e', N'[]', N'False', '2026-11-30T16:39:00.0000000+00:00'),
(230, 36, 'aa9c5189-dcd0-4912-b9dc-8005b3282b5a', N'["dcea7b2b-6c5a-482f-a234-878b8329eba5","dfb202e2-887d-467a-ae76-7dddca53e569","2fb82fe8-8dc0-480c-a184-149dd130f99c"]', NULL, '2026-11-30T16:38:00.0000000+00:00'),
(231, 37, '32aabb46-a0c5-4ae7-82c0-849130cc098e', N'["34b4dfee-9d15-4cbc-8bd2-f278437d0008","06b334e3-acd4-4cc2-96ea-32a868f40c83","742a17d8-2936-48b2-bb1d-7ee26b04fbba"]', NULL, '2026-11-30T16:41:00.0000000+00:00'),
(232, 37, 'c109dd01-a1a7-4bb6-a7f1-a95f0430a059', N'["97c47fbe-1085-4d53-83a5-e868278357a1"]', NULL, '2026-11-30T16:33:00.0000000+00:00');
SET IDENTITY_INSERT [dbo].[AttemptAnswers] OFF;
GO
-- Attempts (37 rows)
SET IDENTITY_INSERT [dbo].[Attempts] ON;
INSERT INTO [dbo].[Attempts] ([Id], [ExamSessionId], [StudentId], [PaperId], [Status], [StartedAt], [SubmittedAt], [SubmissionReference], [SessionToken], [ExtraMinutes], [IpAddress]) VALUES
(1, 4, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:42:00.0000000+00:00', N'AUCA-0001-FA0241C1', N'16813dca96064f7cb9fcda83a87e92a4', 0, NULL),
(2, 4, N'2f9efe17-ed2e-40d3-a442-fc221655a291', '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:47:00.0000000+00:00', N'AUCA-0002-F61CB140', N'357f8496360d4790a7864029c884fa9d', 0, NULL),
(3, 4, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', '545e5748-bf3b-4a66-982a-5109a5a4650d', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:56:00.0000000+00:00', N'AUCA-0003-BC907805', N'330ac10f1e334a06804eec8d9af1fa90', 0, NULL),
(4, 4, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:37:00.0000000+00:00', N'AUCA-0004-80066F94', N'f62ca10eeb9647fa83561af08f2ab66e', 0, NULL),
(5, 4, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:37:00.0000000+00:00', N'AUCA-0005-A5C678FA', N'186feaa231b04954901af480474faf73', 0, NULL),
(6, 4, N'171b46a5-df3b-4974-b741-a821d56e0e65', '29ec3a07-9964-468d-822b-8b26555ce01b', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:45:00.0000000+00:00', N'AUCA-0006-933AF822', N'8556e199cf7841ae968411ccdab1d60b', 0, NULL),
(7, 4, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', '4b16946a-8980-4dac-8475-81fd8a952b70', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:46:00.0000000+00:00', N'AUCA-0007-8FC2397B', N'cb891a62df6a48b7ab6b48e123930f97', 0, NULL),
(8, 4, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', '893471a0-ce17-455a-a69e-ca0ec020e838', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:45:00.0000000+00:00', N'AUCA-0008-3890F033', N'4de4dee4bc9f484fa4fd416a7e8260e5', 0, NULL),
(9, 4, N'f39a6692-e419-458a-b8cd-cfd841580739', '1077e1e1-32e2-47c1-91dc-00ca53314ee5', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:47:00.0000000+00:00', N'AUCA-0009-66E79ADF', N'6ceec3e366bc459e9dd66516ae2cc1f4', 0, NULL),
(10, 4, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:48:00.0000000+00:00', N'AUCA-0010-241D4037', N'4a4b3c6898384193a578c173c9651662', 0, NULL),
(11, 4, N'37af797c-202f-4244-883c-a8d66f4e5207', 'c2cd228e-34a4-457f-81ce-192466187591', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:44:00.0000000+00:00', N'AUCA-0011-A2713AB2', N'006e7e7080d74bf6aee02a29d92fcd4c', 0, NULL),
(12, 4, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', '9bd05aae-96ff-4f8f-a800-f7c807ccf725', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:50:00.0000000+00:00', N'AUCA-0012-861AB540', N'070e8d03681e414ead23a1ed07438c7b', 0, NULL),
(13, 4, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', '0654c409-f653-4db1-9ffa-19740e975220', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:43:00.0000000+00:00', N'AUCA-0013-34B93766', N'00ada9cf3f5c4730a11791d820cbcf94', 0, NULL),
(14, 4, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', '45a71a0c-d35b-4e3f-b287-2d9f025297aa', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:38:00.0000000+00:00', N'AUCA-0014-0058F068', N'c0c8c49b85784921a13697debe4a8c17', 0, NULL),
(15, 4, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', '63db76c2-1ac7-4771-8752-4cc09bdb19ab', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:49:00.0000000+00:00', N'AUCA-0015-48A5A328', N'03a78a40b95544ec90c362503dd20744', 0, NULL),
(16, 4, N'4630270c-696b-4874-89ee-e96f30a7b14b', '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:35:00.0000000+00:00', N'AUCA-0016-712CF76D', N'd639ca4a824642988ceffae733947edd', 0, NULL),
(17, 4, N'14cf6bb3-ff12-49d2-9bba-58112508d150', '1fa2adb2-2638-47f6-8111-c895647fcb61', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:38:00.0000000+00:00', N'AUCA-0017-AE1A64A8', N'6da86aab5f7245b690223e62c0875bde', 0, NULL),
(18, 4, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:38:00.0000000+00:00', N'AUCA-0018-9E0C508A', N'2e46d53f9a1e4ce29e79fae36ec2a52c', 0, NULL),
(19, 4, N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', 'cfde94b4-7a05-465c-8118-b53e0255f3db', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:42:00.0000000+00:00', N'AUCA-0019-0ECF60DF', N'e9cefd27517b4d3d9e449cbd869b0ffd', 0, NULL),
(20, 4, N'e9983342-9d02-4610-9a1a-dd8c533b1e70', 'b709500b-af27-4a54-9df6-ead40e330fb7', N'Submitted', '2026-11-28T07:02:00.0000000+00:00', '2026-11-28T07:37:00.0000000+00:00', N'AUCA-0020-2425DC8B', N'e15aac8af58c4597ae3226237b007bd5', 0, NULL),
(21, 6, N'2f9efe17-ed2e-40d3-a442-fc221655a291', '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', N'Submitted', '2026-11-30T16:26:00.0000000+00:00', '2026-11-30T16:39:45.8513128+00:00', N'AUCA-0021-95136E7B', N'1e7332001dc44cbe88b214bf03087e5c', 0, N'10.20.3.20'),
(22, 6, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', 'd06d0a80-e832-47ed-add9-39a78f6eb24b', N'Submitted', '2026-11-30T16:30:00.0000000+00:00', '2026-11-30T16:38:45.8513128+00:00', N'AUCA-0022-9679C0D9', N'acf2a7bfb1264b259ca21b65bb5a7150', 0, N'10.20.3.21'),
(23, 6, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', N'Submitted', '2026-11-30T16:26:00.0000000+00:00', '2026-11-30T16:39:45.8513128+00:00', N'AUCA-0023-3AB89EF2', N'3f4bde62ec6d40fc876da1921e46c257', 0, N'10.20.3.22'),
(24, 6, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', 'd60c388e-409e-4fde-a681-d10a71d7db77', N'InProgress', '2026-11-30T16:26:00.0000000+00:00', NULL, NULL, N'62219e798eb443518204dbff75838f38', 0, N'10.20.3.23'),
(25, 6, N'171b46a5-df3b-4974-b741-a821d56e0e65', '459dd676-cc8f-431f-a0df-71e861a4ecc5', N'InProgress', '2026-11-30T16:27:00.0000000+00:00', NULL, NULL, N'73f03543039d403680fe97f5450d1200', 0, N'10.20.3.24'),
(26, 6, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', 'caaa33f1-483f-44b0-b3f0-0c21113e9d12', N'InProgress', '2026-11-30T16:28:00.0000000+00:00', NULL, NULL, N'698a9a2f222940d2a7691e8e331e2fb8', 0, N'10.20.3.25'),
(27, 6, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', 'c9275197-1b91-4f4c-b752-40a067c4cf37', N'InProgress', '2026-11-30T16:25:00.0000000+00:00', NULL, NULL, N'dabba9302c3b4fa5b7bc770a1365bdb7', 0, N'10.20.3.26'),
(28, 6, N'f39a6692-e419-458a-b8cd-cfd841580739', 'c074cd07-cde8-44cb-aacb-de56637fedc5', N'InProgress', '2026-11-30T16:26:00.0000000+00:00', NULL, NULL, N'ff02b49e620f40d5a7daf4655881b850', 0, N'10.20.3.27'),
(29, 6, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', 'cf101513-ca69-4b9b-8ba0-6687a8a39882', N'InProgress', '2026-11-30T16:29:00.0000000+00:00', NULL, NULL, N'cb09f08a63b04b0e84f6122268bcd6d1', 0, N'10.20.3.28'),
(30, 6, N'37af797c-202f-4244-883c-a8d66f4e5207', '7313e165-6040-4bd6-b14a-7d444029f775', N'InProgress', '2026-11-30T16:28:00.0000000+00:00', NULL, NULL, N'c1537b19dcb44d1bbf65e13a0ef8c3a7', 0, N'10.20.3.29'),
(31, 6, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', 'f671a8c0-7acd-412e-9a6a-163721400ffc', N'InProgress', '2026-11-30T16:27:00.0000000+00:00', NULL, NULL, N'6a759b83344a496b852f0b1d0c908a4f', 0, N'10.20.3.30'),
(32, 6, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', '3d738060-eb51-4e44-96ff-f2c2da102210', N'InProgress', '2026-11-30T16:29:00.0000000+00:00', NULL, NULL, N'e31d43e808184817bfdb7e5dcdfc1fea', 0, N'10.20.3.31'),
(33, 6, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', 'e022ecd0-0c72-44fe-bc18-2c6868ec6571', N'InProgress', '2026-11-30T16:25:00.0000000+00:00', NULL, NULL, N'ad6316f6718c41968483393e975fa414', 0, N'10.20.3.32'),
(34, 6, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', '3dbabfe5-b58e-4444-b28d-12b3133d5776', N'InProgress', '2026-11-30T16:26:00.0000000+00:00', NULL, NULL, N'8514940ccc3848429fd4957bf630af17', 0, N'10.20.3.33'),
(35, 6, N'4630270c-696b-4874-89ee-e96f30a7b14b', '662c8356-f9aa-43e7-97ee-0252cda19116', N'InProgress', '2026-11-30T16:29:00.0000000+00:00', NULL, NULL, N'808a0730221f454d82bf9f3d0f405079', 0, N'10.20.3.34'),
(36, 6, N'14cf6bb3-ff12-49d2-9bba-58112508d150', 'cd307593-9bcd-4ec9-9273-0cc0e77a40cc', N'InProgress', '2026-11-30T16:29:00.0000000+00:00', NULL, NULL, N'a9d94c6ee1e54241ad72a1ef99ea8fc0', 0, N'10.20.3.35'),
(37, 6, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', 'eb6fdb77-eb82-4af9-9eac-39ed6e21405b', N'InProgress', '2026-11-30T16:26:00.0000000+00:00', NULL, NULL, N'303fb0799be84f7caf192cdf054c960c', 0, N'10.20.3.36');
SET IDENTITY_INSERT [dbo].[Attempts] OFF;
GO
-- AuditEntries (10 rows)
SET IDENTITY_INSERT [dbo].[AuditEntries] ON;
INSERT INTO [dbo].[AuditEntries] ([Id], [OccurredAt], [UserId], [UserName], [Action], [EntityType], [EntityId], [Details]) VALUES
(1, '2026-10-21T14:45:43.8326684+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'lecturer@auca.ac.rw', N'QuestionSubmitted', N'Question', N'57', N'Submitted 12 questions for moderation in SENG 2111'),
(2, '2026-10-23T13:45:43.8326684+00:00', N'e8d26554-6e03-4497-be5c-3048b9d764f4', N'moderator@auca.ac.rw', N'QuestionApproved', N'Question', N'33', N'Approved 10 questions in SENG 2111'),
(3, '2026-10-24T15:45:43.8326684+00:00', N'e8d26554-6e03-4497-be5c-3048b9d764f4', N'moderator@auca.ac.rw', N'QuestionReturned', N'Question', N'52', N'Returned 2 questions in SENG 2111 with comments'),
(4, '2026-11-09T09:45:43.8326684+00:00', N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'officer@auca.ac.rw', N'SessionCreated', N'ExamSession', N'28', N'Scheduled SENG 2111 Quiz 2 in Computer Lab 3'),
(5, '2026-11-16T12:45:43.8326684+00:00', N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'officer@auca.ac.rw', N'IntegrityPolicyChanged', N'ExamIntegrityPolicy', N'38', N'Set SENG 2111 Final exam to High'),
(6, '2026-11-21T10:45:43.8326684+00:00', N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'officer@auca.ac.rw', N'ResultsPublished', N'ExamSession', N'41', N'Published SENG 2111 Midterm exam results'),
(7, '2026-11-24T14:45:43.8326684+00:00', N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'officer@auca.ac.rw', N'AccommodationSet', N'Accommodation', N'23', N'Gave student 25127 25 percent extra time'),
(8, '2026-11-25T10:45:43.8326684+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'lecturer@auca.ac.rw', N'ExamPublished', N'Exam', N'46', N'Published SENG 2111 Quiz 2'),
(9, '2026-11-29T15:45:43.8326684+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'lecturer@auca.ac.rw', N'GradingFinalized', N'GradingSubmission', N'10', N'Recorded 8 Quiz 2 totals'),
(10, '2026-11-29T12:45:43.8326684+00:00', N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', N'officer@auca.ac.rw', N'AppealDecided', N'Appeal', N'45', N'Dismissed an appeal on SENG 2111 Midterm exam');
SET IDENTITY_INSERT [dbo].[AuditEntries] OFF;
GO
-- CourseLecturer (2 rows)
INSERT INTO [dbo].[CourseLecturer] ([CourseId], [LecturerId]) VALUES
(1, N'16e2547f-896d-493d-8a8f-34c57412f4a8'),
(2, N'16e2547f-896d-493d-8a8f-34c57412f4a8');
GO
-- Courses (3 rows)
SET IDENTITY_INSERT [dbo].[Courses] ON;
INSERT INTO [dbo].[Courses] ([Id], [DepartmentId], [Code], [Title], [Credits]) VALUES
(1, 1, N'SENG 2111', N'Object Oriented Programming', 4),
(2, 1, N'SENG 3215', N'Web Application Development', 4),
(3, 2, N'INSY 2312', N'Database Systems', 3);
SET IDENTITY_INSERT [dbo].[Courses] OFF;
GO
-- Departments (2 rows)
SET IDENTITY_INSERT [dbo].[Departments] ON;
INSERT INTO [dbo].[Departments] ([Id], [FacultyId], [Name]) VALUES
(2, 1, N'Information Management'),
(1, 1, N'Software Engineering');
SET IDENTITY_INSERT [dbo].[Departments] OFF;
GO
-- Enrollment (60 rows)
INSERT INTO [dbo].[Enrollment] ([CourseId], [StudentId], [EnrolledAt]) VALUES
(1, N'14cf6bb3-ff12-49d2-9bba-58112508d150', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'171b46a5-df3b-4974-b741-a821d56e0e65', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'2f9efe17-ed2e-40d3-a442-fc221655a291', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'37af797c-202f-4244-883c-a8d66f4e5207', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'4630270c-696b-4874-89ee-e96f30a7b14b', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'58ff1034-ab7e-46fb-a305-ff1b1635922d', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'71d7feaa-15ea-4f2b-bd7a-350b0888c817', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'7792f70a-c833-4df7-90ce-7966e6d903ed', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', '2026-11-30T16:45:39.7323704+00:00'),
(1, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'aece9ec5-603f-49a7-803d-a897cda667fd', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'bc601537-c77e-470b-b4b4-83b4434973ff', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'e9983342-9d02-4610-9a1a-dd8c533b1e70', '2026-10-01T16:45:43.8326684+00:00'),
(1, N'f39a6692-e419-458a-b8cd-cfd841580739', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'14cf6bb3-ff12-49d2-9bba-58112508d150', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'171b46a5-df3b-4974-b741-a821d56e0e65', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'2f9efe17-ed2e-40d3-a442-fc221655a291', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'37af797c-202f-4244-883c-a8d66f4e5207', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'4630270c-696b-4874-89ee-e96f30a7b14b', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'58ff1034-ab7e-46fb-a305-ff1b1635922d', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'71d7feaa-15ea-4f2b-bd7a-350b0888c817', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'7792f70a-c833-4df7-90ce-7966e6d903ed', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', '2026-11-30T16:45:39.7332147+00:00'),
(2, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'aece9ec5-603f-49a7-803d-a897cda667fd', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'bc601537-c77e-470b-b4b4-83b4434973ff', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'e9983342-9d02-4610-9a1a-dd8c533b1e70', '2026-10-01T16:45:43.8326684+00:00'),
(2, N'f39a6692-e419-458a-b8cd-cfd841580739', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'171b46a5-df3b-4974-b741-a821d56e0e65', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'2f9efe17-ed2e-40d3-a442-fc221655a291', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'37af797c-202f-4244-883c-a8d66f4e5207', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', '2026-10-01T16:45:43.8326684+00:00'),
(3, N'f39a6692-e419-458a-b8cd-cfd841580739', '2026-10-01T16:45:43.8326684+00:00');
GO
-- ExamIntegrityPolicies (3 rows)
SET IDENTITY_INSERT [dbo].[ExamIntegrityPolicies] ON;
INSERT INTO [dbo].[ExamIntegrityPolicies] ([Id], [ExamSessionId], [PresetLevel], [RandomizeQuestions], [BlockCopyPaste], [TrackTabSwitches], [MaxTabSwitchesAllowed], [EnforceFullscreen], [ShowWatermark], [RequireIpMatch], [AllowedIpRange]) VALUES
(1, 4, N'Low', 0, 0, 0, NULL, 0, 1, 0, NULL),
(2, 3, N'High', 1, 1, 1, 3, 1, 1, 0, NULL),
(3, 6, N'Medium', 1, 1, 1, 5, 0, 1, 0, NULL);
SET IDENTITY_INSERT [dbo].[ExamIntegrityPolicies] OFF;
GO
-- ExamPapers (37 rows)
INSERT INTO [dbo].[ExamPapers] ([Id], [ExamId], [ExamSessionId], [CourseId], [StudentId], [SnapshotJson], [CreatedAt]) VALUES
('1077e1e1-32e2-47c1-91dc-00ca53314ee5', 1, 4, 1, N'f39a6692-e419-458a-b8cd-cfd841580739', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"d1dae058-bfe5-4bb9-8ed1-de604e3531c7","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"3be8445f-898e-4fcb-8e57-dbeb37a7d59b","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"cb17af39-164a-4636-aeff-de7305ed8945","Text":"Encapsulation","IsCorrect":true},{"Id":"c3447156-a435-47b7-a5ed-a330b1f3b419","Text":"Composition","IsCorrect":false},{"Id":"0995ef23-130f-4a74-9864-5cbaf4ae1356","Text":"Inheritance","IsCorrect":false},{"Id":"e62322a1-4303-4bce-abbf-d75253967ed8","Text":"Polymorphism","IsCorrect":false}]},{"Id":"484cb34a-4c70-4a44-bfcf-fe1051434f4d","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"c8748dfc-0d17-463d-b938-b40e4074a4ca","Text":"int","IsCorrect":true},{"Id":"ef71b583-f6d5-4218-a3e6-ff5b1ff1e740","Text":"struct","IsCorrect":true},{"Id":"c3f69116-4ff3-4223-8329-1698b53f9a43","Text":"A class instance","IsCorrect":false},{"Id":"0ba80dac-7e26-4dee-b251-5360731327bb","Text":"string","IsCorrect":false}]},{"Id":"fd8b513f-3222-46f9-8369-1da874c7111a","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"18bc7fd3-c4c3-4ac4-854c-0c9398a128cf","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"2f475d9e-f597-430e-82fd-0b16e4e71c08","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"5059a4d0-23be-4885-b345-5d286da1679f","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"0269fd6c-27e2-4d75-860a-47148a2f77e4","Text":"A derived class can override it","IsCorrect":true},{"Id":"839583c5-eabf-4b3e-8b60-81ffacf0a0e9","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"9ab5b270-a7e4-4743-aead-991b22f81a1e","Text":"It is compiled only once","IsCorrect":false}]},{"Id":"00a9d962-e7b0-41b0-ada5-57703d892972","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"dd2abe63-451c-4c80-9554-ff88f48776bc","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('662c8356-f9aa-43e7-97ee-0252cda19116', 3, 6, 2, N'4630270c-696b-4874-89ee-e96f30a7b14b', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"186aad75-a8ce-4766-9c70-a9316e97d2d6","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"3207108a-8b99-4bf7-9347-9177c998c9e4","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"54fdb72a-9a97-4458-b191-df6c29800a04","Text":"301","IsCorrect":false},{"Id":"177d7ddd-caad-4289-b429-9ceacba53b25","Text":"200","IsCorrect":false},{"Id":"e7ec9789-f856-4472-bb8c-d4d4eea15c65","Text":"500","IsCorrect":false},{"Id":"ae7e92ca-b33d-40ac-9488-6c54bf495b25","Text":"404","IsCorrect":true}]},{"Id":"b57d4a72-90ce-4bfe-8ae8-fae054483db8","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"caf9abba-188f-4b15-bc21-2d424f09d6d4","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"83a0bcce-1a4f-4d62-8a95-c08ed2c14a83","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"351b4e04-e0ea-47de-ac38-f7409f848641","Text":"PUT","IsCorrect":true},{"Id":"7e1021d5-f60a-47b2-bbd4-816083ff05f5","Text":"DELETE","IsCorrect":true},{"Id":"95ae0aad-81ef-4e4a-a56d-41142d9a05a6","Text":"POST","IsCorrect":false},{"Id":"924ab22b-ce02-4c8c-90c2-efaacc09fb27","Text":"GET","IsCorrect":true}]},{"Id":"800fa39d-c37c-467a-929c-0dbfe6bad42c","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"825e8d03-e7b0-4ffa-88d2-7ed574e81b15","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"e0767b4e-c595-4507-b8c4-8340f3a41bdb","Text":"section","IsCorrect":false},{"Id":"65f3690c-4583-4a22-9e5e-3d7b9f70471d","Text":"nav","IsCorrect":true},{"Id":"057d6f3f-84fe-43f9-8ae4-cf79e6097c32","Text":"div","IsCorrect":false},{"Id":"d32f4595-0cf2-42c5-b445-cbbca0c78004","Text":"menu","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"bc36b01d-bc50-469a-a18a-6ae294bfe9f3","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('caaa33f1-483f-44b0-b3f0-0c21113e9d12', 3, 6, 2, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"00f451c9-78a6-4230-bd46-f0325f194386","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"b2b6086c-a146-4d95-b89d-67d2ab3b0013","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"98d9f3aa-35e8-45a0-9c24-b355c2cb79a7","Text":"301","IsCorrect":false},{"Id":"14d2d0f8-6230-4e4e-90de-50057d272d08","Text":"404","IsCorrect":true},{"Id":"a20017ac-3ea3-45dc-b806-396259301c8c","Text":"200","IsCorrect":false},{"Id":"b7f1c609-490d-4ef0-9fed-3fdd9b44ee0a","Text":"500","IsCorrect":false}]},{"Id":"321ccd34-766e-491d-a140-5d7151819c6c","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9a2851b5-7fc3-4f85-9d5b-5d8b2def4e1c","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"1aeb51db-76ef-4604-97d6-b2142c48a904","Text":"menu","IsCorrect":false},{"Id":"b1a4d17a-055b-4c04-b099-1569c98589c2","Text":"nav","IsCorrect":true},{"Id":"5099c4c7-c546-4ba3-8d71-0d1069e79e6a","Text":"div","IsCorrect":false},{"Id":"b4502eed-be55-486c-bf19-112677aedac4","Text":"section","IsCorrect":false}]},{"Id":"ec7d2772-7819-4e74-82be-c917581ea1b6","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"59e1ddd1-8911-43b6-ae77-3aea9d485cfa","Text":"POST","IsCorrect":false},{"Id":"46ab8e06-e023-46a6-98c2-040f832806ad","Text":"GET","IsCorrect":true},{"Id":"f95e7fb7-09e1-4212-987b-d81d6706f329","Text":"DELETE","IsCorrect":true},{"Id":"a23865aa-3c06-4f9d-a893-758a436fb557","Text":"PUT","IsCorrect":true}]},{"Id":"14f37871-a01f-4bcf-89d4-b685e2e9a883","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"904110ea-6e9a-49fd-8549-0ee8f9fadf20","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"cbd2aff9-ff00-4025-b192-47d40464a405","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('cd307593-9bcd-4ec9-9273-0cc0e77a40cc', 3, 6, 2, N'14cf6bb3-ff12-49d2-9bba-58112508d150', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"3f0d04fb-aa2e-4a86-b5d2-11226b954de9","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"91352b37-a7db-4d2d-8cca-0020383bfd48","Text":"301","IsCorrect":false},{"Id":"228776e4-4ccf-4120-931b-4d048b1812ac","Text":"200","IsCorrect":false},{"Id":"cf22f89b-a6ab-42ae-900c-22e94be4f5e8","Text":"404","IsCorrect":true},{"Id":"df205ee5-c3e7-4860-bc99-ab67dd4199e8","Text":"500","IsCorrect":false}]},{"Id":"4e9e4de0-7369-46e9-bb50-df6134a662a1","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6fc3028c-f963-48c6-8918-cff906c99262","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"0ac69f1e-c838-43f2-8d1c-a2491d0328b9","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"8aef8f89-1d38-4f4d-8341-c2da6cc2309e","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"aa9c5189-dcd0-4912-b9dc-8005b3282b5a","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"dcea7b2b-6c5a-482f-a234-878b8329eba5","Text":"DELETE","IsCorrect":true},{"Id":"253c5422-b229-449c-a977-818bc635b8bd","Text":"POST","IsCorrect":false},{"Id":"dfb202e2-887d-467a-ae76-7dddca53e569","Text":"PUT","IsCorrect":true},{"Id":"2fb82fe8-8dc0-480c-a184-149dd130f99c","Text":"GET","IsCorrect":true}]},{"Id":"c1a9e956-2734-4ed0-8ccb-3d6cf9afe5d3","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"d28cee86-93fa-4b81-8df1-a695a0f23423","Text":"menu","IsCorrect":false},{"Id":"db60082e-8e3b-4535-bab2-b655e3239466","Text":"div","IsCorrect":false},{"Id":"31f554e1-4d27-41ff-a4da-bd9b3e3eb218","Text":"section","IsCorrect":false},{"Id":"0a55f086-2fc2-4faa-8e99-2a426f5aa491","Text":"nav","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"c4fd160f-d97c-4313-b20f-eedb2ca0798a","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('3dbabfe5-b58e-4444-b28d-12b3133d5776', 3, 6, 2, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"ca2ed863-fefb-4114-a388-e0f648067830","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"d1c305d4-cc78-4230-a5f9-e0cd5458b595","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"d3d777d8-713a-4e5e-ade1-bbbf964ba7ce","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6b204160-c948-4369-b64f-0ffd9cd9b6ac","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"b1d9a183-b2e5-4d87-98e5-8022a3af3204","Text":"PUT","IsCorrect":true},{"Id":"6cfdc8aa-8100-4356-a93f-e7c133ebfcd5","Text":"POST","IsCorrect":false},{"Id":"309cf0dc-fa46-4b2b-8d7a-4706309f9a55","Text":"GET","IsCorrect":true},{"Id":"62c9c58b-8822-4bdf-a3be-dac8775c4450","Text":"DELETE","IsCorrect":true}]},{"Id":"e4273d69-d8c0-43d0-96f3-830c7fbace45","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"260c4b9b-815a-46b6-821a-e93b3096ba07","Text":"section","IsCorrect":false},{"Id":"da0d8a8d-d071-4988-b43b-f8927031043a","Text":"nav","IsCorrect":true},{"Id":"a40c315a-514a-48f5-9965-c6cc384edde3","Text":"div","IsCorrect":false},{"Id":"c08519f4-600e-4f5c-bf20-db91178ad9c6","Text":"menu","IsCorrect":false}]},{"Id":"30a25a16-02f8-4ea1-b642-39bc46544deb","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"9f6858f0-cd88-459a-9c80-268c20973515","Text":"301","IsCorrect":false},{"Id":"8b58065d-a4ab-4c8c-9588-8b53730ba635","Text":"500","IsCorrect":false},{"Id":"58b86b25-9a73-4054-895a-180809606088","Text":"404","IsCorrect":true},{"Id":"d3992c7b-c56a-4c1c-9a39-24d6903e1dfb","Text":"200","IsCorrect":false}]},{"Id":"c667f02b-d496-4730-8c45-89a04ea77bee","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"607017ce-ccfe-44f8-a8ab-906d0a9c25a9","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('f671a8c0-7acd-412e-9a6a-163721400ffc', 3, 6, 2, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"3f92676b-e334-4e46-8a23-4eb117de6d6d","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"9c5654a7-ee79-4b6f-b15f-5c2196018191","Text":"div","IsCorrect":false},{"Id":"460c0dc8-7908-4cea-a393-7aec37fde27d","Text":"section","IsCorrect":false},{"Id":"0070529e-4ee4-4244-9357-5774856249f0","Text":"menu","IsCorrect":false},{"Id":"f0ae037a-8cfd-44c3-aacf-2cfb876cd224","Text":"nav","IsCorrect":true}]},{"Id":"c71436b3-f147-4b8f-9a9e-7424aa513c49","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"4ffb0f63-bdf5-44a8-9050-51026873af7c","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"f8c64f9c-0111-4f99-a925-fde44d435235","Text":"DELETE","IsCorrect":true},{"Id":"d14282c8-8a4d-4b38-88d3-56532bc02173","Text":"GET","IsCorrect":true},{"Id":"e0f32bee-0fdd-4f2b-ac2e-47e522affc74","Text":"PUT","IsCorrect":true},{"Id":"2458767f-0beb-47be-8feb-b25b127e2fec","Text":"POST","IsCorrect":false}]},{"Id":"dc4b7814-5e47-4cdb-bfdd-f0b263590359","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"cedb20a8-e16c-4222-bad9-463c6315e95c","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"130aa83c-67e8-428d-8650-7c650d89fb77","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"b77f34ee-17f0-45c6-8741-b5f424ea7e7c","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"da6a63bc-8257-4ef2-aecc-801f73bfbcba","Text":"200","IsCorrect":false},{"Id":"5d889960-ac47-429e-a6bc-14d0b1538fa3","Text":"404","IsCorrect":true},{"Id":"11ffde82-b3e8-4a61-b691-d4e85a621809","Text":"500","IsCorrect":false},{"Id":"e558360d-c451-4ed3-b76f-007791cbe449","Text":"301","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"fb9f7327-e6a8-4417-a0ff-ef6351c07847","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('c2cd228e-34a4-457f-81ce-192466187591', 1, 4, 1, N'37af797c-202f-4244-883c-a8d66f4e5207', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"ccb5742b-5135-45da-b778-906629cd7bcc","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"b2daf0dd-f1bb-4fc8-8db8-c1e30866b0bc","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"e7f8d044-0787-4552-9983-07a829f37a2f","Text":"A derived class can override it","IsCorrect":true},{"Id":"8f6429c1-425b-4d67-8ac2-64ab040c39ec","Text":"It is compiled only once","IsCorrect":false},{"Id":"06a8de3e-d5a7-4e6b-bab6-b3ffc9c18cf8","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"2aa63530-97b6-46ca-8611-8ef84e5ef674","Text":"It cannot be called from outside the class","IsCorrect":false}]},{"Id":"1dd3c0df-eda2-454d-9495-d946ea6890ca","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"5dc3c438-daa0-4e8b-99aa-2b022bfc9fbd","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"3b48cb55-7788-4b27-a6fa-e3b2e4ecc74f","Text":"Polymorphism","IsCorrect":false},{"Id":"93e035b9-3c05-4c52-9607-1deb93955e3d","Text":"Inheritance","IsCorrect":false},{"Id":"6acdc38f-1fdb-4636-9a98-2f5790df22d3","Text":"Encapsulation","IsCorrect":true},{"Id":"c137873c-7e3a-4f35-9f7c-341cf8646a6d","Text":"Composition","IsCorrect":false}]},{"Id":"8dd2fa53-8541-419a-8876-04c52720e0c6","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"e52a8cd7-e2af-45fe-913e-2ef1508613c1","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"bd2c3f48-4b5f-4d42-a6b9-b2df58913ebb","Text":"A class instance","IsCorrect":false},{"Id":"0f2c120b-01cc-4428-8cff-a0a04768e6b7","Text":"int","IsCorrect":true},{"Id":"53e5f746-13d4-418a-b8c6-eeddc7ef8427","Text":"string","IsCorrect":false},{"Id":"5b06568d-7ace-49e9-9f53-756f3f33215d","Text":"struct","IsCorrect":true}]},{"Id":"1ee5c703-04b2-4192-b274-69734d8cb461","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"cffeead5-c38f-4122-844a-00250c9ce7f1","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('0654c409-f653-4db1-9ffa-19740e975220', 1, 4, 1, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"2550ce4f-bc79-45f8-9cd1-317de4e0dcb2","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"3fd1c428-70d7-4fa6-9699-9ca9bf549b4a","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"d2de2213-bade-44d6-82f5-6ce5a71c8c26","Text":"Encapsulation","IsCorrect":true},{"Id":"da44b6a2-5ad9-4386-80dc-ae66560c5d6b","Text":"Composition","IsCorrect":false},{"Id":"f644da8a-eee4-4a99-85b3-17ffef60eb05","Text":"Polymorphism","IsCorrect":false},{"Id":"9b7ce580-77ae-4cc6-8d39-c25eca4abe96","Text":"Inheritance","IsCorrect":false}]},{"Id":"5df85502-611c-4472-a35f-2262f51ab958","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c101bb66-e9a3-4afd-abb4-3a46b4d5f8fc","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6e0594e2-b0a1-4661-80cd-421ed8033e2c","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"0c5bd40e-41e6-4ef8-978c-27eccd23b3ff","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"d766c984-9dd7-4fde-9aab-5ea397d1d26e","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"c6880b5e-af67-41d1-a173-b20f3953b2c8","Text":"A derived class can override it","IsCorrect":true},{"Id":"d0b44ad4-4f43-423c-8e34-4d09838fb2a7","Text":"It is compiled only once","IsCorrect":false},{"Id":"2eaa6a79-9992-4f12-9681-b90ba3c9c5d0","Text":"It cannot be called from outside the class","IsCorrect":false}]},{"Id":"70d5d4a7-8031-4cd8-9d53-e7c2eefc941f","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"36166426-6a19-4984-8089-5c1f1dee17f4","Text":"A class instance","IsCorrect":false},{"Id":"a96f1d06-285c-4e5d-bc00-7ccd18a32898","Text":"string","IsCorrect":false},{"Id":"1ea468c8-d56b-4ec9-acb0-264c6ac5cb4f","Text":"struct","IsCorrect":true},{"Id":"d6efee47-3968-4447-a9e5-84cd7ec81705","Text":"int","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"83ea171b-53c1-4565-af2c-2d45989cf2e4","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('e022ecd0-0c72-44fe-bc18-2c6868ec6571', 3, 6, 2, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"9225eb37-a656-4f9e-aae5-5a26ff8294c5","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"1627151e-53b5-4675-8401-0c0617cf1a69","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"2a3a522d-b300-4f71-ba2e-be8b90448c4e","Text":"DELETE","IsCorrect":true},{"Id":"466cd665-8fd8-4bc4-b9bf-ff4b342e8302","Text":"POST","IsCorrect":false},{"Id":"165858cd-a968-4ceb-9f92-698d87de99eb","Text":"GET","IsCorrect":true},{"Id":"51b9aab0-1047-4d4e-b9c7-45c83f4e731d","Text":"PUT","IsCorrect":true}]},{"Id":"54e693c4-7267-46b2-8951-421bab1718c0","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"0be859fd-6145-488e-ac83-1aea31092a03","Text":"section","IsCorrect":false},{"Id":"3e2646d5-2c23-4b7a-bdb3-0f593d3675f1","Text":"menu","IsCorrect":false},{"Id":"1d5ac752-0681-4826-a0c5-595406f90ff0","Text":"nav","IsCorrect":true},{"Id":"d05f6fdf-56b8-4c24-9734-e27c9b8c0478","Text":"div","IsCorrect":false}]},{"Id":"a5b7e6cb-6b1b-4cd4-8b44-f22f4c2a62ce","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"37a17189-f54c-4e5d-b9de-5152a485b0ae","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"54b375a5-8a23-41a1-8d4c-f3464fa8936f","Text":"200","IsCorrect":false},{"Id":"9fb64e05-8dff-4309-9320-6c7ca3671a78","Text":"404","IsCorrect":true},{"Id":"c3a98347-05ee-46f2-ba7c-706eb7ed1983","Text":"301","IsCorrect":false},{"Id":"37548ffe-412b-4e92-92c2-036d1a0ab613","Text":"500","IsCorrect":false}]},{"Id":"c89c511a-acbe-4e3c-a6ba-471468d51c8d","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"0d61a4ef-720a-461c-826e-279b20f4405d","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"840b525c-74b9-4d1d-97cb-f958cb113161","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('c9b411f5-9030-4ab5-aa16-2d41e224d6dd', 3, 6, 2, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"e70db107-ec59-4fe7-a1cb-ae6c118e01fa","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"5a852d3e-8e5a-444f-ae9c-f2237f190984","Text":"div","IsCorrect":false},{"Id":"751738b8-19c5-4808-85ee-d23a9ee62a57","Text":"nav","IsCorrect":true},{"Id":"b8f2a44d-4061-4680-a9a0-bfd681108727","Text":"menu","IsCorrect":false},{"Id":"dc39c452-751c-4193-bd5a-fa082bd20225","Text":"section","IsCorrect":false}]},{"Id":"cccc48f3-6fb3-41c2-9797-1af964d55973","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"ba2b35b4-3fd3-4963-ba7b-0422dd7429f3","Text":"301","IsCorrect":false},{"Id":"2dde5f31-f328-4d6d-820e-b02f575368b3","Text":"500","IsCorrect":false},{"Id":"f3d68d36-970c-4ee5-a480-8545b0301e6d","Text":"404","IsCorrect":true},{"Id":"37fd11a9-2d4a-47d7-9121-6c8b1cb2e248","Text":"200","IsCorrect":false}]},{"Id":"e9655d4d-9ba8-4b64-b3ba-f017c77f4d15","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"023058af-b035-46f2-972f-5bac18243ee2","Text":"POST","IsCorrect":false},{"Id":"64d5d88c-1182-42ee-8d7b-b23291fc48b3","Text":"PUT","IsCorrect":true},{"Id":"159fa031-230e-44aa-a114-48550ce475ac","Text":"GET","IsCorrect":true},{"Id":"7e271c07-8524-4c64-90e5-9984d7c52ef9","Text":"DELETE","IsCorrect":true}]},{"Id":"84a9f396-b238-4cb6-b6a3-fed21aa2d939","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"66f7d5da-205f-4a6c-94b0-afb833cd4e0d","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"aee5ffa3-aef8-4ffb-aaae-c2084f33b03a","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6932dd0a-28b2-49a5-a03e-9335a4aa0292","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"63a49da4-2571-4c3a-a999-0c4447e0798f","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('45a71a0c-d35b-4e3f-b287-2d9f025297aa', 1, 4, 1, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"78f5df64-5a54-4f7b-b502-ab722cf4dc99","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"08cb3997-f892-4222-9642-5c06bf55a75d","Text":"Encapsulation","IsCorrect":true},{"Id":"dcba3159-809f-4874-a80a-b6a85c613fd8","Text":"Polymorphism","IsCorrect":false},{"Id":"15f9f080-5ce7-4fbb-a8a7-8f125c2c1caf","Text":"Inheritance","IsCorrect":false},{"Id":"00173f94-6c9a-4cba-a4b3-415f35a45179","Text":"Composition","IsCorrect":false}]},{"Id":"02c0dc66-983c-45cc-93f5-740172f13f28","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"7f705bad-5fcd-48c5-b57d-3012d67d0b73","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"426aa3bf-f59b-41aa-843d-9968ec93a057","Text":"string","IsCorrect":false},{"Id":"4264c4e6-1fcf-473e-bc5b-b315589e9c8b","Text":"struct","IsCorrect":true},{"Id":"6e3febae-827a-4dfd-ac29-297be89fbc93","Text":"A class instance","IsCorrect":false},{"Id":"1edff897-624b-4a0a-aabf-d3c381fa9a29","Text":"int","IsCorrect":true}]},{"Id":"a5b2c375-6215-4529-9959-d0f4208dc861","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"98725464-97be-48a6-b341-82254cb798b1","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"1fd2a602-db2d-4dd8-9ecb-cb436439efc9","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c980abd0-38b6-4913-8835-769f7de9cf26","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"18c879f7-5280-4d3c-9822-bc8e161a4c04","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"326ab3a4-aa18-43cc-872d-ab29212d35af","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"cb077ab7-c096-422a-91e1-afced61c8aec","Text":"It is compiled only once","IsCorrect":false},{"Id":"4873ec50-5d19-4675-91c8-f312176b39d6","Text":"A derived class can override it","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"de6e6755-0cb7-4d68-9976-9b2d4fdf2395","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('d06d0a80-e832-47ed-add9-39a78f6eb24b', 3, 6, 2, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"f7d13615-5ca6-4e53-b510-b845516383d6","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9f56f971-976c-4e01-89c7-0ee58046f467","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"34fcc17b-64a7-4aca-a2de-ca4beec8dbba","Text":"div","IsCorrect":false},{"Id":"ab9ef5fb-1fbf-416e-a00a-f1267b3ca279","Text":"section","IsCorrect":false},{"Id":"3a7c1b00-b0a8-4fcb-bffe-1a50ea794bbd","Text":"nav","IsCorrect":true},{"Id":"73e54e70-dc66-4c1f-afa3-c462cf856513","Text":"menu","IsCorrect":false}]},{"Id":"c829824f-55d5-4fe8-b702-f0a560ccc8d3","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"3cbac584-443b-4ddb-9802-fcf9a8013951","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"509c39c2-7e6f-4a70-9143-e1c2d5a817ef","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"48d97ef7-2629-4be9-8a92-efed0c2645b8","Text":"POST","IsCorrect":false},{"Id":"1732ebf1-d6a3-42f4-91e9-377620d0c2da","Text":"PUT","IsCorrect":true},{"Id":"81446c87-3fcc-4824-ba4d-ed07b0999bef","Text":"GET","IsCorrect":true},{"Id":"6172dbac-5b14-4e01-94ea-9157faf65b92","Text":"DELETE","IsCorrect":true}]},{"Id":"509dacb7-09d4-4bd6-8d55-da721cd20c78","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"fe84bc30-c8e7-480f-b16b-46bc24c9afa1","Text":"404","IsCorrect":true},{"Id":"ac084b6e-2fbe-4f82-b2f9-7ff0a846e65e","Text":"200","IsCorrect":false},{"Id":"d7039be3-8203-4a19-b379-6fc0aa678da5","Text":"301","IsCorrect":false},{"Id":"1be8c56c-f5f8-4805-839c-d4b7b2b7541f","Text":"500","IsCorrect":false}]},{"Id":"5ed0f04f-b372-4357-8408-c2574b7337c4","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"6639cbc7-726f-47fa-b098-45d529052ed4","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('eb6fdb77-eb82-4af9-9eac-39ed6e21405b', 3, 6, 2, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"32aabb46-a0c5-4ae7-82c0-849130cc098e","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"34b4dfee-9d15-4cbc-8bd2-f278437d0008","Text":"PUT","IsCorrect":true},{"Id":"cb5bbab4-45f3-43b6-abbb-d9d71bcadbf4","Text":"POST","IsCorrect":false},{"Id":"06b334e3-acd4-4cc2-96ea-32a868f40c83","Text":"GET","IsCorrect":true},{"Id":"742a17d8-2936-48b2-bb1d-7ee26b04fbba","Text":"DELETE","IsCorrect":true}]},{"Id":"c109dd01-a1a7-4bb6-a7f1-a95f0430a059","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"ea75ece6-6b50-4d6f-970e-4608a9fb8521","Text":"menu","IsCorrect":false},{"Id":"3f578d6b-d812-45fc-b0c5-3de7b28a3485","Text":"div","IsCorrect":false},{"Id":"72f4ae14-ad2a-4f7a-96b1-cb4dc666c5f5","Text":"section","IsCorrect":false},{"Id":"97c47fbe-1085-4d53-83a5-e868278357a1","Text":"nav","IsCorrect":true}]},{"Id":"4522f6e6-6423-434e-a8d4-9ae9dad73422","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"bff8feb1-5ab8-4fe8-ba26-4e880c2ba12c","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"b7674581-cb2f-43ad-81a5-f139b00458df","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"8422a798-3aa3-4976-8477-971552f05a56","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"4804b0d9-75ca-4fd5-bd4f-9a753ab61d97","Text":"500","IsCorrect":false},{"Id":"5e23b17b-b13d-4f4a-bbf8-6688e74d39e6","Text":"301","IsCorrect":false},{"Id":"16f40b36-6ed2-4036-a070-4c4f9322f0a7","Text":"404","IsCorrect":true},{"Id":"41e0c20d-a7ca-4735-9a20-54cac258a982","Text":"200","IsCorrect":false}]},{"Id":"b7865ac5-02a8-4df2-8f37-94dc3b38e4a2","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"b80b4c20-629f-49f5-8016-fe45c6d488b9","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('c9275197-1b91-4f4c-b752-40a067c4cf37', 3, 6, 2, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"d4556628-1727-47f7-83d6-a3dc26243578","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"0ef34cb2-4db2-43b2-8020-0c2cd57862e5","Text":"section","IsCorrect":false},{"Id":"5d84dff0-6357-4d31-8e22-10c7d611b1d5","Text":"nav","IsCorrect":true},{"Id":"21aafb9d-cbee-4270-9462-e36a42df09f3","Text":"div","IsCorrect":false},{"Id":"bcebfa75-e5aa-4924-8d53-e4f80a25f716","Text":"menu","IsCorrect":false}]},{"Id":"6c7c37a2-7409-435c-9d8f-a09045bb04bb","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"cc4d97d0-35ae-40b0-adaf-1de653f7658e","Text":"PUT","IsCorrect":true},{"Id":"a8d3d357-b1e8-4932-988d-6614bbe03e6c","Text":"POST","IsCorrect":false},{"Id":"7a25b3d4-ef44-4966-8dc3-2799c2969ed1","Text":"DELETE","IsCorrect":true},{"Id":"0119f2fe-2212-457f-bf79-04653fad7ea8","Text":"GET","IsCorrect":true}]},{"Id":"495a89f7-5de1-4013-bbce-9b0ded52d1b1","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"62c8164c-7ef2-4703-990d-580950e23c15","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"f17287ed-d46f-4016-a5c3-0d51f47b4b5b","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"8106dc4e-84ac-4406-9a66-b22051b50782","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"c1c9f828-8896-4cea-902a-f2bd21673427","Text":"200","IsCorrect":false},{"Id":"36584164-a1c1-40bc-98dc-7af10345c21a","Text":"500","IsCorrect":false},{"Id":"a35e6511-8044-4b71-8d2b-9a7c8f72efde","Text":"301","IsCorrect":false},{"Id":"acb935cc-12eb-418a-ac12-dbd4d42d6272","Text":"404","IsCorrect":true}]},{"Id":"3d6be407-e1c8-497d-8559-17a8395f7596","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"7628448d-3437-4560-81f3-66265128a365","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('63db76c2-1ac7-4771-8752-4cc09bdb19ab', 1, 4, 1, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"1fba9a69-d23a-49b8-b72f-206f13c6035b","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"cea8dc4a-d4c7-4389-aeed-e172d4b40e61","Text":"Composition","IsCorrect":false},{"Id":"78e87d6d-a64d-40a0-ba97-2094bb426cd2","Text":"Inheritance","IsCorrect":false},{"Id":"6e3622ca-3abb-40ae-8cbb-a3e5f21093c0","Text":"Encapsulation","IsCorrect":true},{"Id":"7dc78993-965d-4a0d-bfad-6e334c93c198","Text":"Polymorphism","IsCorrect":false}]},{"Id":"e6d3aa31-a1c5-4629-86ff-90621ad1cdf8","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"dc598643-0221-4f8a-96e8-0eb4b6a39808","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"fd76c1b0-9a8b-46cf-b1e5-46119b921c92","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"54695bc9-bee3-439b-a3d3-9d6c6a1ef5c6","Text":"struct","IsCorrect":true},{"Id":"3f6a6409-b988-4d16-82d5-04ba97bfb330","Text":"int","IsCorrect":true},{"Id":"1a2b0815-25da-4fbf-a9d5-2f21e2f63021","Text":"string","IsCorrect":false},{"Id":"b4621ad6-8c70-4fa7-893b-cbba79fcfad2","Text":"A class instance","IsCorrect":false}]},{"Id":"36f8b300-de4b-46b9-89f4-3cd30a011903","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"e7afbd14-33f2-40f9-bf0b-f2803e205313","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"ffeb87af-0522-4713-81ad-03fe9e4b1f1b","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"7257e3c4-d97b-45c7-a881-6d388c61a342","Text":"A derived class can override it","IsCorrect":true},{"Id":"24f1a68e-3865-4768-a29c-e0adc54d0d38","Text":"It is compiled only once","IsCorrect":false},{"Id":"ddc18cbd-cda9-4feb-b970-fe5c7b0079ad","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"cd13d08d-9bad-4129-a253-b91c5919074d","Text":"It runs on a separate thread","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"4f2e2143-8b74-455a-8373-1b7ddc459c83","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('545e5748-bf3b-4a66-982a-5109a5a4650d', 1, 4, 1, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"374dc78d-7ea9-4f73-a275-7fa19a63ce05","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6fd5a6a5-8c88-47e7-99ce-a9442c0ae6c7","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"4db2e145-c9fb-4856-aea8-f4dc65c3196f","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9e1b15b8-94d7-43e1-b7aa-abf1bb4badf9","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"57bf41ea-fb8d-4b5e-8641-3640cbe60184","Text":"Inheritance","IsCorrect":false},{"Id":"6870a8ca-c53e-48ee-905c-53da9fd418a3","Text":"Polymorphism","IsCorrect":false},{"Id":"0d8a2096-28bf-4cf4-bcda-06ae398abb4e","Text":"Composition","IsCorrect":false},{"Id":"dad9cc1c-fa5b-4a8e-990a-8a80e9b2a731","Text":"Encapsulation","IsCorrect":true}]},{"Id":"624c5305-b8ae-4de4-827a-b5aad172b638","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9b039cb8-56c5-42db-9fce-00220478b2f0","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"db27b101-100f-4470-b3be-8221690290f5","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"013c6665-44d8-4e44-8f83-ddef8e1c55eb","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"88c9ba0e-3498-4cca-8de2-6c1213f5e55f","Text":"It is compiled only once","IsCorrect":false},{"Id":"07df7217-c9cf-472f-86a1-195a35fe2c89","Text":"A derived class can override it","IsCorrect":true}]},{"Id":"76c1f217-047d-4f16-beba-f82b7a21d5c7","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"5ad379b3-006a-49af-a913-cff97322ecec","Text":"struct","IsCorrect":true},{"Id":"f49a872f-0659-4e72-aaf0-97b73ab51ad9","Text":"int","IsCorrect":true},{"Id":"312a4440-2fb1-4f58-b677-1b8ebe808a11","Text":"A class instance","IsCorrect":false},{"Id":"06a5e717-9b62-481e-95b6-f5de4bbd40e9","Text":"string","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"a23d3035-b34c-478f-840f-d36d213c6f79","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('cf101513-ca69-4b9b-8ba0-6687a8a39882', 3, 6, 2, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"4bd2d5db-8e08-4c1b-aad0-92cd81f8df4a","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"399dd124-228b-4d4c-8542-cc1c08716d37","Text":"PUT","IsCorrect":true},{"Id":"d9cb9361-3631-4461-8c4f-c5b74fbdcddf","Text":"GET","IsCorrect":true},{"Id":"e27a4c0f-6be0-471c-ac31-139bba0f5c2d","Text":"DELETE","IsCorrect":true},{"Id":"19fc0ede-e1b8-4caa-ac89-e624158d6d42","Text":"POST","IsCorrect":false}]},{"Id":"50e4b899-89f6-4379-9ade-1907af76d3e9","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"db9ad630-90f9-4dfb-bc0f-29d8b4eef3e5","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"946c6154-64ec-4520-aaa7-e34b3b422f9d","Text":"500","IsCorrect":false},{"Id":"01477381-d70d-4ee5-bd73-efb0991438cf","Text":"404","IsCorrect":true},{"Id":"41c9eb6c-c528-44d0-8987-ba621c86136b","Text":"200","IsCorrect":false},{"Id":"a41dbb17-f968-487e-b259-3f4424f95e09","Text":"301","IsCorrect":false}]},{"Id":"5bf1eafc-5515-4a4f-8e3b-f948cd3226dc","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"dbb810c3-93cb-46a9-850c-a2b503c5036c","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"4938fce3-e7b8-4d62-8150-b31b7db89828","Text":"section","IsCorrect":false},{"Id":"95455dd1-0c91-4996-8f14-3ed9dea25eb6","Text":"nav","IsCorrect":true},{"Id":"e632d631-9f28-429a-927e-44977758ee4a","Text":"menu","IsCorrect":false},{"Id":"87c499d3-5993-4876-b3f1-31f0e43509ca","Text":"div","IsCorrect":false}]},{"Id":"ed1c73e2-9b69-4894-895c-eefe0a23a3d4","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"59760aac-eaa9-4639-8d7f-622593884a5f","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"021722e7-acae-48ca-9593-dc96d7c46cb1","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 1, 4, 1, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"f11c1dd8-6fac-4004-824e-72b6b9e76194","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"ede77e06-b355-4ffe-b79e-398832c128ce","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"caf2cbc8-a0c8-4c64-8225-a73de1499402","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"f267b712-87b3-4efa-be20-f629f135e308","Text":"Polymorphism","IsCorrect":false},{"Id":"e58e6b6d-5e43-471c-b31d-88031646ad6f","Text":"Inheritance","IsCorrect":false},{"Id":"ea9b3505-2b0d-469f-a79e-c3ce6cddf6f1","Text":"Encapsulation","IsCorrect":true},{"Id":"ca25552e-1cea-4284-af07-5aa3c8637996","Text":"Composition","IsCorrect":false}]},{"Id":"d1de18ba-0583-4399-a0dc-4e92cb44d1ac","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"73d824b8-5008-470b-896e-b8f8b413b378","Text":"It is compiled only once","IsCorrect":false},{"Id":"35cc5461-db39-4a03-9761-433ce9005b09","Text":"A derived class can override it","IsCorrect":true},{"Id":"71adbf08-ad2d-4817-b719-c6df7795df09","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"e2728d0a-a7c4-4934-868d-1e4437f856e8","Text":"It runs on a separate thread","IsCorrect":false}]},{"Id":"bf40bf9f-8209-475c-b52d-8f5310b6c16f","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c0b2a488-8c2f-434b-88a1-939c0f4e4e0e","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"aaa7a6e2-5f1a-47fa-b2f0-a0c7eb5d94e3","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"e8539fff-d61f-4d5c-a2de-a7b2eec26f9d","Text":"struct","IsCorrect":true},{"Id":"478e23b5-2f45-4743-8971-a03a5888bd56","Text":"string","IsCorrect":false},{"Id":"92938fec-d673-4fd2-a650-a02a50c01ca4","Text":"int","IsCorrect":true},{"Id":"06421056-f230-47c8-a9f4-d15feb1f0ef4","Text":"A class instance","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"8bdf6618-50d9-41e2-8b09-48287d136015","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('b9a15d95-a6cd-4c65-af23-6d383a923c9e', 1, 4, 1, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"24467bf2-f11f-467a-8e5c-64e837f61bd2","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9f341686-9d70-4bb4-8b84-c1b2b6a2e887","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"a97ffa99-3c91-4d0b-ab00-5a267661039a","Text":"Inheritance","IsCorrect":false},{"Id":"9500ff97-fe88-4fa5-8fab-d40d8df8faae","Text":"Encapsulation","IsCorrect":true},{"Id":"97a8d4e0-a77c-4105-9248-37ee36494916","Text":"Composition","IsCorrect":false},{"Id":"3a22a1ac-3df2-4b0f-802a-51952c5e1978","Text":"Polymorphism","IsCorrect":false}]},{"Id":"589cb3cb-a4ad-4eac-9696-9f162bea5789","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"51bdaf3a-96b1-418c-b367-a85daee63221","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"49275176-6d2d-4476-b980-ac8587beb582","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"b04146f4-513a-4263-8f3f-3c129ce4d9d8","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"eab501c1-a6e8-44ca-806b-fa62781c1bc4","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"597f205b-e592-48b1-a47e-233f6a0f72bb","Text":"A derived class can override it","IsCorrect":true},{"Id":"5092584e-ff29-4acc-b9ff-3d42bbb6704c","Text":"It is compiled only once","IsCorrect":false},{"Id":"3d87eff6-059b-448d-b37f-e05a81f80590","Text":"It runs on a separate thread","IsCorrect":false}]},{"Id":"15093c7c-c6f4-4b2d-b499-ed90259265a9","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"623d13b1-ee64-4209-814a-6bb15ab488e6","Text":"struct","IsCorrect":true},{"Id":"fab3c8a4-701d-4cb2-b78e-1dfc82371e0f","Text":"string","IsCorrect":false},{"Id":"24c1d408-798b-47a4-a4b6-adc70ff32de7","Text":"A class instance","IsCorrect":false},{"Id":"dedf6070-b6c3-4561-b1c8-4c69319a8702","Text":"int","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"50ab693f-2feb-4e97-841c-60225fa6d238","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('459dd676-cc8f-431f-a0df-71e861a4ecc5', 3, 6, 2, N'171b46a5-df3b-4974-b741-a821d56e0e65', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"966d84ca-1acf-486f-96b4-51f595c32491","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"fca2468d-cc08-4ad9-a3a5-e87d9dd8a804","Text":"DELETE","IsCorrect":true},{"Id":"47811ea8-4c29-4547-b580-cb464de69ddf","Text":"PUT","IsCorrect":true},{"Id":"75fd434e-4a56-4cbf-a989-476c9d1279d2","Text":"POST","IsCorrect":false},{"Id":"1d9464b1-2ffc-4cf3-888d-a4920f1a6b63","Text":"GET","IsCorrect":true}]},{"Id":"24ac4f7c-de98-46ef-9cc2-1ca511a0a562","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"bf8d9f7f-a71c-4194-a185-2bae604eb7d2","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"4eaaea54-fc17-46e6-b6fb-f6ef8a408049","Text":"301","IsCorrect":false},{"Id":"34ec3071-2b51-4199-9612-696b888cbec1","Text":"404","IsCorrect":true},{"Id":"af445a2c-2eb1-4b4f-ada2-f0a72cd52946","Text":"500","IsCorrect":false},{"Id":"76a6b542-1840-47d9-a13b-c7f7fba23b18","Text":"200","IsCorrect":false}]},{"Id":"80cc380b-ccf6-4a2e-8981-9ab3a6dee0e4","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"990a6929-337c-4ff2-9562-7e01df1b0e35","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"906fcc03-ea6b-4f5f-a031-06935cc38d08","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"2b9945d9-0825-472c-bd9b-8e518ef5d14c","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"8cf77b90-153b-4e7f-b990-77ce89e43701","Text":"div","IsCorrect":false},{"Id":"c7a7c5a7-2e22-4ecf-8450-fa0ba09dfc71","Text":"menu","IsCorrect":false},{"Id":"2ccf9409-e095-4b48-a4a1-6d6b75237109","Text":"section","IsCorrect":false},{"Id":"079ea805-5f55-4a84-bb75-502858e27f26","Text":"nav","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"f058a41f-965d-4550-a3c5-107649ff8e73","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('7313e165-6040-4bd6-b14a-7d444029f775', 3, 6, 2, N'37af797c-202f-4244-883c-a8d66f4e5207', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"3aa58e94-ec2f-4fac-b7d2-d8a34d989e22","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"917cd265-5ee6-4d82-8b1f-9011cb976677","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"36e667ca-398a-4ca6-bc62-d89de0375d9f","Text":"section","IsCorrect":false},{"Id":"4b72d29a-f556-456f-a7a7-43c92e166c91","Text":"div","IsCorrect":false},{"Id":"8166308c-b545-42e4-84ee-a42a1f994527","Text":"menu","IsCorrect":false},{"Id":"8eeb08d6-0036-49f5-b0ff-db8f263810d2","Text":"nav","IsCorrect":true}]},{"Id":"52a20569-1f20-4747-bfe1-69b6a0ea610a","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6dd0c74b-6dd4-480d-b998-70d16358faf8","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"bea0062a-fda3-41e1-b4e3-bf1e8294378f","Text":"DELETE","IsCorrect":true},{"Id":"6198dbf2-025d-4a14-a798-caf007a7675c","Text":"PUT","IsCorrect":true},{"Id":"b6211bc5-b010-4e72-84a8-164f1b8a885d","Text":"GET","IsCorrect":true},{"Id":"c9cad30a-d352-4904-8367-b9e7b769d535","Text":"POST","IsCorrect":false}]},{"Id":"d7de1406-cdc5-4e2b-b4b3-87cbc852c31a","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"85194580-d554-43a4-ab4e-7c7ed3c538ee","Text":"301","IsCorrect":false},{"Id":"8939f3d9-b80b-4a30-b773-3aca2e616919","Text":"500","IsCorrect":false},{"Id":"9876eae9-7707-4911-8143-f6eb1b224234","Text":"200","IsCorrect":false},{"Id":"276339ce-2c70-4387-b658-a55cde964597","Text":"404","IsCorrect":true}]},{"Id":"924bd755-93ec-4804-96ac-19fbfeac1608","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6d03c5c4-3721-4f30-a2ba-60f289e89f52","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"d9590a1e-c13f-469b-b22a-a8701afc9975","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('4b16946a-8980-4dac-8475-81fd8a952b70', 1, 4, 1, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"95450035-8775-4d30-adf0-adc47e583d7f","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"7d96fb31-7a61-4404-8916-596edc05b960","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"247d163e-efc8-43a0-a022-8f35cedaa4a1","Text":"Inheritance","IsCorrect":false},{"Id":"9abcab40-6275-46e7-aadc-00c9ad41d5b2","Text":"Composition","IsCorrect":false},{"Id":"24bda2f0-d342-4bf1-ba27-08ff421dbf1c","Text":"Encapsulation","IsCorrect":true},{"Id":"7b42cb51-1ec3-490b-bd63-ea36c8c071c6","Text":"Polymorphism","IsCorrect":false}]},{"Id":"aebc65a0-0238-499c-950d-b7a7be68d032","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"16c76881-733e-499d-9466-66fe62f2d39c","Text":"A class instance","IsCorrect":false},{"Id":"aec58d2e-33c7-4b02-9df8-5fdc59100950","Text":"string","IsCorrect":false},{"Id":"bf56bb29-d6d2-46f8-b42e-c33b7b518bdb","Text":"int","IsCorrect":true},{"Id":"550ae1fd-c05f-4f25-938d-8f74359f5535","Text":"struct","IsCorrect":true}]},{"Id":"1c51ef24-6a7e-42e3-9294-bccdadb4133f","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"fc57f659-4735-46a5-b4b2-d12ffef31a10","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"0cc903ba-34b9-49c2-8730-68480360a032","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"2911f509-138f-42b3-87c1-cc0c9600cc4c","Text":"It is compiled only once","IsCorrect":false},{"Id":"03d3e302-60ba-442a-9421-05cfcd160551","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"4f8b1f98-97b4-44e7-90fa-bbc91947c431","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"4919c956-22ff-491f-988b-51a0ba812d4f","Text":"A derived class can override it","IsCorrect":true}]},{"Id":"4e496878-3ec8-4a2b-8221-221bf83032af","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"fca2762c-5d88-4ac4-a87a-b5c33880829a","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', 1, 4, 1, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"9078d04e-8299-4000-99a6-131c37cd4cf1","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c8772cb1-e0de-41f0-8c2e-6cc2302ca288","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6f789556-efde-4868-acf2-8ac09682d09a","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"d5ecfd5a-df0a-40ed-b511-b896d86bc6c4","Text":"struct","IsCorrect":true},{"Id":"bdcfdea4-d28d-4bbf-bbb6-005545bd85c0","Text":"string","IsCorrect":false},{"Id":"0e75e6d7-e638-4ff4-b923-fa292a82782f","Text":"int","IsCorrect":true},{"Id":"711c55e3-10f6-449e-a7ad-f241aae590ad","Text":"A class instance","IsCorrect":false}]},{"Id":"9242f009-166a-42a6-bf1d-cc5950961d76","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"6bb9ce69-d5e9-4ff1-b2c0-7acc4df55196","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"82024330-6839-4706-a5d9-bc36928640db","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"68c8a498-cfab-4cff-86ec-b9af1285925f","Text":"It is compiled only once","IsCorrect":false},{"Id":"fee27e3a-4f16-4900-927b-fd05b951dadf","Text":"A derived class can override it","IsCorrect":true}]},{"Id":"5115dc44-2f28-4616-a4d8-33084be2ce9f","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"d71c5133-b4b0-422a-b6a7-fd4f5f9fe8a0","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"636c9b43-b241-4c35-959a-9518bb164efb","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"f8ef66b0-0aa2-41c3-bbcd-02658a9c2f47","Text":"Inheritance","IsCorrect":false},{"Id":"0fb3fef9-1ce5-43bb-a2ce-3f3ff24ba12c","Text":"Composition","IsCorrect":false},{"Id":"486e6bb5-ec16-48b3-a298-774cc2e3465f","Text":"Polymorphism","IsCorrect":false},{"Id":"c8b53d25-ad77-492b-a09f-83cfde5ce92a","Text":"Encapsulation","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"3a6d6982-a075-4774-8601-cd6b70fc3719","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('29ec3a07-9964-468d-822b-8b26555ce01b', 1, 4, 1, N'171b46a5-df3b-4974-b741-a821d56e0e65', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"2a031d2a-9132-4db6-a5df-2fb88781bcc5","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"b735a825-f9c2-40b4-87c9-6a061ed2a05e","Text":"Composition","IsCorrect":false},{"Id":"5025a3c4-cef8-4c10-bd09-a3a9fdde4df7","Text":"Inheritance","IsCorrect":false},{"Id":"dc5905de-2d8f-4fed-9d54-66be449d1e64","Text":"Encapsulation","IsCorrect":true},{"Id":"0f523ed5-6c67-49ce-96ab-20e8e984ea3c","Text":"Polymorphism","IsCorrect":false}]},{"Id":"aa6f9832-0f25-4e20-81c5-7f98068c9582","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"fe1d5fed-65f3-4734-88d6-72a2bd2bf5cb","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"2c4b22c4-0b30-4a03-945f-c8b4e7d9a4e3","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"46883040-c67d-41f8-b64b-27bbb8a00f50","Text":"It is compiled only once","IsCorrect":false},{"Id":"21a7536f-9ab1-42b7-8a32-ef1a277bebd5","Text":"A derived class can override it","IsCorrect":true},{"Id":"fcf796cd-d5c4-4275-a9af-057360251644","Text":"It cannot be called from outside the class","IsCorrect":false}]},{"Id":"5a228dd6-0949-4afb-a18f-ccc92cdc2f6f","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"a6d3a044-f790-4fd5-8cd5-e0ed1b52fcf6","Text":"A class instance","IsCorrect":false},{"Id":"a56b8bac-37f1-445b-b44e-227539a6468e","Text":"int","IsCorrect":true},{"Id":"4d836a94-a088-450e-90b0-65325fe5c9cc","Text":"string","IsCorrect":false},{"Id":"8771ca43-8ea0-4ff7-93aa-70eea26868c0","Text":"struct","IsCorrect":true}]},{"Id":"5d0de82c-0c9c-49cd-8129-63658c44e244","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"6c4f996e-f2cc-4d23-9bdc-769d766c9dc2","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"ac7a2be9-5af2-407a-b380-26fc2d2e84b4","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"899aa2aa-8607-4063-aaac-620f6fc6700b","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('065018fd-aeac-4cb2-bc39-8c6bd0477f8e', 3, 6, 2, N'2f9efe17-ed2e-40d3-a442-fc221655a291', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"ca2d9cda-cf1b-4430-b3f0-32e3af296bc8","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"e620c30f-902b-41f5-bc6f-1f4d7e9f77a3","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"8a19f7f8-bd44-41ea-9d69-07dd2bdf0ea3","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"7d1ad8d0-f87e-400d-b445-a9d8122653f0","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"31dd717e-320a-4f67-9010-08708240e382","Text":"menu","IsCorrect":false},{"Id":"8d1f021a-217f-4e04-a31d-89e969509258","Text":"nav","IsCorrect":true},{"Id":"89098708-911f-4546-89f9-85f23c42d139","Text":"div","IsCorrect":false},{"Id":"4bb846cd-2bfe-4b44-8853-804cdb03e018","Text":"section","IsCorrect":false}]},{"Id":"f29f08d7-6369-41c7-a096-ad2ce6b876de","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"4ce19f60-86e1-4287-9d35-1789301ec015","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"e51abe0e-568a-4846-821f-5fa022e3eb58","Text":"PUT","IsCorrect":true},{"Id":"30a3355a-4c0c-4d5b-b5f7-0db1cd9a9be5","Text":"DELETE","IsCorrect":true},{"Id":"37831bc7-a6e1-4e19-9102-8c419b152171","Text":"GET","IsCorrect":true},{"Id":"61bbbb2d-dc3f-4a1a-9a83-73391b2bd479","Text":"POST","IsCorrect":false}]},{"Id":"527423e5-da59-497f-9f23-476555012df5","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"c417db2d-0ec2-4cf6-8920-1b5b73c1086b","Text":"200","IsCorrect":false},{"Id":"a938de3e-8ba6-4b28-b782-a2b50453ba4d","Text":"500","IsCorrect":false},{"Id":"5c8bd5d3-5fff-4642-8d37-ac69651f3bde","Text":"404","IsCorrect":true},{"Id":"a9c43ce4-f14a-4a0e-9198-ec67c7879b5e","Text":"301","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"8fa01157-ec3c-42c1-8155-c0064e7b0378","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('b7dc1e10-b5a4-4efc-938f-ad9952d08609', 1, 4, 1, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"56058119-e23f-4a26-874b-cc8594a5fc63","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"47287aa5-0e82-48f0-a7ed-bfdafa37a2d0","Text":"struct","IsCorrect":true},{"Id":"eab0fe71-c15d-4219-9e1e-a1416f6b5aac","Text":"int","IsCorrect":true},{"Id":"f50e0fe2-0999-465d-8ff1-642b12d695bb","Text":"A class instance","IsCorrect":false},{"Id":"46a1abfa-0e9b-4cff-be25-2dca58dd1d14","Text":"string","IsCorrect":false}]},{"Id":"1d520eb9-386d-40fe-a84f-f7831cfc06d2","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"3fa87e95-987d-4d75-8cc3-ba44c84a39ca","Text":"A derived class can override it","IsCorrect":true},{"Id":"4abcd770-d90a-4f1b-9e9a-e28741825399","Text":"It is compiled only once","IsCorrect":false},{"Id":"0e745c0c-758f-4a62-b96c-e30861e22ff3","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"b7ed49cf-c139-44a8-8604-b08a939ec012","Text":"It runs on a separate thread","IsCorrect":false}]},{"Id":"9fbb6ad6-86a1-4d58-bed2-d301e786033d","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c1978057-d177-4fbd-9a75-f0e3be43a755","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"02af5a27-b9cd-4e2d-ad99-10460428f965","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"93af177e-4d01-4b6b-8a97-bc3aaf180b7b","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"48a79ab4-3de8-49af-8b9c-e6036753f815","Text":"Inheritance","IsCorrect":false},{"Id":"851ada1d-2ce6-4a50-b429-04e479f8997b","Text":"Encapsulation","IsCorrect":true},{"Id":"b9ee6fb2-be80-40ed-9b03-cf687205aa9d","Text":"Polymorphism","IsCorrect":false},{"Id":"124a70de-aae0-4e83-bced-12ff9ab65e11","Text":"Composition","IsCorrect":false}]},{"Id":"7dfc9060-6666-43e9-8755-d43d0ba35a1d","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"a6d2182c-5eac-43b7-98cd-bd49297ff3f1","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('9f5c900c-be29-4262-9f1d-b42f4eda1a8e', 1, 4, 1, N'4630270c-696b-4874-89ee-e96f30a7b14b', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"396ddfc8-7900-43df-b64b-d571bb77745f","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"a1236ecf-3716-4eba-bf2f-45f447155bb6","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9364e61a-c201-446c-bf20-9f75df8b6ffa","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"bf033eac-a642-4e13-a9ae-5e5d322dc034","Text":"Polymorphism","IsCorrect":false},{"Id":"ff29b986-a662-4d5b-be34-422d079197b3","Text":"Composition","IsCorrect":false},{"Id":"1bbef8f5-4dac-4329-83e9-e855b9900a42","Text":"Encapsulation","IsCorrect":true},{"Id":"c9e07b80-30e9-4cde-939d-2e3a6c7b3dc8","Text":"Inheritance","IsCorrect":false}]},{"Id":"c1c2c18c-9eb5-46c2-a6d6-437f8012226b","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"91c9327f-547e-4cf7-9e8e-64a1ddee9c4c","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"3f608bc3-b113-40ad-a66d-048bf02b4439","Text":"A derived class can override it","IsCorrect":true},{"Id":"44512ac9-60b5-4ab7-8e96-86b9164ced05","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"9d37f231-63b2-474e-b29f-bf74d5a12832","Text":"It is compiled only once","IsCorrect":false}]},{"Id":"6076e9e8-4b0d-4bd2-a0cb-69d9aaac2e9c","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"51e7c0df-84aa-4861-9dbf-c328a042c92d","Text":"int","IsCorrect":true},{"Id":"67d67966-f346-467c-bb87-d1676646ee7f","Text":"struct","IsCorrect":true},{"Id":"6976e4fa-f7c1-4dc9-a27d-a6a98e972215","Text":"A class instance","IsCorrect":false},{"Id":"bb0fbfbe-97d7-4b77-8343-3d72adaccd13","Text":"string","IsCorrect":false}]},{"Id":"3886bbff-b885-4894-99c9-a6e2747aae32","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c0fc1edb-cab0-44de-8a4e-06dca69ee031","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"db765733-f735-4b52-8d7d-75c98ac5c9a6","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('cfde94b4-7a05-465c-8118-b53e0255f3db', 1, 4, 1, N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"b356fb8c-894e-4a45-b0d7-6175f9f05905","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"973cc19c-f2cb-4cc5-ae0c-86e543e7b762","Text":"Composition","IsCorrect":false},{"Id":"21db3d0f-1389-47cc-9373-61313228dce8","Text":"Polymorphism","IsCorrect":false},{"Id":"55cb429f-dc66-4f71-b6d2-00015802df05","Text":"Encapsulation","IsCorrect":true},{"Id":"63959c97-c07b-41f4-9660-d49afc469255","Text":"Inheritance","IsCorrect":false}]},{"Id":"1d9157c3-8228-4b26-ac61-74cb0eb95b5f","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"75090bd5-59ed-42cd-8920-cb73bd383271","Text":"struct","IsCorrect":true},{"Id":"185c9be9-c2ff-4994-bb9f-6e55b05dc9bb","Text":"string","IsCorrect":false},{"Id":"db290fc7-6309-42b0-bbc1-88572f01d201","Text":"int","IsCorrect":true},{"Id":"0294e465-7447-44ed-910c-f1ea7be9c80b","Text":"A class instance","IsCorrect":false}]},{"Id":"d4c0d15c-889b-4873-b605-5d82489ea2be","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"4636e74d-1199-4abc-8ca1-3cf46e9f7cac","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"e277841a-669d-4f92-9a7c-fa03a7331c87","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"71204ae6-f255-444b-b6cb-83fe2c816474","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"fffa6c0f-62ef-4a6f-aaad-48346327ba20","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"3e8c96a5-4f3c-4efc-8d30-c7a3d531c839","Text":"It is compiled only once","IsCorrect":false},{"Id":"e819bac6-76e5-4ff2-b8d2-541b5b475614","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"a2af11b6-5764-4c62-bf86-9b3bf1acffb4","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"182cf380-f87f-49c0-a99d-f464af6be7c6","Text":"A derived class can override it","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"fcf65cd1-64ce-4493-b476-ffb1367759d8","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', 1, 4, 1, N'2f9efe17-ed2e-40d3-a442-fc221655a291', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"52263645-e30c-4270-80b9-284c5eb02639","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"18b8e35c-93fa-4868-87e1-5bfface9c35f","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"fb6aea4f-c69c-4240-8a77-2776f4a850cd","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"8998204f-047d-45b6-9068-be33acfd0922","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"0d313312-ac0d-4705-9b37-1924568da89a","Text":"int","IsCorrect":true},{"Id":"b8e56f89-8b85-45b1-81f3-aad3dd3586a6","Text":"A class instance","IsCorrect":false},{"Id":"dfa66107-df23-4bd1-8755-ba3cc88735de","Text":"struct","IsCorrect":true},{"Id":"48c34e8d-a498-450c-943e-d598b01353ad","Text":"string","IsCorrect":false}]},{"Id":"fc3e3e05-b9bc-49e5-8971-486923b17191","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"21c5e6b2-4db9-4828-af8e-09122f3c43c5","Text":"It is compiled only once","IsCorrect":false},{"Id":"f8fd5c66-48f2-4856-8571-2136c8ccd00c","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"ffcfae89-ad40-478d-954d-65fdb9ff734a","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"613d480e-8ed4-4594-b384-8ad0d5647a30","Text":"A derived class can override it","IsCorrect":true}]},{"Id":"908f59fb-45ed-4d18-8317-0b8678fb7af2","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"5fefaec6-e034-4155-839a-0237c1776c10","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"945821f8-d484-4582-8385-1256a91643a5","Text":"Composition","IsCorrect":false},{"Id":"ae9f5caf-b76c-40c2-8885-a51c9f480060","Text":"Inheritance","IsCorrect":false},{"Id":"6bbbd392-4223-4f54-91da-b4485c60350f","Text":"Encapsulation","IsCorrect":true},{"Id":"b6fcc027-17bd-4534-aa3d-d186af19da52","Text":"Polymorphism","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"a5873567-de3a-4d68-bc5e-155fbc97b76d","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('1fa2adb2-2638-47f6-8111-c895647fcb61', 1, 4, 1, N'14cf6bb3-ff12-49d2-9bba-58112508d150', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"f43f090d-921d-47e2-92f9-a6273df9d49b","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"2a6400f1-3d7e-4678-9ad2-88c5c1d34ae7","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"cbc3fad9-10f1-4fac-ad4b-6c52de3860ef","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"41aad07b-0a64-4b63-a89b-30e7d157837c","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"ffa15cd4-7f82-4e26-904b-8ead5177884b","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"ff6d59b8-253e-484e-8ca3-9ff799c2b3dc","Text":"A derived class can override it","IsCorrect":true},{"Id":"e069ec9c-9154-40cb-9a5d-270266d20d9b","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"ec9ac504-9211-48bc-8b64-0090964b486d","Text":"It is compiled only once","IsCorrect":false}]},{"Id":"6008b1a6-7ae4-4cb6-ab56-069ab0bf7122","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"91857f75-6207-4d15-8ffd-17115ecd5aee","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"3a21eae4-30e0-419a-b4a1-a4eb7916bb6e","Text":"int","IsCorrect":true},{"Id":"1481f3b6-15f6-4632-9acc-f4e72d24430d","Text":"struct","IsCorrect":true},{"Id":"0eb7ac08-0296-4f7e-8c65-220432596969","Text":"string","IsCorrect":false},{"Id":"fd5e35be-a6e4-4cb5-a128-bc3091755c99","Text":"A class instance","IsCorrect":false}]},{"Id":"cac74910-740c-493a-a637-fa583f315fd0","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"ff08a521-fcd5-4107-b968-7e3458063aae","Text":"Composition","IsCorrect":false},{"Id":"994ea0a5-4090-4c6a-9e30-9cafb14cd61b","Text":"Inheritance","IsCorrect":false},{"Id":"efb09fbe-3d94-4ebf-a9da-6dc612625f6d","Text":"Polymorphism","IsCorrect":false},{"Id":"22c8d512-2137-47f5-8015-9249d19a7ca6","Text":"Encapsulation","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"0c6288d3-b4bb-4a6b-93a7-c7dc794ac590","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('893471a0-ce17-455a-a69e-ca0ec020e838', 1, 4, 1, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"656ab756-9739-409a-9638-f5342e800ee6","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"3e5af771-261a-42ec-8e64-e2129c90f896","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"3e64c9cb-c794-4935-9342-e3a3bd6c2ae7","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"0a530879-9242-4c14-87dc-6890b3df7a9d","Text":"It is compiled only once","IsCorrect":false},{"Id":"20ad0f63-820e-459b-820d-b2e07010df8c","Text":"A derived class can override it","IsCorrect":true},{"Id":"28497edc-d0a8-4785-938c-579b49fe7384","Text":"It cannot be called from outside the class","IsCorrect":false}]},{"Id":"7216d220-48d1-45d7-995b-d2251d8f0000","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"ee05ca3e-a41e-49dd-b239-b29eaa86be56","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"292a9555-7f45-4f49-b2f6-d7f41c17d78e","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"034a2692-154c-4c34-83f1-e6b2f6aaef68","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"d7fc86b2-c71b-4950-bcbe-cbe06807ad02","Text":"int","IsCorrect":true},{"Id":"86b01ba2-202d-4ab6-ae1a-2f0f9d80aa55","Text":"string","IsCorrect":false},{"Id":"829aca6b-5256-4c71-a72c-94ca812d1436","Text":"struct","IsCorrect":true},{"Id":"f8d438f0-88f8-48a6-b423-eb0654757ef0","Text":"A class instance","IsCorrect":false}]},{"Id":"bdcf922f-c565-44cc-a575-5ce374fe2c21","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"a3346b6b-f0e3-4d76-abc9-30df2bc42479","Text":"Composition","IsCorrect":false},{"Id":"972ee02b-208f-4d81-93f3-38bbbb19f82b","Text":"Inheritance","IsCorrect":false},{"Id":"76d3cedc-6819-4254-af21-4041b0451173","Text":"Polymorphism","IsCorrect":false},{"Id":"bb45c6e9-a100-4bc6-9cdf-35a3ef1b137d","Text":"Encapsulation","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"d8b56362-0bce-44bc-a33f-ef9101174237","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', 1, 4, 1, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"25496325-0343-428a-a28c-102a91eab2a5","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"5cb1045f-4944-407c-9dbc-137df1283e1e","Text":"string","IsCorrect":false},{"Id":"1cdcb820-f59d-493a-bbc5-9a7b3f527137","Text":"struct","IsCorrect":true},{"Id":"e63b0696-ce69-493d-a5c5-7306c2f37434","Text":"A class instance","IsCorrect":false},{"Id":"d12eaa28-bd51-4fb4-99fe-774c315afcd1","Text":"int","IsCorrect":true}]},{"Id":"1ccdb4e3-bba3-44fe-a3c4-8d7be7ac03d0","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"b01f634c-c484-4519-9140-ed5dd35f3289","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"ee5f8886-5b7f-43d6-b005-e53e62109146","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"c48952d4-4a11-4cb4-8a58-c8655ab11565","Text":"Polymorphism","IsCorrect":false},{"Id":"20fdbb2e-5f6f-4a4f-996a-cf2673922fcd","Text":"Composition","IsCorrect":false},{"Id":"d8f7d175-f7aa-4133-ab01-d12e54b65d56","Text":"Inheritance","IsCorrect":false},{"Id":"941008e3-8acf-4c0b-9f92-b4fc762e804e","Text":"Encapsulation","IsCorrect":true}]},{"Id":"7aee9e61-966f-4af6-b9e2-ed67b9972b1b","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"8054e7c1-f217-401f-aab0-7d8683531fe9","Text":"It is compiled only once","IsCorrect":false},{"Id":"b46976c7-689c-4f58-9d0b-ccd346cb2f9a","Text":"A derived class can override it","IsCorrect":true},{"Id":"e20d784e-9da2-4084-ad4a-bfcd7ff6b720","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"a278fe15-c765-4710-badd-1ab37a9c096a","Text":"It cannot be called from outside the class","IsCorrect":false}]},{"Id":"fb6e9e8a-085e-4efe-9957-c1535acaca25","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"1c0ccb08-dae7-4fe6-a5d1-932b6bcd0ad9","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"d46ed6b2-e406-481d-947d-b51e4f46ae2b","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('d60c388e-409e-4fde-a681-d10a71d7db77', 3, 6, 2, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"23ff9ed8-9dcc-4eb0-b3a5-5e3ece0decc6","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"0bbe2d53-c152-4b41-9552-1f05f4c4f535","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"f28c1fa8-8207-429e-86fc-37194816f732","Text":"DELETE","IsCorrect":true},{"Id":"2f02521b-3f1b-481b-9b47-13727eeb42c4","Text":"GET","IsCorrect":true},{"Id":"75b5865a-5e90-487e-a806-8bd053f3269a","Text":"PUT","IsCorrect":true},{"Id":"18e5119e-b812-4ae6-9168-72f460bc4106","Text":"POST","IsCorrect":false}]},{"Id":"71b6383e-b91b-424c-bb00-2cf8cedd5561","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c0352c91-222d-4454-a8f0-b066fca3e7b3","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"208a2147-224d-4918-8d56-5322943eb1fb","Text":"menu","IsCorrect":false},{"Id":"05f63af5-3027-4050-97a4-e9ac56808ed5","Text":"section","IsCorrect":false},{"Id":"dacee658-0f51-45bc-8206-b409ae70436a","Text":"div","IsCorrect":false},{"Id":"6fb09ec2-fe8d-4311-8cba-96dfe221ecba","Text":"nav","IsCorrect":true}]},{"Id":"d761a094-e255-4254-b2f9-3f98d2e45f7f","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"f25e5a67-a1b8-4e28-b6df-c00959776da5","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"a5a21a60-0016-4b59-9a70-79690f27187d","Text":"500","IsCorrect":false},{"Id":"ba5129ee-1a48-4f6b-aeb1-79265e580622","Text":"200","IsCorrect":false},{"Id":"f9d58856-2393-4816-ad7f-34468fa162fb","Text":"404","IsCorrect":true},{"Id":"46f639c4-4835-48be-a5b1-4dd28ede806d","Text":"301","IsCorrect":false}]},{"Id":"1a22a5cb-a0c6-4329-9ad7-080939a608ee","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"ecca7e87-8488-4d79-ab21-fc66f1fb2e05","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('c074cd07-cde8-44cb-aacb-de56637fedc5', 3, 6, 2, N'f39a6692-e419-458a-b8cd-cfd841580739', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"ee41c8d6-aa6b-4811-b484-365968c1b2c0","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"e0cf1c87-e9d7-4256-a63d-115e1d761c55","Text":"nav","IsCorrect":true},{"Id":"72290ed5-0d3f-4031-8678-81bb6b98d353","Text":"div","IsCorrect":false},{"Id":"209571d4-b9c0-4c6f-909a-eb9246408d4b","Text":"section","IsCorrect":false},{"Id":"c1a92b17-a8a0-4191-bc83-87221af0d6b0","Text":"menu","IsCorrect":false}]},{"Id":"90285377-8d57-491e-8a0f-0cead72a4943","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"8d92cc34-d9b2-4883-a147-93960ffda693","Text":"500","IsCorrect":false},{"Id":"0c86d477-8234-4b46-bf9b-99a07a3d10e3","Text":"301","IsCorrect":false},{"Id":"8c56c3a1-6170-4dad-b10b-80a82d086e01","Text":"404","IsCorrect":true},{"Id":"fb6317c8-78a1-4777-8054-7656fba2b82c","Text":"200","IsCorrect":false}]},{"Id":"2fe203ef-b685-4d6f-95ee-e2da524f7745","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"e6a05ab1-1e48-4e40-b72b-9f1f40f8a54a","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"be8aea19-5a20-4c3a-9026-8509c98fd162","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"556a352f-b500-4a7d-9b31-2fd2a06cdd58","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"fa142ea7-915a-4db7-be3e-830707dbc359","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"8486a83c-4554-461a-a490-f4319d0285d3","Text":"PUT","IsCorrect":true},{"Id":"2da20a5d-0ef5-40e5-a612-b967ae613f93","Text":"GET","IsCorrect":true},{"Id":"0210777e-c801-4e4b-a17f-0a6c4f0993ee","Text":"POST","IsCorrect":false},{"Id":"c1508206-9fcb-4258-9abc-ce9624a4464e","Text":"DELETE","IsCorrect":true}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"464db87c-cafb-4b2d-a8c0-cb187a012418","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('b709500b-af27-4a54-9df6-ead40e330fb7', 1, 4, 1, N'e9983342-9d02-4610-9a1a-dd8c533b1e70', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"94d3bc16-d22d-4873-b4fd-50a408fe95a5","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"77be6a75-8a32-4fdf-8ce2-884ccb31bf08","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"70c1293c-2e8f-4fda-a6f5-cdc7cf09c92e","Text":"Polymorphism","IsCorrect":false},{"Id":"b8bd98c6-7224-4885-a6c6-280b4304840f","Text":"Composition","IsCorrect":false},{"Id":"4fc3a579-9b5e-43cd-be03-bb96f0a5fc97","Text":"Inheritance","IsCorrect":false},{"Id":"206054a2-7f83-44e9-bfff-7446b9321680","Text":"Encapsulation","IsCorrect":true}]},{"Id":"0c2bce87-4ad6-4e35-bd42-52d7f6bca1dd","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"8a4ff54c-7213-4473-8e5b-98c5030e00b7","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"7c0ec313-553d-49cc-85c7-9aa0b62a7fd8","Text":"string","IsCorrect":false},{"Id":"9639b761-8803-4103-95ca-296705f6de57","Text":"A class instance","IsCorrect":false},{"Id":"af836bef-6daa-4e70-a1a2-58d09b8c5005","Text":"struct","IsCorrect":true},{"Id":"0cb11c19-76d5-4953-bbf2-861e31e4c6b6","Text":"int","IsCorrect":true}]},{"Id":"240b7786-50e4-4fd7-81e7-dde1784e7368","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"a0e0d64a-d939-4610-8398-2fe881867654","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"c09d9add-741a-42de-a2b3-6071b45db31e","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"ee9e7151-a303-468d-862e-92a3b6395873","Text":"A derived class can override it","IsCorrect":true},{"Id":"96cb1e5b-f4fd-44a0-8b61-0dabb6e8a7cf","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"069dbd4f-e6dc-487d-9db3-1d0ad4ebe1e5","Text":"It cannot be called from outside the class","IsCorrect":false},{"Id":"ef05ad99-0de5-4fbc-9099-3afbb243ad40","Text":"It is compiled only once","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"2638108c-1329-4352-97e6-b21667aec55e","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00'),
('3d738060-eb51-4e44-96ff-f2c2da102210', 3, 6, 2, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"57e7383c-3a82-43d9-b640-9657ee6b51e1","SourceQuestionId":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"146cc75c-c9d3-4b99-9c10-04083eae0bd6","SourceQuestionId":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"79b485b2-88e8-4cce-8ea7-00558279f69e","Text":"menu","IsCorrect":false},{"Id":"c418f9b2-a7a7-4d89-b030-54c59601ae6d","Text":"div","IsCorrect":false},{"Id":"96661443-3fa1-4400-8881-cda27e667994","Text":"section","IsCorrect":false},{"Id":"60404102-47f2-487a-853e-9c77425cf98c","Text":"nav","IsCorrect":true}]},{"Id":"741de5a5-149b-4061-a369-7cb66f944bb2","SourceQuestionId":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"9a6dc977-396b-4ce9-8262-95e34c28b8f1","SourceQuestionId":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"5fe44043-275a-42d1-9838-4d72c8ca026f","Text":"500","IsCorrect":false},{"Id":"03aa3a6f-a35d-4ad0-b6c1-2a2a424060f8","Text":"301","IsCorrect":false},{"Id":"6a88227a-fd7c-4d32-8eb3-01596acd9f7d","Text":"404","IsCorrect":true},{"Id":"9b66f060-279e-4eba-867c-fdeecf897ee8","Text":"200","IsCorrect":false}]},{"Id":"7bada3a4-47aa-410c-b474-90307d577184","SourceQuestionId":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"677b0cf8-50a1-4f97-933c-33df81d5097c","SourceQuestionId":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"c9e67992-3885-43e2-b862-a3c1edffc408","Text":"POST","IsCorrect":false},{"Id":"315f07c5-3983-4e93-836f-92621060be80","Text":"PUT","IsCorrect":true},{"Id":"f7a60073-dfc6-48ea-97d3-2a326f35f068","Text":"DELETE","IsCorrect":true},{"Id":"f1f296d8-6b00-4e9f-ac8b-c84f11729670","Text":"GET","IsCorrect":true}]},{"Id":"4cb34cbf-cd58-4007-96d5-b1ca1153bdd1","SourceQuestionId":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]},"Options":[]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"69ec890a-1c1c-4fb1-bc4a-49945828d562","SourceQuestionId":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]},"Options":[]}]}]}', '2026-11-30T16:26:00.0000000+00:00'),
('9bd05aae-96ff-4f8f-a800-f7c807ccf725', 1, 4, 1, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', N'{"Sections":[{"Title":"Part A: Objective questions","Questions":[{"Id":"afdb8bad-395c-4e46-b507-5febee5ce6a3","SourceQuestionId":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"a81f2f69-502a-4beb-81df-5dbbd4cba135","Text":"Polymorphism","IsCorrect":false},{"Id":"43f5c40b-5272-46c8-9739-3f95fbadb743","Text":"Inheritance","IsCorrect":false},{"Id":"b40e4505-1f31-4ad9-a15c-8965132b6418","Text":"Composition","IsCorrect":false},{"Id":"8a0c1e7e-8b20-45fa-a448-8d8d5cfb2fe1","Text":"Encapsulation","IsCorrect":true}]},{"Id":"7ed101f2-d322-44c5-8ccd-23f478453023","SourceQuestionId":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"cf520695-968a-41c2-8d02-373f0b475a94","SourceQuestionId":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"22396d9a-12b2-4cb4-ab83-01fba9f0c0e3","SourceQuestionId":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"48533d94-f8cb-4922-a70f-f961a0af5322","Text":"It runs on a separate thread","IsCorrect":false},{"Id":"ecf141e0-6e4a-4e1c-ab05-b54223581975","Text":"It is compiled only once","IsCorrect":false},{"Id":"27ae3d6e-f6b3-4d2a-8e11-79cee861aebe","Text":"A derived class can override it","IsCorrect":true},{"Id":"a716724a-5d00-4e8c-bda7-53676b4d7d51","Text":"It cannot be called from outside the class","IsCorrect":false}]},{"Id":"215a0ace-47f8-4804-b647-9ab21fa3af41","SourceQuestionId":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"1b824517-519f-4dee-ab3e-dd1b20d3e0c0","SourceQuestionId":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[]},{"Id":"0c82d2b0-74f4-49e7-8a4d-5ffbc0d126e7","SourceQuestionId":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]},"Options":[{"Id":"51436fc2-f720-4f36-8d56-9787cfd3b013","Text":"int","IsCorrect":true},{"Id":"c9697030-0cd9-465d-9c36-6f2a327500d5","Text":"struct","IsCorrect":true},{"Id":"f7226ee5-a40c-4330-bee9-a8ae4b97ba3a","Text":"A class instance","IsCorrect":false},{"Id":"7a157c26-4318-438e-815c-c86ae94a343e","Text":"string","IsCorrect":false}]}]},{"Title":"Part B: Written answer","Questions":[{"Id":"815e0369-c071-405b-a031-6ab2e18b4916","SourceQuestionId":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]},"Options":[]}]}]}', '2026-11-28T07:01:00.0000000+00:00');
GO
-- Exams (3 rows)
SET IDENTITY_INSERT [dbo].[Exams] ON;
INSERT INTO [dbo].[Exams] ([Id], [ExamSessionId], [CourseId], [Title], [PublishedAt], [PublishedContentJson], [Version]) VALUES
(1, 4, 1, N'Quiz 2', '2026-11-25T07:00:00.0000000+00:00', N'{"Sections":[{"Title":"Part A: Objective questions","FixedQuestions":[{"Id":1,"Content":{"CourseId":1,"Text":"Which principle keeps an object\u0027s internal state private and exposes it only through methods?","Type":0,"Topic":"Encapsulation","Difficulty":0,"Marks":2.00,"Options":[{"Text":"Encapsulation","IsCorrect":true},{"Text":"Inheritance","IsCorrect":false},{"Text":"Polymorphism","IsCorrect":false},{"Text":"Composition","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":2,"Content":{"CourseId":1,"Text":"What does marking a method virtual allow in C#?","Type":0,"Topic":"Inheritance","Difficulty":1,"Marks":2.00,"Options":[{"Text":"A derived class can override it","IsCorrect":true},{"Text":"It runs on a separate thread","IsCorrect":false},{"Text":"It cannot be called from outside the class","IsCorrect":false},{"Text":"It is compiled only once","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":3,"Content":{"CourseId":1,"Text":"A C# class can inherit from more than one base class.","Type":2,"Topic":"Inheritance","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":false,"MarkingGuidance":null,"Rubric":[]}},{"Id":4,"Content":{"CourseId":1,"Text":"Which of these are value types in C#?","Type":1,"Topic":"Types","Difficulty":1,"Marks":3.00,"Options":[{"Text":"int","IsCorrect":true},{"Text":"struct","IsCorrect":true},{"Text":"string","IsCorrect":false},{"Text":"A class instance","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":5,"Content":{"CourseId":1,"Text":"How many bytes does a C# int occupy?","Type":4,"Topic":"Types","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":4.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":6,"Content":{"CourseId":1,"Text":"The keyword used to call a base class constructor in C# is ____.","Type":3,"Topic":"Inheritance","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["base"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":7,"Content":{"CourseId":1,"Text":"Name the design pattern that ensures a class has only one instance.","Type":5,"Topic":"Design patterns","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Singleton"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}}],"Pools":[]},{"Title":"Part B: Written answer","FixedQuestions":[{"Id":10,"Content":{"CourseId":1,"Text":"Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.","Type":6,"Topic":"Interfaces","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Full marks need correct definitions, at least two real differences and one fitting example for each choice.","Rubric":[{"Description":"Correct definitions of both","Marks":4.00},{"Description":"Differences explained","Marks":3.00},{"Description":"A fitting example for each","Marks":3.00}]}}],"Pools":[]}]}', '39768521-1300-4b4d-ac5b-a0a2343fcf96'),
(2, 3, 1, N'Final exam', NULL, NULL, '6de0fce9-0dea-4609-a3b4-43e85d1c5fd4'),
(3, 6, 2, N'Practice test', '2026-11-28T16:25:00.0000000+00:00', N'{"Sections":[{"Title":"Part A: Objective questions","FixedQuestions":[{"Id":17,"Content":{"CourseId":2,"Text":"Which HTTP status code means the requested resource was not found?","Type":0,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[{"Text":"404","IsCorrect":true},{"Text":"200","IsCorrect":false},{"Text":"301","IsCorrect":false},{"Text":"500","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":18,"Content":{"CourseId":2,"Text":"HTTP is a stateless protocol.","Type":2,"Topic":"HTTP","Difficulty":0,"Marks":1.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":true,"MarkingGuidance":null,"Rubric":[]}},{"Id":19,"Content":{"CourseId":2,"Text":"Which HTTP methods should be idempotent?","Type":1,"Topic":"HTTP","Difficulty":1,"Marks":3.00,"Options":[{"Text":"GET","IsCorrect":true},{"Text":"PUT","IsCorrect":true},{"Text":"DELETE","IsCorrect":true},{"Text":"POST","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":20,"Content":{"CourseId":2,"Text":"What is the default port for HTTPS?","Type":4,"Topic":"HTTP","Difficulty":1,"Marks":2.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":443.000000,"NumericTolerance":0.000000,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":21,"Content":{"CourseId":2,"Text":"The CSS property that sets the space between an element\u0027s content and its border is ____.","Type":3,"Topic":"CSS","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["padding"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":22,"Content":{"CourseId":2,"Text":"What does CORS stand for?","Type":5,"Topic":"Security","Difficulty":0,"Marks":2.00,"Options":[],"AcceptedAnswers":["Cross-Origin Resource Sharing","Cross Origin Resource Sharing"],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}},{"Id":23,"Content":{"CourseId":2,"Text":"Which HTML element best marks up a site\u0027s main navigation?","Type":0,"Topic":"HTML","Difficulty":0,"Marks":1.00,"Options":[{"Text":"nav","IsCorrect":true},{"Text":"div","IsCorrect":false},{"Text":"section","IsCorrect":false},{"Text":"menu","IsCorrect":false}],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":null,"Rubric":[]}}],"Pools":[]},{"Title":"Part B: Written answer","FixedQuestions":[{"Id":24,"Content":{"CourseId":2,"Text":"Describe how you would protect a login form against cross-site request forgery.","Type":6,"Topic":"Security","Difficulty":2,"Marks":10.00,"Options":[],"AcceptedAnswers":[],"NumericAnswer":null,"NumericTolerance":null,"TrueFalseAnswer":null,"MarkingGuidance":"Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.","Rubric":[{"Description":"Explains the attack","Marks":3.00},{"Description":"Token based defence","Marks":4.00},{"Description":"Cookie settings","Marks":3.00}]}}],"Pools":[]}]}', 'd4baf95e-b22b-41b8-bb0e-f5998a78579c');
SET IDENTITY_INSERT [dbo].[Exams] OFF;
GO
-- ExamSection (5 rows)
SET IDENTITY_INSERT [dbo].[ExamSection] ON;
INSERT INTO [dbo].[ExamSection] ([Id], [ExamId], [Title], [DisplayOrder]) VALUES
(1, 1, N'Part A: Objective questions', 0),
(2, 1, N'Part B: Written answer', 1),
(3, 2, N'Part A: Concepts', 0),
(4, 3, N'Part A: Objective questions', 0),
(5, 3, N'Part B: Written answer', 1);
SET IDENTITY_INSERT [dbo].[ExamSection] OFF;
GO
-- ExamSectionQuestion (20 rows)
SET IDENTITY_INSERT [dbo].[ExamSectionQuestion] ON;
INSERT INTO [dbo].[ExamSectionQuestion] ([Id], [ExamSectionId], [QuestionId]) VALUES
(2, 1, 1),
(3, 1, 2),
(4, 1, 3),
(5, 1, 4),
(6, 1, 5),
(7, 1, 6),
(8, 1, 7),
(1, 2, 10),
(9, 3, 1),
(10, 3, 2),
(11, 3, 3),
(12, 3, 4),
(14, 4, 17),
(15, 4, 18),
(16, 4, 19),
(17, 4, 20),
(18, 4, 21),
(19, 4, 22),
(20, 4, 23),
(13, 5, 24);
SET IDENTITY_INSERT [dbo].[ExamSectionQuestion] OFF;
GO
-- ExamSessions (6 rows)
SET IDENTITY_INSERT [dbo].[ExamSessions] ON;
INSERT INTO [dbo].[ExamSessions] ([Id], [CourseId], [Title], [StartsAt], [DurationMinutes], [EndsAt], [RoomId]) VALUES
(1, 1, N'Midterm exam', '2026-11-16T07:00:00.0000000+00:00', 120, '2026-11-16T09:00:00.0000000+00:00', 1),
(2, 2, N'Practical quiz', '2026-11-27T07:00:00.0000000+00:00', 60, '2026-11-27T08:00:00.0000000+00:00', 2),
(3, 1, N'Final exam', '2026-12-10T07:00:00.0000000+00:00', 180, '2026-12-10T10:00:00.0000000+00:00', 1),
(4, 1, N'Quiz 2', '2026-11-28T07:00:00.0000000+00:00', 60, '2026-11-28T08:00:00.0000000+00:00', 2),
(5, 2, N'Final exam', '2026-12-12T07:00:00.0000000+00:00', 120, '2026-12-12T09:00:00.0000000+00:00', 2),
(6, 2, N'Practice test', '2026-11-30T16:25:00.0000000+00:00', 120, '2026-11-30T18:25:00.0000000+00:00', 2);
SET IDENTITY_INSERT [dbo].[ExamSessions] OFF;
GO
-- Faculties (1 rows)
SET IDENTITY_INSERT [dbo].[Faculties] ON;
INSERT INTO [dbo].[Faculties] ([Id], [Name]) VALUES
(1, N'Faculty of Information Technology');
SET IDENTITY_INSERT [dbo].[Faculties] OFF;
GO
-- GradingSubmissions (23 rows)
INSERT INTO [dbo].[GradingSubmissions] ([Id], [ExamSessionId], [CourseId], [StudentId], [AnswersJson], [SubmittedAt], [RecordedAt], [Version]) VALUES
('1077e1e1-32e2-47c1-91dc-00ca53314ee5', 4, 1, N'f39a6692-e419-458a-b8cd-cfd841580739', N'[{"QuestionId":"d1dae058-bfe5-4bb9-8ed1-de604e3531c7","OptionIds":[],"Text":"Singleton"},{"QuestionId":"3be8445f-898e-4fcb-8e57-dbeb37a7d59b","OptionIds":["cb17af39-164a-4636-aeff-de7305ed8945"],"Text":null},{"QuestionId":"484cb34a-4c70-4a44-bfcf-fe1051434f4d","OptionIds":["c8748dfc-0d17-463d-b938-b40e4074a4ca","ef71b583-f6d5-4218-a3e6-ff5b1ff1e740","0ba80dac-7e26-4dee-b251-5360731327bb"],"Text":null},{"QuestionId":"fd8b513f-3222-46f9-8369-1da874c7111a","OptionIds":[],"Text":"True"},{"QuestionId":"18bc7fd3-c4c3-4ac4-854c-0c9398a128cf","OptionIds":[],"Text":"6.000000"},{"QuestionId":"2f475d9e-f597-430e-82fd-0b16e4e71c08","OptionIds":["5059a4d0-23be-4885-b345-5d286da1679f"],"Text":null},{"QuestionId":"00a9d962-e7b0-41b0-ada5-57703d892972","OptionIds":[],"Text":"not sure"},{"QuestionId":"dd2abe63-451c-4c80-9554-ff88f48776bc","OptionIds":[],"Text":"I think interfaces are like abstract classes without code. Use interfaces most of the time."}]', '2026-11-28T07:47:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', '018d1d83-d0ab-4863-83fd-14d15fb83b66'),
('c2cd228e-34a4-457f-81ce-192466187591', 4, 1, N'37af797c-202f-4244-883c-a8d66f4e5207', N'[{"QuestionId":"ccb5742b-5135-45da-b778-906629cd7bcc","OptionIds":[],"Text":"not sure"},{"QuestionId":"b2daf0dd-f1bb-4fc8-8db8-c1e30866b0bc","OptionIds":["e7f8d044-0787-4552-9983-07a829f37a2f"],"Text":null},{"QuestionId":"1dd3c0df-eda2-454d-9495-d946ea6890ca","OptionIds":[],"Text":"Singleton"},{"QuestionId":"5dc3c438-daa0-4e8b-99aa-2b022bfc9fbd","OptionIds":["6acdc38f-1fdb-4636-9a98-2f5790df22d3"],"Text":null},{"QuestionId":"8dd2fa53-8541-419a-8876-04c52720e0c6","OptionIds":[],"Text":"False"},{"QuestionId":"e52a8cd7-e2af-45fe-913e-2ef1508613c1","OptionIds":["0f2c120b-01cc-4428-8cff-a0a04768e6b7","5b06568d-7ace-49e9-9f53-756f3f33215d"],"Text":null},{"QuestionId":"1ee5c703-04b2-4192-b274-69734d8cb461","OptionIds":[],"Text":"4.000000"},{"QuestionId":"cffeead5-c38f-4122-844a-00250c9ce7f1","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:44:00.0000000+00:00', NULL, '9ff19064-c812-42e2-b798-5b6ac7f53c2f'),
('0654c409-f653-4db1-9ffa-19740e975220', 4, 1, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', N'[{"QuestionId":"2550ce4f-bc79-45f8-9cd1-317de4e0dcb2","OptionIds":[],"Text":"True"},{"QuestionId":"3fd1c428-70d7-4fa6-9699-9ca9bf549b4a","OptionIds":["d2de2213-bade-44d6-82f5-6ce5a71c8c26"],"Text":null},{"QuestionId":"5df85502-611c-4472-a35f-2262f51ab958","OptionIds":[],"Text":"base"},{"QuestionId":"c101bb66-e9a3-4afd-abb4-3a46b4d5f8fc","OptionIds":[],"Text":"6.000000"},{"QuestionId":"6e0594e2-b0a1-4661-80cd-421ed8033e2c","OptionIds":[],"Text":"not sure"},{"QuestionId":"0c5bd40e-41e6-4ef8-978c-27eccd23b3ff","OptionIds":["2eaa6a79-9992-4f12-9681-b90ba3c9c5d0"],"Text":null},{"QuestionId":"70d5d4a7-8031-4cd8-9d53-e7c2eefc941f","OptionIds":["d6efee47-3968-4447-a9e5-84cd7ec81705"],"Text":null},{"QuestionId":"83ea171b-53c1-4565-af2c-2d45989cf2e4","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:43:00.0000000+00:00', NULL, '3fe80a86-14da-41c4-adf2-0825885350e6'),
('c9b411f5-9030-4ab5-aa16-2d41e224d6dd', 6, 2, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'[{"QuestionId":"e70db107-ec59-4fe7-a1cb-ae6c118e01fa","OptionIds":["751738b8-19c5-4808-85ee-d23a9ee62a57"],"Text":null},{"QuestionId":"cccc48f3-6fb3-41c2-9797-1af964d55973","OptionIds":["f3d68d36-970c-4ee5-a480-8545b0301e6d"],"Text":null},{"QuestionId":"e9655d4d-9ba8-4b64-b3ba-f017c77f4d15","OptionIds":["64d5d88c-1182-42ee-8d7b-b23291fc48b3","159fa031-230e-44aa-a114-48550ce475ac","7e271c07-8524-4c64-90e5-9984d7c52ef9"],"Text":null},{"QuestionId":"84a9f396-b238-4cb6-b6a3-fed21aa2d939","OptionIds":[],"Text":"not sure"},{"QuestionId":"66f7d5da-205f-4a6c-94b0-afb833cd4e0d","OptionIds":[],"Text":"False"},{"QuestionId":"aee5ffa3-aef8-4ffb-aaae-c2084f33b03a","OptionIds":[],"Text":"Cross-Origin Resource Sharing"},{"QuestionId":"6932dd0a-28b2-49a5-a03e-9335a4aa0292","OptionIds":[],"Text":"445.000000"},{"QuestionId":"63a49da4-2571-4c3a-a999-0c4447e0798f","OptionIds":[],"Text":"Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class."}]', '2026-11-30T16:39:45.8513128+00:00', NULL, 'ce59c8ab-dbef-4b4d-a70c-f454d2ebff2a'),
('45a71a0c-d35b-4e3f-b287-2d9f025297aa', 4, 1, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', N'[{"QuestionId":"78f5df64-5a54-4f7b-b502-ab722cf4dc99","OptionIds":["08cb3997-f892-4222-9642-5c06bf55a75d"],"Text":null},{"QuestionId":"02c0dc66-983c-45cc-93f5-740172f13f28","OptionIds":[],"Text":"4.000000"},{"QuestionId":"7f705bad-5fcd-48c5-b57d-3012d67d0b73","OptionIds":["4264c4e6-1fcf-473e-bc5b-b315589e9c8b","1edff897-624b-4a0a-aabf-d3c381fa9a29"],"Text":null},{"QuestionId":"a5b2c375-6215-4529-9959-d0f4208dc861","OptionIds":[],"Text":"base"},{"QuestionId":"98725464-97be-48a6-b341-82254cb798b1","OptionIds":[],"Text":"False"},{"QuestionId":"1fd2a602-db2d-4dd8-9ecb-cb436439efc9","OptionIds":[],"Text":"not sure"},{"QuestionId":"c980abd0-38b6-4913-8835-769f7de9cf26","OptionIds":["4873ec50-5d19-4675-91c8-f312176b39d6"],"Text":null},{"QuestionId":"de6e6755-0cb7-4d68-9976-9b2d4fdf2395","OptionIds":[],"Text":"Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class."}]', '2026-11-28T07:38:00.0000000+00:00', NULL, 'c9ab26da-b51c-43f5-8f80-639e1c0cb592'),
('d06d0a80-e832-47ed-add9-39a78f6eb24b', 6, 2, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', N'[{"QuestionId":"f7d13615-5ca6-4e53-b510-b845516383d6","OptionIds":[],"Text":"443.000000"},{"QuestionId":"9f56f971-976c-4e01-89c7-0ee58046f467","OptionIds":["3a7c1b00-b0a8-4fcb-bffe-1a50ea794bbd"],"Text":null},{"QuestionId":"c829824f-55d5-4fe8-b702-f0a560ccc8d3","OptionIds":[],"Text":"True"},{"QuestionId":"3cbac584-443b-4ddb-9802-fcf9a8013951","OptionIds":[],"Text":"padding"},{"QuestionId":"509c39c2-7e6f-4a70-9143-e1c2d5a817ef","OptionIds":["1732ebf1-d6a3-42f4-91e9-377620d0c2da","81446c87-3fcc-4824-ba4d-ed07b0999bef","6172dbac-5b14-4e01-94ea-9157faf65b92"],"Text":null},{"QuestionId":"509dacb7-09d4-4bd6-8d55-da721cd20c78","OptionIds":["fe84bc30-c8e7-480f-b16b-46bc24c9afa1"],"Text":null},{"QuestionId":"5ed0f04f-b372-4357-8408-c2574b7337c4","OptionIds":[],"Text":"Cross-Origin Resource Sharing"},{"QuestionId":"6639cbc7-726f-47fa-b098-45d529052ed4","OptionIds":[],"Text":"Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class."}]', '2026-11-30T16:38:45.8513128+00:00', NULL, 'ac864084-b8d7-4c80-8999-1cfaedbb0d61'),
('63db76c2-1ac7-4771-8752-4cc09bdb19ab', 4, 1, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', N'[{"QuestionId":"1fba9a69-d23a-49b8-b72f-206f13c6035b","OptionIds":["7dc78993-965d-4a0d-bfad-6e334c93c198"],"Text":null},{"QuestionId":"e6d3aa31-a1c5-4629-86ff-90621ad1cdf8","OptionIds":[],"Text":"base"},{"QuestionId":"dc598643-0221-4f8a-96e8-0eb4b6a39808","OptionIds":[],"Text":"True"},{"QuestionId":"fd76c1b0-9a8b-46cf-b1e5-46119b921c92","OptionIds":["54695bc9-bee3-439b-a3d3-9d6c6a1ef5c6","3f6a6409-b988-4d16-82d5-04ba97bfb330"],"Text":null},{"QuestionId":"36f8b300-de4b-46b9-89f4-3cd30a011903","OptionIds":[],"Text":"4.000000"},{"QuestionId":"e7afbd14-33f2-40f9-bf0b-f2803e205313","OptionIds":[],"Text":"not sure"},{"QuestionId":"ffeb87af-0522-4713-81ad-03fe9e4b1f1b","OptionIds":["7257e3c4-d97b-45c7-a881-6d388c61a342"],"Text":null},{"QuestionId":"4f2e2143-8b74-455a-8373-1b7ddc459c83","OptionIds":[],"Text":"Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation."}]', '2026-11-28T07:49:00.0000000+00:00', NULL, '42046b37-e3f4-4186-917e-eeccb1740c5d'),
('545e5748-bf3b-4a66-982a-5109a5a4650d', 4, 1, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', N'[{"QuestionId":"374dc78d-7ea9-4f73-a275-7fa19a63ce05","OptionIds":[],"Text":"not sure"},{"QuestionId":"6fd5a6a5-8c88-47e7-99ce-a9442c0ae6c7","OptionIds":[],"Text":"False"},{"QuestionId":"4db2e145-c9fb-4856-aea8-f4dc65c3196f","OptionIds":[],"Text":"6.000000"},{"QuestionId":"9e1b15b8-94d7-43e1-b7aa-abf1bb4badf9","OptionIds":["dad9cc1c-fa5b-4a8e-990a-8a80e9b2a731"],"Text":null},{"QuestionId":"624c5305-b8ae-4de4-827a-b5aad172b638","OptionIds":[],"Text":"base"},{"QuestionId":"9b039cb8-56c5-42db-9fce-00220478b2f0","OptionIds":["88c9ba0e-3498-4cca-8de2-6c1213f5e55f"],"Text":null},{"QuestionId":"76c1f217-047d-4f16-beba-f82b7a21d5c7","OptionIds":["5ad379b3-006a-49af-a913-cff97322ecec","f49a872f-0659-4e72-aaf0-97b73ab51ad9"],"Text":null},{"QuestionId":"a23d3035-b34c-478f-840f-d36d213c6f79","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:56:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', 'b0ebe510-d2d5-4250-b941-e807b44513e6'),
('1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 4, 1, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', N'[{"QuestionId":"f11c1dd8-6fac-4004-824e-72b6b9e76194","OptionIds":[],"Text":"False"},{"QuestionId":"ede77e06-b355-4ffe-b79e-398832c128ce","OptionIds":[],"Text":"not sure"},{"QuestionId":"caf2cbc8-a0c8-4c64-8225-a73de1499402","OptionIds":["ea9b3505-2b0d-469f-a79e-c3ce6cddf6f1"],"Text":null},{"QuestionId":"d1de18ba-0583-4399-a0dc-4e92cb44d1ac","OptionIds":["35cc5461-db39-4a03-9761-433ce9005b09"],"Text":null},{"QuestionId":"bf40bf9f-8209-475c-b52d-8f5310b6c16f","OptionIds":[],"Text":"4.000000"},{"QuestionId":"c0b2a488-8c2f-434b-88a1-939c0f4e4e0e","OptionIds":[],"Text":"not sure"},{"QuestionId":"aaa7a6e2-5f1a-47fa-b2f0-a0c7eb5d94e3","OptionIds":["e8539fff-d61f-4d5c-a2de-a7b2eec26f9d","92938fec-d673-4fd2-a650-a02a50c01ca4"],"Text":null},{"QuestionId":"8bdf6618-50d9-41e2-8b09-48287d136015","OptionIds":[],"Text":"I think interfaces are like abstract classes without code. Use interfaces most of the time."}]', '2026-11-28T07:38:00.0000000+00:00', NULL, 'c333526a-65ba-46be-8fb1-44595be22df5'),
('b9a15d95-a6cd-4c65-af23-6d383a923c9e', 4, 1, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', N'[{"QuestionId":"24467bf2-f11f-467a-8e5c-64e837f61bd2","OptionIds":[],"Text":"not sure"},{"QuestionId":"9f341686-9d70-4bb4-8b84-c1b2b6a2e887","OptionIds":["97a8d4e0-a77c-4105-9248-37ee36494916"],"Text":null},{"QuestionId":"589cb3cb-a4ad-4eac-9696-9f162bea5789","OptionIds":[],"Text":"False"},{"QuestionId":"51bdaf3a-96b1-418c-b367-a85daee63221","OptionIds":[],"Text":"Singleton"},{"QuestionId":"49275176-6d2d-4476-b980-ac8587beb582","OptionIds":[],"Text":"6.000000"},{"QuestionId":"b04146f4-513a-4263-8f3f-3c129ce4d9d8","OptionIds":["597f205b-e592-48b1-a47e-233f6a0f72bb"],"Text":null},{"QuestionId":"15093c7c-c6f4-4b2d-b499-ed90259265a9","OptionIds":["623d13b1-ee64-4209-814a-6bb15ab488e6","dedf6070-b6c3-4561-b1c8-4c69319a8702"],"Text":null},{"QuestionId":"50ab693f-2feb-4e97-841c-60225fa6d238","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:37:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', '2fc993e3-5582-435e-990c-fe1f59cd76b4'),
('4b16946a-8980-4dac-8475-81fd8a952b70', 4, 1, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', N'[{"QuestionId":"95450035-8775-4d30-adf0-adc47e583d7f","OptionIds":[],"Text":"Singleton"},{"QuestionId":"7d96fb31-7a61-4404-8916-596edc05b960","OptionIds":["7b42cb51-1ec3-490b-bd63-ea36c8c071c6"],"Text":null},{"QuestionId":"aebc65a0-0238-499c-950d-b7a7be68d032","OptionIds":["16c76881-733e-499d-9466-66fe62f2d39c"],"Text":null},{"QuestionId":"1c51ef24-6a7e-42e3-9294-bccdadb4133f","OptionIds":[],"Text":"base"},{"QuestionId":"fc57f659-4735-46a5-b4b2-d12ffef31a10","OptionIds":[],"Text":"False"},{"QuestionId":"0cc903ba-34b9-49c2-8730-68480360a032","OptionIds":["4919c956-22ff-491f-988b-51a0ba812d4f"],"Text":null},{"QuestionId":"4e496878-3ec8-4a2b-8221-221bf83032af","OptionIds":[],"Text":"6.000000"},{"QuestionId":"fca2762c-5d88-4ac4-a87a-b5c33880829a","OptionIds":[],"Text":"Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class."}]', '2026-11-28T07:46:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', '9e753c8c-232f-4776-8cdb-f5ad1a771f31'),
('3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', 4, 1, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', N'[{"QuestionId":"9078d04e-8299-4000-99a6-131c37cd4cf1","OptionIds":[],"Text":"4.000000"},{"QuestionId":"c8772cb1-e0de-41f0-8c2e-6cc2302ca288","OptionIds":[],"Text":"base"},{"QuestionId":"6f789556-efde-4868-acf2-8ac09682d09a","OptionIds":["d5ecfd5a-df0a-40ed-b511-b896d86bc6c4","0e75e6d7-e638-4ff4-b923-fa292a82782f"],"Text":null},{"QuestionId":"9242f009-166a-42a6-bf1d-cc5950961d76","OptionIds":["fee27e3a-4f16-4900-927b-fd05b951dadf"],"Text":null},{"QuestionId":"5115dc44-2f28-4616-a4d8-33084be2ce9f","OptionIds":[],"Text":"True"},{"QuestionId":"d71c5133-b4b0-422a-b6a7-fd4f5f9fe8a0","OptionIds":[],"Text":"Singleton"},{"QuestionId":"636c9b43-b241-4c35-959a-9518bb164efb","OptionIds":["0fb3fef9-1ce5-43bb-a2ce-3f3ff24ba12c"],"Text":null},{"QuestionId":"3a6d6982-a075-4774-8601-cd6b70fc3719","OptionIds":[],"Text":"Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation."}]', '2026-11-28T07:37:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', '7bd23980-c0f4-4836-a4d1-9a55d542590a'),
('29ec3a07-9964-468d-822b-8b26555ce01b', 4, 1, N'171b46a5-df3b-4974-b741-a821d56e0e65', N'[{"QuestionId":"2a031d2a-9132-4db6-a5df-2fb88781bcc5","OptionIds":["dc5905de-2d8f-4fed-9d54-66be449d1e64"],"Text":null},{"QuestionId":"aa6f9832-0f25-4e20-81c5-7f98068c9582","OptionIds":[],"Text":"base"},{"QuestionId":"fe1d5fed-65f3-4734-88d6-72a2bd2bf5cb","OptionIds":["21a7536f-9ab1-42b7-8a32-ef1a277bebd5"],"Text":null},{"QuestionId":"5a228dd6-0949-4afb-a18f-ccc92cdc2f6f","OptionIds":["a56b8bac-37f1-445b-b44e-227539a6468e","8771ca43-8ea0-4ff7-93aa-70eea26868c0"],"Text":null},{"QuestionId":"5d0de82c-0c9c-49cd-8129-63658c44e244","OptionIds":[],"Text":"4.000000"},{"QuestionId":"6c4f996e-f2cc-4d23-9bdc-769d766c9dc2","OptionIds":[],"Text":"Singleton"},{"QuestionId":"ac7a2be9-5af2-407a-b380-26fc2d2e84b4","OptionIds":[],"Text":"False"},{"QuestionId":"899aa2aa-8607-4063-aaac-620f6fc6700b","OptionIds":[],"Text":"Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation."}]', '2026-11-28T07:45:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', 'e1ffc3d7-fabb-41b8-ba9d-362b1e632fff'),
('065018fd-aeac-4cb2-bc39-8c6bd0477f8e', 6, 2, N'2f9efe17-ed2e-40d3-a442-fc221655a291', N'[{"QuestionId":"ca2d9cda-cf1b-4430-b3f0-32e3af296bc8","OptionIds":[],"Text":"padding"},{"QuestionId":"e620c30f-902b-41f5-bc6f-1f4d7e9f77a3","OptionIds":[],"Text":"not sure"},{"QuestionId":"8a19f7f8-bd44-41ea-9d69-07dd2bdf0ea3","OptionIds":[],"Text":"445.000000"},{"QuestionId":"7d1ad8d0-f87e-400d-b445-a9d8122653f0","OptionIds":["8d1f021a-217f-4e04-a31d-89e969509258"],"Text":null},{"QuestionId":"f29f08d7-6369-41c7-a096-ad2ce6b876de","OptionIds":[],"Text":"True"},{"QuestionId":"4ce19f60-86e1-4287-9d35-1789301ec015","OptionIds":["30a3355a-4c0c-4d5b-b5f7-0db1cd9a9be5","61bbbb2d-dc3f-4a1a-9a83-73391b2bd479"],"Text":null},{"QuestionId":"527423e5-da59-497f-9f23-476555012df5","OptionIds":["5c8bd5d3-5fff-4642-8d37-ac69651f3bde"],"Text":null},{"QuestionId":"8fa01157-ec3c-42c1-8155-c0064e7b0378","OptionIds":[],"Text":"I think interfaces are like abstract classes without code. Use interfaces most of the time."}]', '2026-11-30T16:39:45.8513128+00:00', NULL, '93d7bb91-cab3-4914-aaea-77ec4da4ab7e'),
('b7dc1e10-b5a4-4efc-938f-ad9952d08609', 4, 1, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', N'[{"QuestionId":"56058119-e23f-4a26-874b-cc8594a5fc63","OptionIds":["47287aa5-0e82-48f0-a7ed-bfdafa37a2d0","eab0fe71-c15d-4219-9e1e-a1416f6b5aac"],"Text":null},{"QuestionId":"1d520eb9-386d-40fe-a84f-f7831cfc06d2","OptionIds":["3fa87e95-987d-4d75-8cc3-ba44c84a39ca"],"Text":null},{"QuestionId":"9fbb6ad6-86a1-4d58-bed2-d301e786033d","OptionIds":[],"Text":"4.000000"},{"QuestionId":"c1978057-d177-4fbd-9a75-f0e3be43a755","OptionIds":[],"Text":"True"},{"QuestionId":"02af5a27-b9cd-4e2d-ad99-10460428f965","OptionIds":[],"Text":"base"},{"QuestionId":"93af177e-4d01-4b6b-8a97-bc3aaf180b7b","OptionIds":["851ada1d-2ce6-4a50-b429-04e479f8997b"],"Text":null},{"QuestionId":"7dfc9060-6666-43e9-8755-d43d0ba35a1d","OptionIds":[],"Text":"Singleton"},{"QuestionId":"a6d2182c-5eac-43b7-98cd-bd49297ff3f1","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:42:00.0000000+00:00', NULL, '7c7da857-659b-4f90-92ed-7053207e9bef'),
('9f5c900c-be29-4262-9f1d-b42f4eda1a8e', 4, 1, N'4630270c-696b-4874-89ee-e96f30a7b14b', N'[{"QuestionId":"396ddfc8-7900-43df-b64b-d571bb77745f","OptionIds":[],"Text":"not sure"},{"QuestionId":"a1236ecf-3716-4eba-bf2f-45f447155bb6","OptionIds":[],"Text":"False"},{"QuestionId":"9364e61a-c201-446c-bf20-9f75df8b6ffa","OptionIds":["1bbef8f5-4dac-4329-83e9-e855b9900a42"],"Text":null},{"QuestionId":"c1c2c18c-9eb5-46c2-a6d6-437f8012226b","OptionIds":["9d37f231-63b2-474e-b29f-bf74d5a12832"],"Text":null},{"QuestionId":"6076e9e8-4b0d-4bd2-a0cb-69d9aaac2e9c","OptionIds":["51e7c0df-84aa-4861-9dbf-c328a042c92d","67d67966-f346-467c-bb87-d1676646ee7f","6976e4fa-f7c1-4dc9-a27d-a6a98e972215"],"Text":null},{"QuestionId":"3886bbff-b885-4894-99c9-a6e2747aae32","OptionIds":[],"Text":"not sure"},{"QuestionId":"c0fc1edb-cab0-44de-8a4e-06dca69ee031","OptionIds":[],"Text":"6.000000"},{"QuestionId":"db765733-f735-4b52-8d7d-75c98ac5c9a6","OptionIds":[],"Text":"Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class."}]', '2026-11-28T07:35:00.0000000+00:00', NULL, 'ed737a6d-8a71-46ee-b5ad-d65f0472d6ff'),
('cfde94b4-7a05-465c-8118-b53e0255f3db', 4, 1, N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', N'[{"QuestionId":"b356fb8c-894e-4a45-b0d7-6175f9f05905","OptionIds":["21db3d0f-1389-47cc-9373-61313228dce8"],"Text":null},{"QuestionId":"1d9157c3-8228-4b26-ac61-74cb0eb95b5f","OptionIds":["75090bd5-59ed-42cd-8920-cb73bd383271","db290fc7-6309-42b0-bbc1-88572f01d201"],"Text":null},{"QuestionId":"d4c0d15c-889b-4873-b605-5d82489ea2be","OptionIds":[],"Text":"False"},{"QuestionId":"4636e74d-1199-4abc-8ca1-3cf46e9f7cac","OptionIds":[],"Text":"6.000000"},{"QuestionId":"e277841a-669d-4f92-9a7c-fa03a7331c87","OptionIds":[],"Text":"Singleton"},{"QuestionId":"71204ae6-f255-444b-b6cb-83fe2c816474","OptionIds":[],"Text":"base"},{"QuestionId":"fffa6c0f-62ef-4a6f-aaad-48346327ba20","OptionIds":["3e8c96a5-4f3c-4efc-8d30-c7a3d531c839"],"Text":null},{"QuestionId":"fcf65cd1-64ce-4493-b476-ffb1367759d8","OptionIds":[],"Text":"I think interfaces are like abstract classes without code. Use interfaces most of the time."}]', '2026-11-28T07:42:00.0000000+00:00', NULL, 'b84f106c-8300-4a6a-a5b3-47b4a426a08a'),
('5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', 4, 1, N'2f9efe17-ed2e-40d3-a442-fc221655a291', N'[{"QuestionId":"52263645-e30c-4270-80b9-284c5eb02639","OptionIds":[],"Text":"4.000000"},{"QuestionId":"18b8e35c-93fa-4868-87e1-5bfface9c35f","OptionIds":[],"Text":"False"},{"QuestionId":"fb6aea4f-c69c-4240-8a77-2776f4a850cd","OptionIds":[],"Text":"Singleton"},{"QuestionId":"8998204f-047d-45b6-9068-be33acfd0922","OptionIds":["0d313312-ac0d-4705-9b37-1924568da89a","dfa66107-df23-4bd1-8755-ba3cc88735de"],"Text":null},{"QuestionId":"fc3e3e05-b9bc-49e5-8971-486923b17191","OptionIds":["613d480e-8ed4-4594-b384-8ad0d5647a30"],"Text":null},{"QuestionId":"908f59fb-45ed-4d18-8317-0b8678fb7af2","OptionIds":[],"Text":"base"},{"QuestionId":"5fefaec6-e034-4155-839a-0237c1776c10","OptionIds":["6bbbd392-4223-4f54-91da-b4485c60350f"],"Text":null},{"QuestionId":"a5873567-de3a-4d68-bc5e-155fbc97b76d","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:47:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', 'df25e2b1-578c-4044-b986-d50580eb8838'),
('1fa2adb2-2638-47f6-8111-c895647fcb61', 4, 1, N'14cf6bb3-ff12-49d2-9bba-58112508d150', N'[{"QuestionId":"f43f090d-921d-47e2-92f9-a6273df9d49b","OptionIds":[],"Text":"not sure"},{"QuestionId":"2a6400f1-3d7e-4678-9ad2-88c5c1d34ae7","OptionIds":[],"Text":"False"},{"QuestionId":"cbc3fad9-10f1-4fac-ad4b-6c52de3860ef","OptionIds":[],"Text":"6.000000"},{"QuestionId":"41aad07b-0a64-4b63-a89b-30e7d157837c","OptionIds":["ff6d59b8-253e-484e-8ca3-9ff799c2b3dc"],"Text":null},{"QuestionId":"6008b1a6-7ae4-4cb6-ab56-069ab0bf7122","OptionIds":[],"Text":"Singleton"},{"QuestionId":"91857f75-6207-4d15-8ffd-17115ecd5aee","OptionIds":["3a21eae4-30e0-419a-b4a1-a4eb7916bb6e","1481f3b6-15f6-4632-9acc-f4e72d24430d","fd5e35be-a6e4-4cb5-a128-bc3091755c99"],"Text":null},{"QuestionId":"cac74910-740c-493a-a637-fa583f315fd0","OptionIds":["22c8d512-2137-47f5-8015-9249d19a7ca6"],"Text":null},{"QuestionId":"0c6288d3-b4bb-4a6b-93a7-c7dc794ac590","OptionIds":[],"Text":"Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation."}]', '2026-11-28T07:38:00.0000000+00:00', NULL, '14620347-5406-4654-9590-a1459be18085'),
('893471a0-ce17-455a-a69e-ca0ec020e838', 4, 1, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', N'[{"QuestionId":"656ab756-9739-409a-9638-f5342e800ee6","OptionIds":[],"Text":"False"},{"QuestionId":"3e5af771-261a-42ec-8e64-e2129c90f896","OptionIds":["28497edc-d0a8-4785-938c-579b49fe7384"],"Text":null},{"QuestionId":"7216d220-48d1-45d7-995b-d2251d8f0000","OptionIds":[],"Text":"Singleton"},{"QuestionId":"ee05ca3e-a41e-49dd-b239-b29eaa86be56","OptionIds":[],"Text":"base"},{"QuestionId":"292a9555-7f45-4f49-b2f6-d7f41c17d78e","OptionIds":[],"Text":"4.000000"},{"QuestionId":"034a2692-154c-4c34-83f1-e6b2f6aaef68","OptionIds":["d7fc86b2-c71b-4950-bcbe-cbe06807ad02","829aca6b-5256-4c71-a72c-94ca812d1436"],"Text":null},{"QuestionId":"bdcf922f-c565-44cc-a575-5ce374fe2c21","OptionIds":["bb45c6e9-a100-4bc6-9cdf-35a3ef1b137d"],"Text":null},{"QuestionId":"d8b56362-0bce-44bc-a33f-ef9101174237","OptionIds":[],"Text":"Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation."}]', '2026-11-28T07:45:00.0000000+00:00', '2026-11-29T07:00:00.0000000+00:00', 'd85ed6c4-6754-4037-80f5-193ef95bd7a4'),
('4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', 4, 1, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', N'[{"QuestionId":"25496325-0343-428a-a28c-102a91eab2a5","OptionIds":["5cb1045f-4944-407c-9dbc-137df1283e1e","1cdcb820-f59d-493a-bbc5-9a7b3f527137"],"Text":null},{"QuestionId":"1ccdb4e3-bba3-44fe-a3c4-8d7be7ac03d0","OptionIds":[],"Text":"Singleton"},{"QuestionId":"b01f634c-c484-4519-9140-ed5dd35f3289","OptionIds":[],"Text":"6.000000"},{"QuestionId":"ee5f8886-5b7f-43d6-b005-e53e62109146","OptionIds":["d8f7d175-f7aa-4133-ab01-d12e54b65d56"],"Text":null},{"QuestionId":"7aee9e61-966f-4af6-b9e2-ed67b9972b1b","OptionIds":["b46976c7-689c-4f58-9d0b-ccd346cb2f9a"],"Text":null},{"QuestionId":"fb6e9e8a-085e-4efe-9957-c1535acaca25","OptionIds":[],"Text":"True"},{"QuestionId":"1c0ccb08-dae7-4fe6-a5d1-932b6bcd0ad9","OptionIds":[],"Text":"base"},{"QuestionId":"d46ed6b2-e406-481d-947d-b51e4f46ae2b","OptionIds":[],"Text":"Both cannot be created directly. An abstract class is used when the subclasses are closely related. An interface is better for loose coupling and testing because we can swap the implementation."}]', '2026-11-28T07:48:00.0000000+00:00', NULL, '80d5c134-cca0-479f-9379-4b0f1ba2d5c7'),
('b709500b-af27-4a54-9df6-ead40e330fb7', 4, 1, N'e9983342-9d02-4610-9a1a-dd8c533b1e70', N'[{"QuestionId":"94d3bc16-d22d-4873-b4fd-50a408fe95a5","OptionIds":[],"Text":"6.000000"},{"QuestionId":"77be6a75-8a32-4fdf-8ce2-884ccb31bf08","OptionIds":["206054a2-7f83-44e9-bfff-7446b9321680"],"Text":null},{"QuestionId":"0c2bce87-4ad6-4e35-bd42-52d7f6bca1dd","OptionIds":[],"Text":"not sure"},{"QuestionId":"8a4ff54c-7213-4473-8e5b-98c5030e00b7","OptionIds":["9639b761-8803-4103-95ca-296705f6de57"],"Text":null},{"QuestionId":"240b7786-50e4-4fd7-81e7-dde1784e7368","OptionIds":[],"Text":"True"},{"QuestionId":"a0e0d64a-d939-4610-8398-2fe881867654","OptionIds":[],"Text":"not sure"},{"QuestionId":"c09d9add-741a-42de-a2b3-6071b45db31e","OptionIds":["ee9e7151-a303-468d-862e-92a3b6395873"],"Text":null},{"QuestionId":"2638108c-1329-4352-97e6-b21667aec55e","OptionIds":[],"Text":"Interfaces define a contract and a class can implement many of them. Abstract classes allow fields and constructors but a class can only inherit one. For plugins I would use an interface; for a base repository with common code an abstract class."}]', '2026-11-28T07:37:00.0000000+00:00', NULL, '974f4a71-53e6-4486-85be-2930991e334b'),
('9bd05aae-96ff-4f8f-a800-f7c807ccf725', 4, 1, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', N'[{"QuestionId":"afdb8bad-395c-4e46-b507-5febee5ce6a3","OptionIds":["8a0c1e7e-8b20-45fa-a448-8d8d5cfb2fe1"],"Text":null},{"QuestionId":"7ed101f2-d322-44c5-8ccd-23f478453023","OptionIds":[],"Text":"Singleton"},{"QuestionId":"cf520695-968a-41c2-8d02-373f0b475a94","OptionIds":[],"Text":"6.000000"},{"QuestionId":"22396d9a-12b2-4cb4-ab83-01fba9f0c0e3","OptionIds":["27ae3d6e-f6b3-4d2a-8e11-79cee861aebe"],"Text":null},{"QuestionId":"215a0ace-47f8-4804-b647-9ab21fa3af41","OptionIds":[],"Text":"False"},{"QuestionId":"1b824517-519f-4dee-ab3e-dd1b20d3e0c0","OptionIds":[],"Text":"not sure"},{"QuestionId":"0c82d2b0-74f4-49e7-8a4d-5ffbc0d126e7","OptionIds":["51436fc2-f720-4f36-8d56-9787cfd3b013","c9697030-0cd9-465d-9c36-6f2a327500d5"],"Text":null},{"QuestionId":"815e0369-c071-405b-a031-6ab2e18b4916","OptionIds":[],"Text":"An abstract class can hold state and shared code, while an interface only describes what a type can do. I would use an abstract class for a family of shapes that share an area calculation, and an interface such as IComparable when unrelated types need the same ability."}]', '2026-11-28T07:50:00.0000000+00:00', NULL, '458f5e8f-3895-4a75-a4cc-1986d009293e');
GO
-- IntegrityEvents (5 rows)
SET IDENTITY_INSERT [dbo].[IntegrityEvents] ON;
INSERT INTO [dbo].[IntegrityEvents] ([Id], [ExamSessionId], [StudentId], [AttemptId], [EventType], [Timestamp], [Details], [Reviewed], [ReviewedById], [ReviewedAt], [ReviewNotes]) VALUES
(1, 6, N'171b46a5-df3b-4974-b741-a821d56e0e65', 25, N'TabSwitched', '2026-11-30T16:36:45.8513128+00:00', N'Left the exam tab for 14 seconds.', 0, NULL, NULL, NULL),
(2, 6, N'171b46a5-df3b-4974-b741-a821d56e0e65', 25, N'TabSwitched', '2026-11-30T16:41:45.8513128+00:00', N'Left the exam tab for 6 seconds.', 0, NULL, NULL, NULL),
(3, 6, N'f39a6692-e419-458a-b8cd-cfd841580739', 28, N'TabSwitched', '2026-11-30T16:36:45.8513128+00:00', N'Left the exam tab for 14 seconds.', 0, NULL, NULL, NULL),
(4, 6, N'f39a6692-e419-458a-b8cd-cfd841580739', 28, N'TabSwitched', '2026-11-30T16:41:45.8513128+00:00', N'Left the exam tab for 6 seconds.', 0, NULL, NULL, NULL),
(5, 6, N'37af797c-202f-4244-883c-a8d66f4e5207', 30, N'CopyPasteAttempted', '2026-11-30T16:33:45.8513128+00:00', N'Tried to paste text into question 3.', 1, N'607bc14a-bebc-44c3-a726-ae946d3b6de4', '2026-11-30T16:35:45.8513128+00:00', N'Student says they pasted their own earlier sentence. No action.');
SET IDENTITY_INSERT [dbo].[IntegrityEvents] OFF;
GO
-- QuestionAcceptedAnswer (6 rows)
SET IDENTITY_INSERT [dbo].[QuestionAcceptedAnswer] ON;
INSERT INTO [dbo].[QuestionAcceptedAnswer] ([Id], [QuestionId], [Text]) VALUES
(1, 6, N'base'),
(2, 7, N'Singleton'),
(3, 15, N'override'),
(4, 21, N'padding'),
(5, 22, N'Cross-Origin Resource Sharing'),
(6, 22, N'Cross Origin Resource Sharing');
SET IDENTITY_INSERT [dbo].[QuestionAcceptedAnswer] OFF;
GO
-- QuestionGrade (184 rows)
SET IDENTITY_INSERT [dbo].[QuestionGrade] ON;
INSERT INTO [dbo].[QuestionGrade] ([Id], [GradingSubmissionId], [PaperQuestionId], [Type], [MaxScore], [Score], [Feedback], [RubricScoresJson]) VALUES
(1, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', '56058119-e23f-4a26-874b-cc8594a5fc63', 1, 3.00, 3.00, NULL, NULL),
(2, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', '1d520eb9-386d-40fe-a84f-f7831cfc06d2', 0, 2.00, 2.00, NULL, NULL),
(3, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', '9fbb6ad6-86a1-4d58-bed2-d301e786033d', 4, 2.00, 2.00, NULL, NULL),
(4, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', 'c1978057-d177-4fbd-9a75-f0e3be43a755', 2, 1.00, 0.00, NULL, NULL),
(5, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', '02af5a27-b9cd-4e2d-ad99-10460428f965', 3, 2.00, 2.00, NULL, NULL),
(6, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', '93af177e-4d01-4b6b-8a97-bc3aaf180b7b', 0, 2.00, 2.00, NULL, NULL),
(7, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', '7dfc9060-6666-43e9-8755-d43d0ba35a1d', 5, 2.00, 2.00, NULL, NULL),
(8, 'b7dc1e10-b5a4-4efc-938f-ad9952d08609', 'a6d2182c-5eac-43b7-98cd-bd49297ff3f1', 6, 10.00, NULL, NULL, NULL),
(9, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', '52263645-e30c-4270-80b9-284c5eb02639', 4, 2.00, 2.00, NULL, NULL),
(10, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', '18b8e35c-93fa-4868-87e1-5bfface9c35f', 2, 1.00, 1.00, NULL, NULL),
(11, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', 'fb6aea4f-c69c-4240-8a77-2776f4a850cd', 5, 2.00, 2.00, NULL, NULL),
(12, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', '8998204f-047d-45b6-9068-be33acfd0922', 1, 3.00, 3.00, NULL, NULL),
(13, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', 'fc3e3e05-b9bc-49e5-8971-486923b17191', 0, 2.00, 2.00, NULL, NULL),
(14, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', '908f59fb-45ed-4d18-8317-0b8678fb7af2', 3, 2.00, 2.00, NULL, NULL),
(15, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', '5fefaec6-e034-4155-839a-0237c1776c10', 0, 2.00, 2.00, NULL, NULL),
(16, '5fdfe72e-f4ad-4902-ac9d-c21a5d2e1c43', 'a5873567-de3a-4d68-bc5e-155fbc97b76d', 6, 10.00, 9.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":3},{"CriterionIndex":2,"Score":3}]'),
(17, '545e5748-bf3b-4a66-982a-5109a5a4650d', '374dc78d-7ea9-4f73-a275-7fa19a63ce05', 5, 2.00, 0.00, NULL, NULL),
(18, '545e5748-bf3b-4a66-982a-5109a5a4650d', '6fd5a6a5-8c88-47e7-99ce-a9442c0ae6c7', 2, 1.00, 1.00, NULL, NULL),
(19, '545e5748-bf3b-4a66-982a-5109a5a4650d', '4db2e145-c9fb-4856-aea8-f4dc65c3196f', 4, 2.00, 0.00, NULL, NULL),
(20, '545e5748-bf3b-4a66-982a-5109a5a4650d', '9e1b15b8-94d7-43e1-b7aa-abf1bb4badf9', 0, 2.00, 2.00, NULL, NULL),
(21, '545e5748-bf3b-4a66-982a-5109a5a4650d', '624c5305-b8ae-4de4-827a-b5aad172b638', 3, 2.00, 2.00, NULL, NULL),
(22, '545e5748-bf3b-4a66-982a-5109a5a4650d', '9b039cb8-56c5-42db-9fce-00220478b2f0', 0, 2.00, 0.00, NULL, NULL),
(23, '545e5748-bf3b-4a66-982a-5109a5a4650d', '76c1f217-047d-4f16-beba-f82b7a21d5c7', 1, 3.00, 3.00, NULL, NULL),
(24, '545e5748-bf3b-4a66-982a-5109a5a4650d', 'a23d3035-b34c-478f-840f-d36d213c6f79', 6, 10.00, 7.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":2},{"CriterionIndex":2,"Score":2}]'),
(25, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '24467bf2-f11f-467a-8e5c-64e837f61bd2', 3, 2.00, 0.00, NULL, NULL),
(26, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '9f341686-9d70-4bb4-8b84-c1b2b6a2e887', 0, 2.00, 0.00, NULL, NULL),
(27, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '589cb3cb-a4ad-4eac-9696-9f162bea5789', 2, 1.00, 1.00, NULL, NULL),
(28, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '51bdaf3a-96b1-418c-b367-a85daee63221', 5, 2.00, 2.00, NULL, NULL),
(29, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '49275176-6d2d-4476-b980-ac8587beb582', 4, 2.00, 0.00, NULL, NULL),
(30, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', 'b04146f4-513a-4263-8f3f-3c129ce4d9d8', 0, 2.00, 2.00, NULL, NULL),
(31, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '15093c7c-c6f4-4b2d-b499-ed90259265a9', 1, 3.00, 3.00, NULL, NULL),
(32, 'b9a15d95-a6cd-4c65-af23-6d383a923c9e', '50ab693f-2feb-4e97-841c-60225fa6d238', 6, 10.00, 8.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":2},{"CriterionIndex":2,"Score":3}]'),
(33, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', '9078d04e-8299-4000-99a6-131c37cd4cf1', 4, 2.00, 2.00, NULL, NULL),
(34, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', 'c8772cb1-e0de-41f0-8c2e-6cc2302ca288', 3, 2.00, 2.00, NULL, NULL),
(35, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', '6f789556-efde-4868-acf2-8ac09682d09a', 1, 3.00, 3.00, NULL, NULL),
(36, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', '9242f009-166a-42a6-bf1d-cc5950961d76', 0, 2.00, 2.00, NULL, NULL),
(37, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', '5115dc44-2f28-4616-a4d8-33084be2ce9f', 2, 1.00, 0.00, NULL, NULL),
(38, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', 'd71c5133-b4b0-422a-b6a7-fd4f5f9fe8a0', 5, 2.00, 2.00, NULL, NULL),
(39, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', '636c9b43-b241-4c35-959a-9518bb164efb', 0, 2.00, 0.00, NULL, NULL),
(40, '3f6c8c22-6e9f-4cc1-ab3c-8290e7430b11', '3a6d6982-a075-4774-8601-cd6b70fc3719', 6, 10.00, 7.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":2},{"CriterionIndex":2,"Score":2}]'),
(41, '29ec3a07-9964-468d-822b-8b26555ce01b', '2a031d2a-9132-4db6-a5df-2fb88781bcc5', 0, 2.00, 2.00, NULL, NULL),
(42, '29ec3a07-9964-468d-822b-8b26555ce01b', 'aa6f9832-0f25-4e20-81c5-7f98068c9582', 3, 2.00, 2.00, NULL, NULL),
(43, '29ec3a07-9964-468d-822b-8b26555ce01b', 'fe1d5fed-65f3-4734-88d6-72a2bd2bf5cb', 0, 2.00, 2.00, NULL, NULL),
(44, '29ec3a07-9964-468d-822b-8b26555ce01b', '5a228dd6-0949-4afb-a18f-ccc92cdc2f6f', 1, 3.00, 3.00, NULL, NULL),
(45, '29ec3a07-9964-468d-822b-8b26555ce01b', '5d0de82c-0c9c-49cd-8129-63658c44e244', 4, 2.00, 2.00, NULL, NULL),
(46, '29ec3a07-9964-468d-822b-8b26555ce01b', '6c4f996e-f2cc-4d23-9bdc-769d766c9dc2', 5, 2.00, 2.00, NULL, NULL),
(47, '29ec3a07-9964-468d-822b-8b26555ce01b', 'ac7a2be9-5af2-407a-b380-26fc2d2e84b4', 2, 1.00, 1.00, NULL, NULL),
(48, '29ec3a07-9964-468d-822b-8b26555ce01b', '899aa2aa-8607-4063-aaac-620f6fc6700b', 6, 10.00, 7.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":2},{"CriterionIndex":2,"Score":2}]'),
(49, '4b16946a-8980-4dac-8475-81fd8a952b70', '95450035-8775-4d30-adf0-adc47e583d7f', 5, 2.00, 2.00, NULL, NULL),
(50, '4b16946a-8980-4dac-8475-81fd8a952b70', '7d96fb31-7a61-4404-8916-596edc05b960', 0, 2.00, 0.00, NULL, NULL),
(51, '4b16946a-8980-4dac-8475-81fd8a952b70', 'aebc65a0-0238-499c-950d-b7a7be68d032', 1, 3.00, 0.00, NULL, NULL),
(52, '4b16946a-8980-4dac-8475-81fd8a952b70', '1c51ef24-6a7e-42e3-9294-bccdadb4133f', 3, 2.00, 2.00, NULL, NULL),
(53, '4b16946a-8980-4dac-8475-81fd8a952b70', 'fc57f659-4735-46a5-b4b2-d12ffef31a10', 2, 1.00, 1.00, NULL, NULL),
(54, '4b16946a-8980-4dac-8475-81fd8a952b70', '0cc903ba-34b9-49c2-8730-68480360a032', 0, 2.00, 2.00, NULL, NULL),
(55, '4b16946a-8980-4dac-8475-81fd8a952b70', '4e496878-3ec8-4a2b-8221-221bf83032af', 4, 2.00, 0.00, NULL, NULL),
(56, '4b16946a-8980-4dac-8475-81fd8a952b70', 'fca2762c-5d88-4ac4-a87a-b5c33880829a', 6, 10.00, 8.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":3},{"CriterionIndex":2,"Score":2}]'),
(57, '893471a0-ce17-455a-a69e-ca0ec020e838', '656ab756-9739-409a-9638-f5342e800ee6', 2, 1.00, 1.00, NULL, NULL),
(58, '893471a0-ce17-455a-a69e-ca0ec020e838', '3e5af771-261a-42ec-8e64-e2129c90f896', 0, 2.00, 0.00, NULL, NULL),
(59, '893471a0-ce17-455a-a69e-ca0ec020e838', '7216d220-48d1-45d7-995b-d2251d8f0000', 5, 2.00, 2.00, NULL, NULL),
(60, '893471a0-ce17-455a-a69e-ca0ec020e838', 'ee05ca3e-a41e-49dd-b239-b29eaa86be56', 3, 2.00, 2.00, NULL, NULL),
(61, '893471a0-ce17-455a-a69e-ca0ec020e838', '292a9555-7f45-4f49-b2f6-d7f41c17d78e', 4, 2.00, 2.00, NULL, NULL),
(62, '893471a0-ce17-455a-a69e-ca0ec020e838', '034a2692-154c-4c34-83f1-e6b2f6aaef68', 1, 3.00, 3.00, NULL, NULL),
(63, '893471a0-ce17-455a-a69e-ca0ec020e838', 'bdcf922f-c565-44cc-a575-5ce374fe2c21', 0, 2.00, 2.00, NULL, NULL),
(64, '893471a0-ce17-455a-a69e-ca0ec020e838', 'd8b56362-0bce-44bc-a33f-ef9101174237', 6, 10.00, 10.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":4},{"CriterionIndex":1,"Score":3},{"CriterionIndex":2,"Score":3}]'),
(65, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', 'd1dae058-bfe5-4bb9-8ed1-de604e3531c7', 5, 2.00, 2.00, NULL, NULL),
(66, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', '3be8445f-898e-4fcb-8e57-dbeb37a7d59b', 0, 2.00, 2.00, NULL, NULL),
(67, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', '484cb34a-4c70-4a44-bfcf-fe1051434f4d', 1, 3.00, 1.50, NULL, NULL),
(68, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', 'fd8b513f-3222-46f9-8369-1da874c7111a', 2, 1.00, 0.00, NULL, NULL),
(69, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', '18bc7fd3-c4c3-4ac4-854c-0c9398a128cf', 4, 2.00, 0.00, NULL, NULL),
(70, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', '2f475d9e-f597-430e-82fd-0b16e4e71c08', 0, 2.00, 0.00, NULL, NULL),
(71, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', '00a9d962-e7b0-41b0-ada5-57703d892972', 3, 2.00, 0.00, NULL, NULL),
(72, '1077e1e1-32e2-47c1-91dc-00ca53314ee5', 'dd2abe63-451c-4c80-9554-ff88f48776bc', 6, 10.00, 8.00, N'Clear structure. Support each point with a short code example.', N'[{"CriterionIndex":0,"Score":3},{"CriterionIndex":1,"Score":3},{"CriterionIndex":2,"Score":2}]'),
(73, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', '25496325-0343-428a-a28c-102a91eab2a5', 1, 3.00, 0.00, NULL, NULL),
(74, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', '1ccdb4e3-bba3-44fe-a3c4-8d7be7ac03d0', 5, 2.00, 2.00, NULL, NULL),
(75, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', 'b01f634c-c484-4519-9140-ed5dd35f3289', 4, 2.00, 0.00, NULL, NULL),
(76, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', 'ee5f8886-5b7f-43d6-b005-e53e62109146', 0, 2.00, 0.00, NULL, NULL),
(77, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', '7aee9e61-966f-4af6-b9e2-ed67b9972b1b', 0, 2.00, 2.00, NULL, NULL),
(78, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', 'fb6e9e8a-085e-4efe-9957-c1535acaca25', 2, 1.00, 0.00, NULL, NULL),
(79, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', '1c0ccb08-dae7-4fe6-a5d1-932b6bcd0ad9', 3, 2.00, 2.00, NULL, NULL),
(80, '4b9bb2ef-3671-4a2e-9094-cd7d96f63ade', 'd46ed6b2-e406-481d-947d-b51e4f46ae2b', 6, 10.00, NULL, NULL, NULL),
(81, 'c2cd228e-34a4-457f-81ce-192466187591', 'ccb5742b-5135-45da-b778-906629cd7bcc', 3, 2.00, 0.00, NULL, NULL),
(82, 'c2cd228e-34a4-457f-81ce-192466187591', 'b2daf0dd-f1bb-4fc8-8db8-c1e30866b0bc', 0, 2.00, 2.00, NULL, NULL),
(83, 'c2cd228e-34a4-457f-81ce-192466187591', '1dd3c0df-eda2-454d-9495-d946ea6890ca', 5, 2.00, 2.00, NULL, NULL),
(84, 'c2cd228e-34a4-457f-81ce-192466187591', '5dc3c438-daa0-4e8b-99aa-2b022bfc9fbd', 0, 2.00, 2.00, NULL, NULL),
(85, 'c2cd228e-34a4-457f-81ce-192466187591', '8dd2fa53-8541-419a-8876-04c52720e0c6', 2, 1.00, 1.00, NULL, NULL),
(86, 'c2cd228e-34a4-457f-81ce-192466187591', 'e52a8cd7-e2af-45fe-913e-2ef1508613c1', 1, 3.00, 3.00, NULL, NULL),
(87, 'c2cd228e-34a4-457f-81ce-192466187591', '1ee5c703-04b2-4192-b274-69734d8cb461', 4, 2.00, 2.00, NULL, NULL),
(88, 'c2cd228e-34a4-457f-81ce-192466187591', 'cffeead5-c38f-4122-844a-00250c9ce7f1', 6, 10.00, NULL, NULL, NULL),
(89, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', 'afdb8bad-395c-4e46-b507-5febee5ce6a3', 0, 2.00, 2.00, NULL, NULL),
(90, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', '7ed101f2-d322-44c5-8ccd-23f478453023', 5, 2.00, 2.00, NULL, NULL),
(91, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', 'cf520695-968a-41c2-8d02-373f0b475a94', 4, 2.00, 0.00, NULL, NULL),
(92, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', '22396d9a-12b2-4cb4-ab83-01fba9f0c0e3', 0, 2.00, 2.00, NULL, NULL),
(93, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', '215a0ace-47f8-4804-b647-9ab21fa3af41', 2, 1.00, 1.00, NULL, NULL),
(94, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', '1b824517-519f-4dee-ab3e-dd1b20d3e0c0', 3, 2.00, 0.00, NULL, NULL),
(95, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', '0c82d2b0-74f4-49e7-8a4d-5ffbc0d126e7', 1, 3.00, 3.00, NULL, NULL),
(96, '9bd05aae-96ff-4f8f-a800-f7c807ccf725', '815e0369-c071-405b-a031-6ab2e18b4916', 6, 10.00, NULL, NULL, NULL),
(97, '0654c409-f653-4db1-9ffa-19740e975220', '2550ce4f-bc79-45f8-9cd1-317de4e0dcb2', 2, 1.00, 0.00, NULL, NULL),
(98, '0654c409-f653-4db1-9ffa-19740e975220', '3fd1c428-70d7-4fa6-9699-9ca9bf549b4a', 0, 2.00, 2.00, NULL, NULL),
(99, '0654c409-f653-4db1-9ffa-19740e975220', '5df85502-611c-4472-a35f-2262f51ab958', 3, 2.00, 2.00, NULL, NULL),
(100, '0654c409-f653-4db1-9ffa-19740e975220', 'c101bb66-e9a3-4afd-abb4-3a46b4d5f8fc', 4, 2.00, 0.00, NULL, NULL),
(101, '0654c409-f653-4db1-9ffa-19740e975220', '6e0594e2-b0a1-4661-80cd-421ed8033e2c', 5, 2.00, 0.00, NULL, NULL),
(102, '0654c409-f653-4db1-9ffa-19740e975220', '0c5bd40e-41e6-4ef8-978c-27eccd23b3ff', 0, 2.00, 0.00, NULL, NULL),
(103, '0654c409-f653-4db1-9ffa-19740e975220', '70d5d4a7-8031-4cd8-9d53-e7c2eefc941f', 1, 3.00, 1.50, NULL, NULL),
(104, '0654c409-f653-4db1-9ffa-19740e975220', '83ea171b-53c1-4565-af2c-2d45989cf2e4', 6, 10.00, NULL, NULL, NULL),
(105, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', '78f5df64-5a54-4f7b-b502-ab722cf4dc99', 0, 2.00, 2.00, NULL, NULL),
(106, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', '02c0dc66-983c-45cc-93f5-740172f13f28', 4, 2.00, 2.00, NULL, NULL),
(107, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', '7f705bad-5fcd-48c5-b57d-3012d67d0b73', 1, 3.00, 3.00, NULL, NULL),
(108, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', 'a5b2c375-6215-4529-9959-d0f4208dc861', 3, 2.00, 2.00, NULL, NULL),
(109, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', '98725464-97be-48a6-b341-82254cb798b1', 2, 1.00, 1.00, NULL, NULL),
(110, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', '1fd2a602-db2d-4dd8-9ecb-cb436439efc9', 5, 2.00, 0.00, NULL, NULL),
(111, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', 'c980abd0-38b6-4913-8835-769f7de9cf26', 0, 2.00, 2.00, NULL, NULL),
(112, '45a71a0c-d35b-4e3f-b287-2d9f025297aa', 'de6e6755-0cb7-4d68-9976-9b2d4fdf2395', 6, 10.00, NULL, NULL, NULL),
(113, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', '1fba9a69-d23a-49b8-b72f-206f13c6035b', 0, 2.00, 0.00, NULL, NULL),
(114, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', 'e6d3aa31-a1c5-4629-86ff-90621ad1cdf8', 3, 2.00, 2.00, NULL, NULL),
(115, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', 'dc598643-0221-4f8a-96e8-0eb4b6a39808', 2, 1.00, 0.00, NULL, NULL),
(116, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', 'fd76c1b0-9a8b-46cf-b1e5-46119b921c92', 1, 3.00, 3.00, NULL, NULL),
(117, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', '36f8b300-de4b-46b9-89f4-3cd30a011903', 4, 2.00, 2.00, NULL, NULL),
(118, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', 'e7afbd14-33f2-40f9-bf0b-f2803e205313', 5, 2.00, 0.00, NULL, NULL),
(119, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', 'ffeb87af-0522-4713-81ad-03fe9e4b1f1b', 0, 2.00, 2.00, NULL, NULL),
(120, '63db76c2-1ac7-4771-8752-4cc09bdb19ab', '4f2e2143-8b74-455a-8373-1b7ddc459c83', 6, 10.00, NULL, NULL, NULL),
(121, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', '396ddfc8-7900-43df-b64b-d571bb77745f', 5, 2.00, 0.00, NULL, NULL),
(122, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', 'a1236ecf-3716-4eba-bf2f-45f447155bb6', 2, 1.00, 1.00, NULL, NULL),
(123, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', '9364e61a-c201-446c-bf20-9f75df8b6ffa', 0, 2.00, 2.00, NULL, NULL),
(124, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', 'c1c2c18c-9eb5-46c2-a6d6-437f8012226b', 0, 2.00, 0.00, NULL, NULL),
(125, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', '6076e9e8-4b0d-4bd2-a0cb-69d9aaac2e9c', 1, 3.00, 1.50, NULL, NULL),
(126, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', '3886bbff-b885-4894-99c9-a6e2747aae32', 3, 2.00, 0.00, NULL, NULL),
(127, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', 'c0fc1edb-cab0-44de-8a4e-06dca69ee031', 4, 2.00, 0.00, NULL, NULL),
(128, '9f5c900c-be29-4262-9f1d-b42f4eda1a8e', 'db765733-f735-4b52-8d7d-75c98ac5c9a6', 6, 10.00, NULL, NULL, NULL),
(129, '1fa2adb2-2638-47f6-8111-c895647fcb61', 'f43f090d-921d-47e2-92f9-a6273df9d49b', 3, 2.00, 0.00, NULL, NULL),
(130, '1fa2adb2-2638-47f6-8111-c895647fcb61', '2a6400f1-3d7e-4678-9ad2-88c5c1d34ae7', 2, 1.00, 1.00, NULL, NULL),
(131, '1fa2adb2-2638-47f6-8111-c895647fcb61', 'cbc3fad9-10f1-4fac-ad4b-6c52de3860ef', 4, 2.00, 0.00, NULL, NULL),
(132, '1fa2adb2-2638-47f6-8111-c895647fcb61', '41aad07b-0a64-4b63-a89b-30e7d157837c', 0, 2.00, 2.00, NULL, NULL),
(133, '1fa2adb2-2638-47f6-8111-c895647fcb61', '6008b1a6-7ae4-4cb6-ab56-069ab0bf7122', 5, 2.00, 2.00, NULL, NULL),
(134, '1fa2adb2-2638-47f6-8111-c895647fcb61', '91857f75-6207-4d15-8ffd-17115ecd5aee', 1, 3.00, 1.50, NULL, NULL),
(135, '1fa2adb2-2638-47f6-8111-c895647fcb61', 'cac74910-740c-493a-a637-fa583f315fd0', 0, 2.00, 2.00, NULL, NULL),
(136, '1fa2adb2-2638-47f6-8111-c895647fcb61', '0c6288d3-b4bb-4a6b-93a7-c7dc794ac590', 6, 10.00, NULL, NULL, NULL),
(137, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'f11c1dd8-6fac-4004-824e-72b6b9e76194', 2, 1.00, 1.00, NULL, NULL),
(138, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'ede77e06-b355-4ffe-b79e-398832c128ce', 5, 2.00, 0.00, NULL, NULL),
(139, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'caf2cbc8-a0c8-4c64-8225-a73de1499402', 0, 2.00, 2.00, NULL, NULL),
(140, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'd1de18ba-0583-4399-a0dc-4e92cb44d1ac', 0, 2.00, 2.00, NULL, NULL),
(141, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'bf40bf9f-8209-475c-b52d-8f5310b6c16f', 4, 2.00, 2.00, NULL, NULL),
(142, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'c0b2a488-8c2f-434b-88a1-939c0f4e4e0e', 3, 2.00, 0.00, NULL, NULL),
(143, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', 'aaa7a6e2-5f1a-47fa-b2f0-a0c7eb5d94e3', 1, 3.00, 3.00, NULL, NULL),
(144, '1cf08bfd-6de2-4692-a2f3-6a897fc8ef24', '8bdf6618-50d9-41e2-8b09-48287d136015', 6, 10.00, NULL, NULL, NULL),
(145, 'cfde94b4-7a05-465c-8118-b53e0255f3db', 'b356fb8c-894e-4a45-b0d7-6175f9f05905', 0, 2.00, 0.00, NULL, NULL),
(146, 'cfde94b4-7a05-465c-8118-b53e0255f3db', '1d9157c3-8228-4b26-ac61-74cb0eb95b5f', 1, 3.00, 3.00, NULL, NULL),
(147, 'cfde94b4-7a05-465c-8118-b53e0255f3db', 'd4c0d15c-889b-4873-b605-5d82489ea2be', 2, 1.00, 1.00, NULL, NULL),
(148, 'cfde94b4-7a05-465c-8118-b53e0255f3db', '4636e74d-1199-4abc-8ca1-3cf46e9f7cac', 4, 2.00, 0.00, NULL, NULL),
(149, 'cfde94b4-7a05-465c-8118-b53e0255f3db', 'e277841a-669d-4f92-9a7c-fa03a7331c87', 5, 2.00, 2.00, NULL, NULL),
(150, 'cfde94b4-7a05-465c-8118-b53e0255f3db', '71204ae6-f255-444b-b6cb-83fe2c816474', 3, 2.00, 2.00, NULL, NULL),
(151, 'cfde94b4-7a05-465c-8118-b53e0255f3db', 'fffa6c0f-62ef-4a6f-aaad-48346327ba20', 0, 2.00, 0.00, NULL, NULL),
(152, 'cfde94b4-7a05-465c-8118-b53e0255f3db', 'fcf65cd1-64ce-4493-b476-ffb1367759d8', 6, 10.00, NULL, NULL, NULL),
(153, 'b709500b-af27-4a54-9df6-ead40e330fb7', '94d3bc16-d22d-4873-b4fd-50a408fe95a5', 4, 2.00, 0.00, NULL, NULL),
(154, 'b709500b-af27-4a54-9df6-ead40e330fb7', '77be6a75-8a32-4fdf-8ce2-884ccb31bf08', 0, 2.00, 2.00, NULL, NULL),
(155, 'b709500b-af27-4a54-9df6-ead40e330fb7', '0c2bce87-4ad6-4e35-bd42-52d7f6bca1dd', 3, 2.00, 0.00, NULL, NULL),
(156, 'b709500b-af27-4a54-9df6-ead40e330fb7', '8a4ff54c-7213-4473-8e5b-98c5030e00b7', 1, 3.00, 0.00, NULL, NULL),
(157, 'b709500b-af27-4a54-9df6-ead40e330fb7', '240b7786-50e4-4fd7-81e7-dde1784e7368', 2, 1.00, 0.00, NULL, NULL),
(158, 'b709500b-af27-4a54-9df6-ead40e330fb7', 'a0e0d64a-d939-4610-8398-2fe881867654', 5, 2.00, 0.00, NULL, NULL),
(159, 'b709500b-af27-4a54-9df6-ead40e330fb7', 'c09d9add-741a-42de-a2b3-6071b45db31e', 0, 2.00, 2.00, NULL, NULL),
(160, 'b709500b-af27-4a54-9df6-ead40e330fb7', '2638108c-1329-4352-97e6-b21667aec55e', 6, 10.00, NULL, NULL, NULL),
(161, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', 'ca2d9cda-cf1b-4430-b3f0-32e3af296bc8', 3, 2.00, 2.00, NULL, NULL),
(162, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', 'e620c30f-902b-41f5-bc6f-1f4d7e9f77a3', 5, 2.00, 0.00, NULL, NULL),
(163, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', '8a19f7f8-bd44-41ea-9d69-07dd2bdf0ea3', 4, 2.00, 0.00, NULL, NULL),
(164, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', '7d1ad8d0-f87e-400d-b445-a9d8122653f0', 0, 1.00, 1.00, NULL, NULL),
(165, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', 'f29f08d7-6369-41c7-a096-ad2ce6b876de', 2, 1.00, 1.00, NULL, NULL),
(166, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', '4ce19f60-86e1-4287-9d35-1789301ec015', 1, 3.00, 0.00, NULL, NULL),
(167, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', '527423e5-da59-497f-9f23-476555012df5', 0, 1.00, 1.00, NULL, NULL),
(168, '065018fd-aeac-4cb2-bc39-8c6bd0477f8e', '8fa01157-ec3c-42c1-8155-c0064e7b0378', 6, 10.00, NULL, NULL, NULL),
(169, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', 'f7d13615-5ca6-4e53-b510-b845516383d6', 4, 2.00, 2.00, NULL, NULL),
(170, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', '9f56f971-976c-4e01-89c7-0ee58046f467', 0, 1.00, 1.00, NULL, NULL),
(171, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', 'c829824f-55d5-4fe8-b702-f0a560ccc8d3', 2, 1.00, 1.00, NULL, NULL),
(172, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', '3cbac584-443b-4ddb-9802-fcf9a8013951', 3, 2.00, 2.00, NULL, NULL),
(173, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', '509c39c2-7e6f-4a70-9143-e1c2d5a817ef', 1, 3.00, 3.00, NULL, NULL),
(174, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', '509dacb7-09d4-4bd6-8d55-da721cd20c78', 0, 1.00, 1.00, NULL, NULL),
(175, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', '5ed0f04f-b372-4357-8408-c2574b7337c4', 5, 2.00, 2.00, NULL, NULL),
(176, 'd06d0a80-e832-47ed-add9-39a78f6eb24b', '6639cbc7-726f-47fa-b098-45d529052ed4', 6, 10.00, NULL, NULL, NULL),
(177, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', 'e70db107-ec59-4fe7-a1cb-ae6c118e01fa', 0, 1.00, 1.00, NULL, NULL),
(178, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', 'cccc48f3-6fb3-41c2-9797-1af964d55973', 0, 1.00, 1.00, NULL, NULL),
(179, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', 'e9655d4d-9ba8-4b64-b3ba-f017c77f4d15', 1, 3.00, 3.00, NULL, NULL),
(180, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', '84a9f396-b238-4cb6-b6a3-fed21aa2d939', 3, 2.00, 0.00, NULL, NULL),
(181, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', '66f7d5da-205f-4a6c-94b0-afb833cd4e0d', 2, 1.00, 0.00, NULL, NULL),
(182, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', 'aee5ffa3-aef8-4ffb-aaae-c2084f33b03a', 5, 2.00, 2.00, NULL, NULL),
(183, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', '6932dd0a-28b2-49a5-a03e-9335a4aa0292', 4, 2.00, 0.00, NULL, NULL),
(184, 'c9b411f5-9030-4ab5-aa16-2d41e224d6dd', '63a49da4-2571-4c3a-a999-0c4447e0798f', 6, 10.00, NULL, NULL, NULL);
SET IDENTITY_INSERT [dbo].[QuestionGrade] OFF;
GO
-- QuestionOption (44 rows)
SET IDENTITY_INSERT [dbo].[QuestionOption] ON;
INSERT INTO [dbo].[QuestionOption] ([Id], [QuestionId], [Text], [DisplayOrder], [IsCorrect]) VALUES
(1, 1, N'Encapsulation', 0, 1),
(2, 1, N'Inheritance', 1, 0),
(3, 1, N'Polymorphism', 2, 0),
(4, 1, N'Composition', 3, 0),
(5, 2, N'A derived class can override it', 0, 1),
(6, 2, N'It runs on a separate thread', 1, 0),
(7, 2, N'It cannot be called from outside the class', 2, 0),
(8, 2, N'It is compiled only once', 3, 0),
(9, 4, N'int', 0, 1),
(10, 4, N'struct', 1, 1),
(11, 4, N'string', 2, 0),
(12, 4, N'A class instance', 3, 0),
(13, 8, N'Polymorphism', 0, 1),
(14, 8, N'Encapsulation', 1, 0),
(15, 8, N'Boxing', 2, 0),
(16, 8, N'Serialization', 3, 0),
(17, 11, N'Single responsibility', 0, 1),
(18, 11, N'Open closed', 1, 0),
(19, 11, N'Liskov substitution', 2, 0),
(20, 11, N'Dependency inversion', 3, 0),
(21, 14, N'sealed', 0, 1),
(22, 14, N'static', 1, 0),
(23, 14, N'readonly', 2, 0),
(24, 14, N'override', 3, 0),
(25, 16, N'private', 0, 1),
(26, 16, N'public', 1, 0),
(27, 16, N'internal', 2, 0),
(28, 16, N'protected', 3, 0),
(29, 17, N'404', 0, 1),
(30, 17, N'200', 1, 0),
(31, 17, N'301', 2, 0),
(32, 17, N'500', 3, 0),
(33, 19, N'GET', 0, 1),
(34, 19, N'PUT', 1, 1),
(35, 19, N'DELETE', 2, 1),
(36, 19, N'POST', 3, 0),
(37, 23, N'nav', 0, 1),
(38, 23, N'div', 1, 0),
(39, 23, N'section', 2, 0),
(40, 23, N'menu', 3, 0),
(41, 25, N'REST', 0, 1),
(42, 25, N'SOAP', 1, 0),
(43, 25, N'RPC', 2, 0),
(44, 25, N'GraphQL', 3, 0);
SET IDENTITY_INSERT [dbo].[QuestionOption] OFF;
GO
-- QuestionRubricCriterion (8 rows)
SET IDENTITY_INSERT [dbo].[QuestionRubricCriterion] ON;
INSERT INTO [dbo].[QuestionRubricCriterion] ([Id], [QuestionId], [Description], [Marks], [DisplayOrder]) VALUES
(1, 10, N'Correct definitions of both', 4.00, 0),
(2, 10, N'Differences explained', 3.00, 1),
(3, 10, N'A fitting example for each', 3.00, 2),
(4, 12, N'States the principle correctly', 4.00, 0),
(5, 12, N'Concrete example with an interface', 6.00, 1),
(6, 24, N'Explains the attack', 3.00, 0),
(7, 24, N'Token based defence', 4.00, 1),
(8, 24, N'Cookie settings', 3.00, 2);
SET IDENTITY_INSERT [dbo].[QuestionRubricCriterion] OFF;
GO
-- Questions (26 rows)
SET IDENTITY_INSERT [dbo].[Questions] ON;
INSERT INTO [dbo].[Questions] ([Id], [CourseId], [Text], [Type], [Topic], [Difficulty], [Marks], [CreatedById], [CreatedAt], [Status], [ReturnComment], [NumericAnswer], [NumericTolerance], [TrueFalseAnswer], [MarkingGuidance]) VALUES
(1, 1, N'Which principle keeps an object''s internal state private and exposes it only through methods?', 0, N'Encapsulation', 0, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(2, 1, N'What does marking a method virtual allow in C#?', 0, N'Inheritance', 1, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(3, 1, N'A C# class can inherit from more than one base class.', 2, N'Inheritance', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, 0, NULL),
(4, 1, N'Which of these are value types in C#?', 1, N'Types', 1, 3.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(5, 1, N'How many bytes does a C# int occupy?', 4, N'Types', 1, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, 4.000000, 0.000000, NULL, NULL),
(6, 1, N'The keyword used to call a base class constructor in C# is ____.', 3, N'Inheritance', 0, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(7, 1, N'Name the design pattern that ensures a class has only one instance.', 5, N'Design patterns', 0, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(8, 1, N'Which feature lets one method name behave differently depending on the object''s runtime type?', 0, N'Polymorphism', 1, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(9, 1, N'From C# 8, an interface can contain a default method implementation.', 2, N'Interfaces', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, 1, NULL),
(10, 1, N'Explain the difference between an abstract class and an interface in C#, and give one situation where you would choose each.', 6, N'Interfaces', 2, 10.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, N'Full marks need correct definitions, at least two real differences and one fitting example for each choice.'),
(11, 1, N'Which SOLID principle says a class should have only one reason to change?', 0, N'Design principles', 1, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 1, NULL, NULL, NULL, NULL, NULL),
(12, 1, N'Describe the open closed principle and show how an interface helps a payment module follow it.', 6, N'Design principles', 2, 10.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 1, NULL, NULL, NULL, NULL, N'Look for a correct statement of the principle and a concrete extension that needs no change to existing code.'),
(13, 1, N'A sealed class can be used as a base class.', 2, N'Inheritance', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 1, NULL, NULL, NULL, 0, NULL),
(14, 1, N'Which keyword prevents a method from being overridden further?', 0, N'Inheritance', 2, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 3, N'Option C can be read as correct for fields. Reword option C or make this a multiple response question.', NULL, NULL, NULL, NULL),
(15, 1, N'What keyword replaces an inherited virtual method in a derived class?', 5, N'Polymorphism', 0, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 3, N'Also accept overriding as an answer, since students often write the noun.', NULL, NULL, NULL, NULL),
(16, 1, N'What is the default access modifier for a class member in C#?', 0, N'Encapsulation', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-21T16:45:43.8326684+00:00', 0, NULL, NULL, NULL, NULL, NULL),
(17, 2, N'Which HTTP status code means the requested resource was not found?', 0, N'HTTP', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(18, 2, N'HTTP is a stateless protocol.', 2, N'HTTP', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, 1, NULL),
(19, 2, N'Which HTTP methods should be idempotent?', 1, N'HTTP', 1, 3.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(20, 2, N'What is the default port for HTTPS?', 4, N'HTTP', 1, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, 443.000000, 0.000000, NULL, NULL),
(21, 2, N'The CSS property that sets the space between an element''s content and its border is ____.', 3, N'CSS', 0, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(22, 2, N'What does CORS stand for?', 5, N'Security', 0, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(23, 2, N'Which HTML element best marks up a site''s main navigation?', 0, N'HTML', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, NULL),
(24, 2, N'Describe how you would protect a login form against cross-site request forgery.', 6, N'Security', 2, 10.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 2, NULL, NULL, NULL, NULL, N'Expect an antiforgery token tied to the session, checked on every post, plus SameSite cookies.'),
(25, 2, N'Which architectural style uses resources identified by URLs and standard HTTP methods?', 0, N'APIs', 1, 2.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 1, NULL, NULL, NULL, NULL, NULL),
(26, 2, N'A cookie marked HttpOnly can be read by JavaScript.', 2, N'Security', 0, 1.00, N'16e2547f-896d-493d-8a8f-34c57412f4a8', '2026-10-26T16:45:43.8326684+00:00', 1, NULL, NULL, NULL, 0, NULL);
SET IDENTITY_INSERT [dbo].[Questions] OFF;
GO
-- ResultEntries (28 rows)
SET IDENTITY_INSERT [dbo].[ResultEntries] ON;
INSERT INTO [dbo].[ResultEntries] ([Id], [ExamSessionId], [StudentId], [Score], [MaxScore], [RecordedAt], [RecordedById], [Reason], [PreviousHash], [Hash]) VALUES
(1, 1, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', 68.00, 100.00, '2026-11-20T16:45:39.8640000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'0000000000000000000000000000000000000000000000000000000000000000', N'c23a600f20df81e7f945879c69f6f9e8237c524ee97a85e3eec17268ee063e77'),
(2, 2, N'8a3f1528-ecac-4e6f-afee-f22eb2a3fb80', 17.00, 20.00, '2026-11-29T16:45:39.8640000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'c23a600f20df81e7f945879c69f6f9e8237c524ee97a85e3eec17268ee063e77', N'5a42e0db46b0aaabd3dfbc7a34e641ad0b841aab715f14e4234c6352eb6aa7c6'),
(3, 4, N'2f9efe17-ed2e-40d3-a442-fc221655a291', 23.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'5a42e0db46b0aaabd3dfbc7a34e641ad0b841aab715f14e4234c6352eb6aa7c6', N'610fe926f7ec2492fb9187ba4c76f6f6d71e668fc3c4b8e1ef4592ed97e81f4b'),
(4, 4, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', 15.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'610fe926f7ec2492fb9187ba4c76f6f6d71e668fc3c4b8e1ef4592ed97e81f4b', N'fa2bbb78a4175c7ec05449ee66088e1930ef091d588ce453a2b529ba1f973753'),
(5, 4, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', 16.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'fa2bbb78a4175c7ec05449ee66088e1930ef091d588ce453a2b529ba1f973753', N'4c53eb4719aab05db2f47a1a8b2741f915150af90ad1ed091d5deaa3a93d6804'),
(6, 4, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', 18.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'4c53eb4719aab05db2f47a1a8b2741f915150af90ad1ed091d5deaa3a93d6804', N'5784597d6fb96e206e811d7412636202263cede32ca7271bd9d4ab62d61f159d'),
(7, 4, N'171b46a5-df3b-4974-b741-a821d56e0e65', 21.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'5784597d6fb96e206e811d7412636202263cede32ca7271bd9d4ab62d61f159d', N'ba898b6977aa52d1bf33d01776025f9fe2606ea15dfe735f83b36d50f47dde95'),
(8, 4, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', 15.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'ba898b6977aa52d1bf33d01776025f9fe2606ea15dfe735f83b36d50f47dde95', N'742f5b54d1349ab3cfa82e989d6c9ccf9b4c47c4823b1731c4198cceb9aff775'),
(9, 4, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', 22.00, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'742f5b54d1349ab3cfa82e989d6c9ccf9b4c47c4823b1731c4198cceb9aff775', N'5ce8ffe64840d6998fa3d495e11fbb61bf76b30190ef1240d51280aaf58c2541'),
(10, 4, N'f39a6692-e419-458a-b8cd-cfd841580739', 13.50, 24.00, '2026-11-29T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'5ce8ffe64840d6998fa3d495e11fbb61bf76b30190ef1240d51280aaf58c2541', N'514030c7ce25e07aa41743bfa4b58265d793a45f89aa13c50c56fd2a0d74fd90'),
(11, 1, N'2f9efe17-ed2e-40d3-a442-fc221655a291', 54.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'514030c7ce25e07aa41743bfa4b58265d793a45f89aa13c50c56fd2a0d74fd90', N'45dc2c8983d03ea569f57a3d13275b7fb4b8880f0bd804caccc335322bd4aaa9'),
(12, 1, N'539ceb15-4c5f-4e9d-bf0d-274817af0ea2', 56.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'45dc2c8983d03ea569f57a3d13275b7fb4b8880f0bd804caccc335322bd4aaa9', N'f524292b712a66e0226d160c6ef05a4400dfa331720762952f1a3ea0b664a33b'),
(13, 1, N'8565fabe-4b4c-4462-a5fc-712f1826f5d4', 44.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'f524292b712a66e0226d160c6ef05a4400dfa331720762952f1a3ea0b664a33b', N'0f90f7e5b35904795c909b8e54775b5eac358486c813e8775e3991484a13083f'),
(14, 1, N'1852708a-aeb5-42e2-8739-5b84c9bb4533', 51.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'0f90f7e5b35904795c909b8e54775b5eac358486c813e8775e3991484a13083f', N'c7b796ad828e2b15908b3dd5e8c909395974590643894f5e69600066a72d9231'),
(15, 1, N'171b46a5-df3b-4974-b741-a821d56e0e65', 62.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'c7b796ad828e2b15908b3dd5e8c909395974590643894f5e69600066a72d9231', N'2593a2ef16c98518ae562a625289759013ba141a94cc95f9dd84b2e53a5084ef'),
(16, 1, N'4aa1f335-2d3f-424f-93d0-7149eb691abc', 71.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'2593a2ef16c98518ae562a625289759013ba141a94cc95f9dd84b2e53a5084ef', N'5f1280fdf177ae80a9c9249cd7a494ccba71a73446e98c9a142fb4bf77ef9cb6'),
(17, 1, N'5f232997-53ef-4fcb-a326-90c33cbe76b2', 53.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'5f1280fdf177ae80a9c9249cd7a494ccba71a73446e98c9a142fb4bf77ef9cb6', N'2bdf783c59e08450acabea41022113d0e773d2e81840d2688c5c687971cb4878'),
(18, 1, N'f39a6692-e419-458a-b8cd-cfd841580739', 91.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'2bdf783c59e08450acabea41022113d0e773d2e81840d2688c5c687971cb4878', N'7e017f0b305713bee464a01e68105a78db351477d77f42f4e40aa138565f953d'),
(19, 1, N'd4a91a9a-2d84-436e-a979-a164e4ed6527', 85.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'7e017f0b305713bee464a01e68105a78db351477d77f42f4e40aa138565f953d', N'a973dd41c7aee3628d53c6cd9725efae8e8a06bc2a383ef10a5dc527b803bd26'),
(20, 1, N'37af797c-202f-4244-883c-a8d66f4e5207', 68.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'a973dd41c7aee3628d53c6cd9725efae8e8a06bc2a383ef10a5dc527b803bd26', N'43754ba824f14a88c4792708901081a3706c188ac03fda74cc64b29f84e8b9b9'),
(21, 1, N'b5ac5b23-48e9-4dec-8209-c87cb021c99d', 41.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'43754ba824f14a88c4792708901081a3706c188ac03fda74cc64b29f84e8b9b9', N'd94ff416029c85ee9e74e0ce0d03774e543d4f0f3d882e5e9528d4e8863d9889'),
(22, 1, N'd6e62f6e-0f13-4323-b493-df2fc91d742c', 57.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'd94ff416029c85ee9e74e0ce0d03774e543d4f0f3d882e5e9528d4e8863d9889', N'1773ba022a46d045b3c1ca229c975fb978380d47911704b7f8121d1b7206251c'),
(23, 1, N'67fa0154-7b64-466c-a2d2-128c2daf9c1c', 83.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'1773ba022a46d045b3c1ca229c975fb978380d47911704b7f8121d1b7206251c', N'dbdabb1d5afd609493872ada75f48fe2cc97adb1f3c050a2fa82e2d56bf18585'),
(24, 1, N'ac2bebbf-3aa7-4e16-b89e-d44b8cf0c3f0', 53.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'dbdabb1d5afd609493872ada75f48fe2cc97adb1f3c050a2fa82e2d56bf18585', N'93f74a888c5cc21e0382b8c7ec2a287c13e4bcc7f9ce96906d26f57bdb924782'),
(25, 1, N'4630270c-696b-4874-89ee-e96f30a7b14b', 46.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'93f74a888c5cc21e0382b8c7ec2a287c13e4bcc7f9ce96906d26f57bdb924782', N'05022de0844dae57ab61da25828b2228cb3611a0aa38d2e05fb85b6e392499ac'),
(26, 1, N'14cf6bb3-ff12-49d2-9bba-58112508d150', 46.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'05022de0844dae57ab61da25828b2228cb3611a0aa38d2e05fb85b6e392499ac', N'f9cea9375fc3b5b508417a1b0866e72f355f17088cc74a151c4dce192f60c7a4'),
(27, 1, N'8b8af0de-4278-465d-90f0-a4b05c9fe0c1', 75.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'f9cea9375fc3b5b508417a1b0866e72f355f17088cc74a151c4dce192f60c7a4', N'714cb9da4e8f588efa6cb125aacaf101d44ecd10c055cbdd5694da04d31b170f'),
(28, 1, N'7c40e2eb-12be-4bf6-b8db-466d4f8cfd24', 81.00, 100.00, '2026-11-20T07:00:00.0000000+00:00', N'16e2547f-896d-493d-8a8f-34c57412f4a8', N'Graded', N'714cb9da4e8f588efa6cb125aacaf101d44ecd10c055cbdd5694da04d31b170f', N'0eeefe481bfbfab0bde8afafd6e9445c01377d4cb7ea986f53325fcfc1d69933');
SET IDENTITY_INSERT [dbo].[ResultEntries] OFF;
UPDATE [dbo].[ResultChainCheckpoints]
SET [EntryCount] = (SELECT COUNT(*) FROM [dbo].[ResultEntries]),
    [LastHash] = (SELECT TOP (1) [Hash] FROM [dbo].[ResultEntries] ORDER BY [Id] DESC)
WHERE [Id] = 1;
GO
-- ResultPublications (1 rows)
INSERT INTO [dbo].[ResultPublications] ([ExamSessionId], [PublishedById], [PublishedAt]) VALUES
(1, N'3a92c0c6-ee42-42a8-a23a-8876da04c47a', '2026-11-21T16:45:39.8640732+00:00');
GO
-- Rooms (2 rows)
SET IDENTITY_INSERT [dbo].[Rooms] ON;
INSERT INTO [dbo].[Rooms] ([Id], [Name], [Capacity]) VALUES
(1, N'Main Hall', 120),
(2, N'Computer Lab 3', 40);
SET IDENTITY_INSERT [dbo].[Rooms] OFF;
GO
-- SessionInvigilator (4 rows)
INSERT INTO [dbo].[SessionInvigilator] ([ExamSessionId], [InvigilatorId]) VALUES
(3, N'607bc14a-bebc-44c3-a726-ae946d3b6de4'),
(4, N'607bc14a-bebc-44c3-a726-ae946d3b6de4'),
(5, N'607bc14a-bebc-44c3-a726-ae946d3b6de4'),
(6, N'607bc14a-bebc-44c3-a726-ae946d3b6de4');
GO
EXEC sp_MSforeachtable 'ALTER TABLE ? WITH CHECK CHECK CONSTRAINT ALL';
GO

SET NOEXEC OFF;
GO
PRINT 'auca_exam_portal is ready.';
GO
