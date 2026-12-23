using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Modules.Wikis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "wikis");

            migrationBuilder.EnsureSchema(
                name: "wikis_wikis");

            migrationBuilder.CreateTable(
                name: "RecordShares",
                schema: "wikis",
                columns: table => new
                {
                    GrantFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "The grant this row was worked out from."),
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "The shared record."),
                    AudiencePrincipalFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Who it is shared to: a person, an organisation membership or a group node."),
                    ReachFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "How widely the audience reaches (the reference row of the access reach: individual, members, within, members and guests)."),
                    RecordTypeKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The registered record type of the shared record, as it appears in a stored permission key."),
                    RoleDefinitionFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "The record role whose actions the share allows; a group share carries the viewing role until each member accepts more."),
                    ClassificationLevelFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "The record's classification level now."),
                    OpensToLevelFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "The highest classification level the share opens."),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false, comment: "True while the record is active and within the level the share opens; false keeps the row but hides it from lists."),
                    EffectiveFromUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "When the share starts."),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "When the share ends, if it does."),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true, comment: "The record's title, shortened, so a list sorts shares without joining the record."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "When the record was created."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "When the record last changed.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordShares", x => new { x.GrantFK, x.RecordId });
                },
                comment: "One record shared to one audience, written next to the record so a list can find \"shared with me\" by seeking an index.");

            migrationBuilder.CreateTable(
                name: "Wikis",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    ClassificationLevelFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "The classification level of the record; null only on rows no rule covers."),
                    Key = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false, comment: "Get/Set the list item's unique key."),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, comment: "The (display) title."),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true, comment: "The textual Description."),
                    Enabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true, comment: "Get/Set whether the entity is enabled or not."),
                    SubjectKind = table.Column<int>(type: "int", nullable: false, comment: "The kind of subject that owns this wiki."),
                    SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "The owning subject's id (a plain aggregate id, no foreign key; the owner lives in another module)."),
                    CultureCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false, comment: "The language of this wiki as a BCP-47 tag, or und for a language-neutral wiki."),
                    ReleaseMode = table.Column<int>(type: "int", nullable: false, comment: "Whether a save releases at once () or saves a draft."),
                    RequiresReview = table.Column<bool>(type: "bit", nullable: false, comment: "When true a draft must pass through ForReview before it can be released. Default false."),
                    IsSystemContent = table.Column<bool>(type: "bit", nullable: false, comment: "True only for the platform's own wikis and the wikis of system-shipped modules. Only these are saved in two places (database and BASE.Contents). Immutable; set by system code only."),
                    HomeContextFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValue: new Guid("ba5ec0de-0000-0000-0000-000000000001"), comment: "The principal id of the node the record lives in; roles held on it (or above it, and below) reach the record. Platform when nothing better is known."),
                    ReferenceContextFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValue: new Guid("ba5ec0de-0000-0000-0000-000000000001"), comment: "The principal id of the node whose drop-down lists and settings the record uses; the home unless it says otherwise."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Wikis", x => x.Id);
                },
                comment: "A Wiki is one wiki owned by one subject (a person, a project, the App or a module), in one language.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikisHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiPages",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    ClassificationLevelFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "The classification level of the record; null only on rows no rule covers."),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, comment: "The (display) title."),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true, comment: "The textual Description."),
                    Enabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true, comment: "Get/Set whether the entity is enabled or not."),
                    WikiFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the owning ."),
                    Path = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The canonical full path of this page within its wiki (for example engineering/onboarding/setup), unique within the wiki."),
                    Slug = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The derived last segment of ; not an independent authority."),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false, comment: "The live Markdown (or other declared format) text that readers see."),
                    ContentFormatKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The declared content format of (for example markdown)."),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, comment: "SHA-256 (lower-case hex) of with line endings normalised to LF."),
                    LifecycleState = table.Column<int>(type: "int", nullable: false, comment: "Publishing state, from the app-wide : Draft (never released), ForReview or Released."),
                    ReleasedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true, comment: "When this page was last released, or null if it never has been."),
                    SeedHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true, comment: "The hash of the text a module bundle last shipped for this page, or null if none did."),
                    MirrorState = table.Column<int>(type: "int", nullable: false, comment: "Whether the file copy of this page matches this row (system wikis only)."),
                    MirrorVerifiedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true, comment: "When the file copy was last read back and verified, or null."),
                    HomeContextFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValue: new Guid("ba5ec0de-0000-0000-0000-000000000001"), comment: "The principal id of the node the record lives in; roles held on it (or above it, and below) reach the record. Platform when nothing better is known."),
                    ReferenceContextFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValue: new Guid("ba5ec0de-0000-0000-0000-000000000001"), comment: "The principal id of the node whose drop-down lists and settings the record uses; the home unless it says otherwise."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Page record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Page record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiPages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiPages_Wikis_WikiFK",
                        column: x => x.WikiFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "Wikis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "A WikiPage is one page of a : its address, its live (released) text and its publishing state.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPagesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiTemplates",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    ClassificationLevelFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "The classification level of the record; null only on rows no rule covers."),
                    Key = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false, comment: "Get/Set the list item's unique key."),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, comment: "The (display) title."),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true, comment: "The textual Description."),
                    Enabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true, comment: "Get/Set whether the entity is enabled or not."),
                    ContentFormatKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The declared content format the template scaffolds in (per the ADR-018E content-format DSL, e.g. markdown). New pages created from this template start in this format so the editor emits a declared format from the outset."),
                    WikiFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the owning root the template belongs to. Navigable, so the suffix is FK, not Id."),
                    HomeContextFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValue: new Guid("ba5ec0de-0000-0000-0000-000000000001"), comment: "The principal id of the node the record lives in; roles held on it (or above it, and below) reach the record. Platform when nothing better is known."),
                    ReferenceContextFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, defaultValue: new Guid("ba5ec0de-0000-0000-0000-000000000001"), comment: "The principal id of the node whose drop-down lists and settings the record uses; the home unless it says otherwise."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Template record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Template record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiTemplates", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiTemplates_Wikis_WikiFK",
                        column: x => x.WikiFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "Wikis",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "A WikiTemplate is a reusable page scaffold (ADR-018C, build-plan Phase D step 15). It defines the shape a new page should start from — an ordered set of blocks (headings + authoring guidance) — and the structural expectations a page is later linted against (advisory by default, never blocking). Templates are themselves authored as pages (\"templates-as-pages\") under the conventional _templates/ namespace, so the same versioning, ACL, and rendering machinery applies to a template as to any page. This row is the structured, queryable projection of that template: the body prose lives in an ordinary page body, while the section contract and binding live here so scaffolding and lint can reason about structure without re-parsing prose.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplatesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiAcls",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    PrincipalId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "The identifier of the principal the grant is issued to. Interpreted together with ."),
                    PrincipalType = table.Column<int>(type: "int", nullable: false, comment: "The kind of principal (User, Group, Workspace, or Everyone), stored as the integer of the shared PrincipalType contract to avoid a hard enum dependency leaking into this Shared model."),
                    PermissionKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The permission key granted, e.g. Wiki:Read or WikiPage:Write, composed from permission constants rather than a magic string at the call site."),
                    PathPrefix = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true, comment: "The namespace (path prefix) this grant applies to within : the page at exactly this path and every page beneath it. null for a whole-wiki or page-scoped grant. Stored normalised, without leading or trailing separators."),
                    WikiFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "FK to the root this grant applies to, when the grant is wiki-wide or namespace-scoped. null when the grant is page-scoped."),
                    WikiPageFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "FK to the this grant applies to, when the grant is page-scoped. null when the grant is wiki-wide."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Acl record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Acl record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiAcls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiAcls_WikiPages_WikiPageFK",
                        column: x => x.WikiPageFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_WikiAcls_Wikis_WikiFK",
                        column: x => x.WikiFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "Wikis",
                        principalColumn: "Id");
                },
                comment: "An access-control entry binding a principal to a permission on a wiki scope, following the framework's share-based access pattern (a TenantId-per-row model is an explicit anti-pattern here).")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiAclsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiMedia",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, comment: "The (display) title."),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true, comment: "The textual Description."),
                    WikiPageFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "FK to the owning page for page-scoped media; null for wiki-wide media."),
                    WikiFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "FK to the owning wiki for wiki-wide media; null for page-scoped media."),
                    SourceMediaFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "For a draw.io render, the id of its editable source row; otherwise null."),
                    BlobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Identifier of the immutable blob in the object store."),
                    MediaType = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The IANA media type of the blob, for example image/png."),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, comment: "SHA-256 of the blob bytes (lower-case hex), the integrity anchor."),
                    MirrorState = table.Column<int>(type: "int", nullable: false, comment: "Whether the file copy of this media matches this row (system wikis only)."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Media record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Media record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiMedia", x => x.Id);
                    table.CheckConstraint("CK_WikiMedia_ExactlyOneOwner", "([WikiPageFK] IS NOT NULL AND [WikiFK] IS NULL) OR ([WikiPageFK] IS NULL AND [WikiFK] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_WikiMedia_WikiMedia_SourceMediaFK",
                        column: x => x.SourceMediaFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiMedia",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_WikiMedia_WikiPages_WikiPageFK",
                        column: x => x.WikiPageFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WikiMedia_Wikis_WikiFK",
                        column: x => x.WikiFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "Wikis",
                        principalColumn: "Id");
                },
                comment: "A WikiMedia row is an immutable handle to a media blob (an image, a draw.io source, a draw.io render) that belongs either to one page or to the whole wiki.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiMediaHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiNodeStyles",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    SectionKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true, comment: "Stable section key (markdown heading slug / rendered heading id) this style applies to. Null or empty means the style decorates the whole page wrapper rather than one specific section."),
                    BackgroundMediaName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "Logical page-vicinity media name (for example, media:hero.png) used as the bounded background asset reference."),
                    OverlayOpacityMode = table.Column<int>(type: "int", nullable: false, comment: "Bounded overlay opacity mode controlling how strongly the background image is muted behind foreground content."),
                    ContrastMode = table.Column<int>(type: "int", nullable: false, comment: "Bounded text contrast mode controlling the foreground treatment over the background image."),
                    WikiPageFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the owning whose rendered output this style decorates."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Node Style record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Node Style record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiNodeStyles", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiNodeStyles_WikiPages_WikiPageFK",
                        column: x => x.WikiPageFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Additive page-scoped style row describing a bounded section or page-level background presentation (ADR-018D §2.2, build-plan Phase D step 16).")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiNodeStylesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiPageDrafts",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, comment: "The (display) title."),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true, comment: "The textual Description."),
                    WikiPageFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the page this draft belongs to; unique."),
                    IsOpen = table.Column<bool>(type: "bit", nullable: false, comment: "True while a working copy exists. Release and discard clear the text and set this false rather than deleting the row, so the unique one-draft-per-page index and logical deletion never conflict and a later draft reuses the same row."),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false, comment: "The draft text."),
                    ContentFormatKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The declared content format of ."),
                    ContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, comment: "SHA-256 (lower-case hex) of with line endings normalised to LF."),
                    BasedOnContentHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false, comment: "The live page's ContentHash when this draft was started (empty for a new page)."),
                    LifecycleState = table.Column<int>(type: "int", nullable: false, comment: "The draft's own state: Draft while being written, ForReview once submitted when the wiki requires review. Saving a draft always resets it to Draft."),
                    MirrorState = table.Column<int>(type: "int", nullable: false, comment: "Whether the file copy of this draft matches this row (system wikis only)."),
                    MirrorVerifiedOnUtc = table.Column<DateTime>(type: "datetime2", nullable: true, comment: "When the file copy was last read back and verified, or null.")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiPageDrafts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiPageDrafts_WikiPages_WikiPageFK",
                        column: x => x.WikiPageFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "A WikiPageDraft is the single working copy of a page that has not been released.");

            migrationBuilder.CreateTable(
                name: "WikiTemplateBindings",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    Enabled = table.Column<bool>(type: "bit", nullable: false, defaultValue: true, comment: "Get/Set whether the entity is enabled or not."),
                    PrecedenceOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0, comment: "The deterministic evaluation order for this entity. Lower values are evaluated first. Must be unique within the evaluation context to avoid ambiguous resolution."),
                    WikiTemplateFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the being bound. Navigable, so the suffix is FK, not Id."),
                    WikiId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Id of the owning root the binding lives in. Deliberately a non-navigable aggregate id (no Wiki navigation): the binding already cascades from its (which is itself owned by the wiki), so adding a second direct Wiki -> Binding cascade would create multiple cascade paths that SQL Server rejects. This scalar is kept purely as a denormalised scope/query key, following the \"plain id to avoid a cycle\" precedent."),
                    ScopeSlugPrefix = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true, comment: "Optional slug prefix this binding scopes to (e.g. how-to/). Empty when the binding scopes by , or to bind the whole wiki."),
                    ScopeWikiPageFK = table.Column<Guid>(type: "uniqueidentifier", nullable: true, comment: "Optional FK to a whose subtree this binding scopes to. null means the binding scopes by instead."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Template Binding record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Template Binding record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiTemplateBindings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiTemplateBindings_WikiPages_ScopeWikiPageFK",
                        column: x => x.ScopeWikiPageFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_WikiTemplateBindings_WikiTemplates_WikiTemplateFK",
                        column: x => x.WikiTemplateFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Attaches a to a part of a wiki so new pages there default to that template, and existing pages there are linted against it (ADR-018C, build-plan Phase D step 15). A binding targets either a whole namespace (by slug prefix) or a specific page subtree (by ). When more than one binding could apply, decides which wins — this is logic ordering (which template governs), not display, so it uses .")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplateBindingsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiTemplateSections",
                schema: "wikis_wikis",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "Gets or sets the identifier."),
                    Timestamp = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false, comment: "Gets or sets the datastore concurrency check timestamp."),
                    RecordMutability = table.Column<int>(type: "int", nullable: false, comment: "Who/what can mutate/change the record."),
                    RecordState = table.Column<int>(type: "int", nullable: false, comment: "The state of the Record in terms of persistence."),
                    CreatedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime created on."),
                    CreatedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who created the record."),
                    LastModifiedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false, comment: "Gets or sets the UTC DateTime when the record was last modified."),
                    LastModifiedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: false, comment: "Gets or sets the principal id who last modified the record."),
                    StateChangedOnDateTimeUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true, comment: "Gets or sets the date when record state changed (nullable for soft delete)."),
                    StateChangedByPrincipalId = table.Column<string>(type: "varchar(36)", unicode: false, maxLength: 36, nullable: true, comment: "Gets or sets the principal id who changed the state (nullable)."),
                    Key = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false, comment: "Get/Set the list item's unique key."),
                    Title = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false, comment: "The (display) title."),
                    Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true, comment: "The textual Description."),
                    PrecedenceOrder = table.Column<int>(type: "int", nullable: false, defaultValue: 0, comment: "The deterministic evaluation order for this entity. Lower values are evaluated first. Must be unique within the evaluation context to avoid ambiguous resolution."),
                    WikiTemplateFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the owning . Navigable, so the suffix is FK, not Id."),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false, comment: "Whether the structural lint treats this section as required. When true, a page missing this section's heading raises an advisory lint finding (advisory-by-default — it never blocks saving)."),
                    PlaceholderBody = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true, comment: "Optional placeholder/guidance prose emitted under the heading when a page is scaffolded from the template. Plain authoring text in the template's declared content format; never executable."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Template Section record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Template Section record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiTemplateSections", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiTemplateSections_WikiTemplates_WikiTemplateFK",
                        column: x => x.WikiTemplateFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiTemplates",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "A single ordered block of a scaffold (ADR-018C, build-plan Phase D step 15): a heading plus authoring guidance, and the structural expectation a page is later linted against. The order here is determinate, not cosmetic: it fixes the sequence sections are emitted into a scaffolded page and the sequence the structural lint walks them, so it implements (logic ordering) rather than (display hint). See the DisplayOrderHint/PrecedenceOrder distinction in the house rules.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplateSectionsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateIndex(
                name: "IX_RecordShare_Audience_Type_Reach_CreatedOnUtc",
                schema: "wikis",
                table: "RecordShares",
                columns: new[] { "AudiencePrincipalFK", "RecordTypeKey", "ReachFK", "CreatedOnUtc", "RecordId" },
                descending: new[] { false, false, false, true, false },
                filter: "[IsOpen] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_RecordShare_Audience_Type_Reach_Title",
                schema: "wikis",
                table: "RecordShares",
                columns: new[] { "AudiencePrincipalFK", "RecordTypeKey", "ReachFK", "Title", "RecordId" },
                filter: "[IsOpen] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_RecordShare_Record_Grant",
                schema: "wikis",
                table: "RecordShares",
                columns: new[] { "RecordId", "GrantFK" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiAcl_WikiFK",
                schema: "wikis_wikis",
                table: "WikiAcls",
                column: "WikiFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiAcl_WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiAcls",
                column: "WikiPageFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiAcls_Id",
                schema: "wikis_wikis",
                table: "WikiAcls",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiAcls_PrincipalId_PrincipalType",
                schema: "wikis_wikis",
                table: "WikiAcls",
                columns: new[] { "PrincipalId", "PrincipalType" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiAcls_RecordState",
                schema: "wikis_wikis",
                table: "WikiAcls",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiMedia_Id",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiMedia_RecordState",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiMedia_SourceMediaFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "SourceMediaFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiMedia_WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "WikiFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiMedia_WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "WikiPageFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiNodeStyle_WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiNodeStyles",
                column: "WikiPageFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiNodeStyles_Id",
                schema: "wikis_wikis",
                table: "WikiNodeStyles",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiNodeStyles_RecordState",
                schema: "wikis_wikis",
                table: "WikiNodeStyles",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiNodeStyles_WikiPageFK_SectionKey",
                schema: "wikis_wikis",
                table: "WikiNodeStyles",
                columns: new[] { "WikiPageFK", "SectionKey" },
                unique: true,
                filter: "[SectionKey] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageDrafts_Id",
                schema: "wikis_wikis",
                table: "WikiPageDrafts",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageDrafts_RecordState",
                schema: "wikis_wikis",
                table: "WikiPageDrafts",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "UX_WikiPageDraft_WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPageDrafts",
                column: "WikiPageFK",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Access_Archived",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "CreatedOnUtc", "Id" },
                descending: new[] { false, false, true, false },
                filter: "[RecordState] = 5");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Access_HomeContextFK_Level_CreatedOnUtc",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "CreatedOnUtc", "Id" },
                descending: new[] { false, false, true, false },
                filter: "[RecordState] = 4");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Access_HomeContextFK_Level_Title",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "Title", "Id" },
                filter: "[RecordState] = 4");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Access_Walk_CreatedOnUtc",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "CreatedOnUtc", "Id" },
                descending: new[] { true, false },
                filter: "[RecordState] = 4")
                .Annotation("SqlServer:Include", new[] { "HomeContextFK", "ClassificationLevelFK" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Access_Walk_Title",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "Title", "Id" },
                filter: "[RecordState] = 4")
                .Annotation("SqlServer:Include", new[] { "HomeContextFK", "ClassificationLevelFK" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Enabled",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "Enabled");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "Path");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_WikiFK_Slug",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "WikiFK", "Slug" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiPages_ClassificationLevelFK",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "ClassificationLevelFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPages_Id",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiPages_RecordState",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "UX_WikiPage_WikiFK_Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                columns: new[] { "WikiFK", "Path" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Access_Archived",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "CreatedOnUtc", "Id" },
                descending: new[] { false, false, true, false },
                filter: "[RecordState] = 5");

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Access_HomeContextFK_Level_CreatedOnUtc",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "CreatedOnUtc", "Id" },
                descending: new[] { false, false, true, false },
                filter: "[RecordState] = 4");

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Access_HomeContextFK_Level_Title",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "Title", "Id" },
                filter: "[RecordState] = 4");

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Access_Walk_CreatedOnUtc",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "CreatedOnUtc", "Id" },
                descending: new[] { true, false },
                filter: "[RecordState] = 4")
                .Annotation("SqlServer:Include", new[] { "HomeContextFK", "ClassificationLevelFK" });

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Access_Walk_Title",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "Title", "Id" },
                filter: "[RecordState] = 4")
                .Annotation("SqlServer:Include", new[] { "HomeContextFK", "ClassificationLevelFK" });

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Enabled",
                schema: "wikis_wikis",
                table: "Wikis",
                column: "Enabled");

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_Key",
                schema: "wikis_wikis",
                table: "Wikis",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Wikis_ClassificationLevelFK",
                schema: "wikis_wikis",
                table: "Wikis",
                column: "ClassificationLevelFK");

            migrationBuilder.CreateIndex(
                name: "IX_Wikis_Id",
                schema: "wikis_wikis",
                table: "Wikis",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Wikis_RecordState",
                schema: "wikis_wikis",
                table: "Wikis",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "UX_Wiki_SubjectKind_SubjectId_Key_CultureCode",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "SubjectKind", "SubjectId", "Key", "CultureCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateBinding_Enabled",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                column: "Enabled");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateBinding_ScopeWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                column: "ScopeWikiPageFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateBindings_Id",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateBindings_RecordState",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateBindings_WikiId_PrecedenceOrder",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                columns: new[] { "WikiId", "PrecedenceOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateBindings_WikiTemplateFK",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                column: "WikiTemplateFK");

            migrationBuilder.CreateIndex(
                name: "UX_WikiTemplateBindings_PrecedenceOrder",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                column: "PrecedenceOrder",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Access_Archived",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "CreatedOnUtc", "Id" },
                descending: new[] { false, false, true, false },
                filter: "[RecordState] = 5");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Access_HomeContextFK_Level_CreatedOnUtc",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "CreatedOnUtc", "Id" },
                descending: new[] { false, false, true, false },
                filter: "[RecordState] = 4");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Access_HomeContextFK_Level_Title",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                columns: new[] { "HomeContextFK", "ClassificationLevelFK", "Title", "Id" },
                filter: "[RecordState] = 4");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Access_Walk_CreatedOnUtc",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                columns: new[] { "CreatedOnUtc", "Id" },
                descending: new[] { true, false },
                filter: "[RecordState] = 4")
                .Annotation("SqlServer:Include", new[] { "HomeContextFK", "ClassificationLevelFK" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Access_Walk_Title",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                columns: new[] { "Title", "Id" },
                filter: "[RecordState] = 4")
                .Annotation("SqlServer:Include", new[] { "HomeContextFK", "ClassificationLevelFK" });

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Enabled",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                column: "Enabled");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_Key",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplate_WikiFK",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                column: "WikiFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplates_ClassificationLevelFK",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                column: "ClassificationLevelFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplates_Id",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplates_RecordState",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplates_WikiFK_Key",
                schema: "wikis_wikis",
                table: "WikiTemplates",
                columns: new[] { "WikiFK", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateSection_Key",
                schema: "wikis_wikis",
                table: "WikiTemplateSections",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateSections_Id",
                schema: "wikis_wikis",
                table: "WikiTemplateSections",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateSections_RecordState",
                schema: "wikis_wikis",
                table: "WikiTemplateSections",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiTemplateSections_WikiTemplateFK_Key",
                schema: "wikis_wikis",
                table: "WikiTemplateSections",
                columns: new[] { "WikiTemplateFK", "Key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_WikiTemplateSections_PrecedenceOrder",
                schema: "wikis_wikis",
                table: "WikiTemplateSections",
                column: "PrecedenceOrder",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RecordShares",
                schema: "wikis");

            migrationBuilder.DropTable(
                name: "WikiAcls",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiAclsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiMedia",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiMediaHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiNodeStyles",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiNodeStylesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiPageDrafts",
                schema: "wikis_wikis");

            migrationBuilder.DropTable(
                name: "WikiTemplateBindings",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplateBindingsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiTemplateSections",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplateSectionsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiPages",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPagesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiTemplates",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplatesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "Wikis",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikisHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");
        }
    }
}
