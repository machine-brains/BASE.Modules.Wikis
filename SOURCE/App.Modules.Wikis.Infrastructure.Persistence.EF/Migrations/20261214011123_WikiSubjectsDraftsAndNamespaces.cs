using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace App.Modules.Wikis.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WikiSubjectsDraftsAndNamespaces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WikiPages_WikiPages_ParentWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropTable(
                name: "WikiPageVersionBodies",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPageVersionBodiesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropTable(
                name: "WikiPageVersions",
                schema: "wikis_wikis")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPageVersionsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.DropIndex(
                name: "IX_Wiki_OwnerWorkspaceId",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropIndex(
                name: "IX_WikiPage_CurrentVersionId",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropIndex(
                name: "IX_WikiPages_ParentWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "OwnerWorkspaceId",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "CurrentVersionId",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "ParentWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.RenameIndex(
                name: "IX_Wikis_Key",
                schema: "wikis_wikis",
                table: "Wikis",
                newName: "IX_Wiki_Key");

            migrationBuilder.RenameIndex(
                name: "IX_WikiPages_WikiFK_Slug",
                schema: "wikis_wikis",
                table: "WikiPages",
                newName: "IX_WikiPage_WikiFK_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_WikiPages_WikiFK_Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                newName: "UX_WikiPage_WikiFK_Path");

            migrationBuilder.RenameIndex(
                name: "IX_WikiPages_Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                newName: "IX_WikiPage_Path");

            migrationBuilder.AlterTable(
                name: "WikiTemplates",
                schema: "wikis_wikis",
                comment: "A WikiTemplate is a reusable page scaffold (ADR-018C, build-plan Phase D step 15). It defines the shape a new page should start from — an ordered set of blocks (headings + authoring guidance) — and the structural expectations a page is later linted against (advisory by default, never blocking). Templates are themselves authored as pages (\"templates-as-pages\") under the conventional _templates/ namespace, so the same versioning, ACL, and rendering machinery applies to a template as to any page. This row is the structured, queryable projection of that template: the body prose lives in an ordinary page body, while the section contract and binding live here so scaffolding and lint can reason about structure without re-parsing prose.",
                oldComment: "A WikiTemplate is a reusable page scaffold (ADR-018C, build-plan Phase D step 15). It defines the shape a new page should start from — an ordered set of blocks (headings + authoring guidance) — and the structural expectations a page is later linted against (advisory by default, never blocking). Templates are themselves authored as pages (\"templates-as-pages\") under the conventional _templates/ namespace, so the same versioning, ACL, and rendering machinery applies to a template as to any page. This row is the structured, queryable projection of that template: the body prose lives in a blob like any page, while the section contract and binding live here so scaffolding and lint can reason about structure without re-parsing prose.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplatesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiTemplatesHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "Wikis",
                schema: "wikis_wikis",
                comment: "A Wiki is one wiki owned by one subject (a person, a project, the App or a module), in one language.",
                oldComment: "A Wiki is a single, independently mountable wiki root (a \"space\"). It is the top of the page tree: every belongs to exactly one Wiki, and the is the stable mount key (the namespace segment used in wiki:{key}:{slug} cross-links and in routing). Multiple wikis can co-exist on the platform (per ADR-018H multi-root), so domain-neutral key + title + description is all that is modelled here; everything richer hangs off the pages.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikisHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikisHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "WikiPages",
                schema: "wikis_wikis",
                comment: "A WikiPage is one page of a : its address, its live (released) text and its publishing state.",
                oldComment: "A WikiPage is the stable identity of a page within a . It is deliberately thin: it owns the addressing (the canonical ) and points at the current published version, but it carries no body text. All body content is immutable and lives in rows (ADR-018 immutable-blob invariant), so \"editing a page\" never mutates this row's content — it appends a new version and repoints . Addressing is DokuWiki-style: is the source of truth (prefix = namespace, last segment = leaf). is the derived leaf and is an optional, non-authoritative explicit parent link — ancestry and children are derived from the path.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPagesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiPagesHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "WikiMedia",
                schema: "wikis_wikis",
                comment: "A WikiMedia row is an immutable handle to a media blob (an image, a draw.io source, a draw.io render) that belongs either to one page or to the whole wiki.",
                oldComment: "A media asset that lives in the vicinity of a (images, diagrams, baked badge images, draw.io SVG, etc.). Like page bodies, media is an immutable blob (ADR-018): \"replace\" means a new and a repoint, never an in-place mutation. This row is the addressable, ACL-able handle for the blob; the bytes themselves are held by the object store via Sys.Infrastructure.Media.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiMediaHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiMediaHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "WikiAcls",
                schema: "wikis_wikis",
                comment: "An access-control entry binding a principal to a permission on a wiki scope, following the framework's share-based access pattern (a TenantId-per-row model is an explicit anti-pattern here).",
                oldComment: "An access-control entry binding a principal to a permission on a wiki scope, following the framework's share-based access pattern (a TenantId-per-row model is an explicit anti-pattern here). Access is granted by issuing WikiAcl rows to principals rather than by owning a tenant. The / pair identifies who the grant is for (User, Group, Workspace, or Everyone). Exactly one scope FK is populated: an ACL applies either to a whole () or to a single (); the page-level grant is the more specific override. Every resolver applies the reader's grants and must never act as an existence/content oracle for content the reader cannot see.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiAclsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiAclsHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiId",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                type: "uniqueidentifier",
                nullable: false,
                comment: "Id of the owning root the binding lives in. Deliberately a non-navigable aggregate id (no Wiki navigation): the binding already cascades from its (which is itself owned by the wiki), so adding a second direct Wiki -> Binding cascade would create multiple cascade paths that SQL Server rejects. This scalar is kept purely as a denormalised scope/query key, following the \"plain id to avoid a cycle\" precedent.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "Id of the owning root the binding lives in. Deliberately a non-navigable aggregate id (no Wiki navigation): the binding already cascades from its (which is itself owned by the wiki), so adding a second direct Wiki -> Binding cascade would create multiple cascade paths that SQL Server rejects. This scalar is kept purely as a denormalised scope/query key, mirroring the WikiPage.CurrentVersionId \"plain id to avoid a cycle\" precedent.");

            migrationBuilder.AddColumn<string>(
                name: "CultureCode",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "",
                comment: "The language of this wiki as a BCP-47 tag, or und for a language-neutral wiki.")
                .Annotation("Relational:ColumnOrder", 16);

            migrationBuilder.AddColumn<bool>(
                name: "IsSystemContent",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "bit",
                nullable: false,
                defaultValue: false,
                comment: "True only for the platform's own wikis and the wikis of system-shipped modules. Only these are saved in two places (database and BASE.Contents). Immutable; set by system code only.")
                .Annotation("Relational:ColumnOrder", 19);

            migrationBuilder.AddColumn<int>(
                name: "ReleaseMode",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "Whether a save releases at once () or saves a draft.")
                .Annotation("Relational:ColumnOrder", 17);

            migrationBuilder.AddColumn<bool>(
                name: "RequiresReview",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "bit",
                nullable: false,
                defaultValue: false,
                comment: "When true a draft must pass through ForReview before it can be released. Default false.")
                .Annotation("Relational:ColumnOrder", 18);

            migrationBuilder.AddColumn<Guid>(
                name: "SubjectId",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                comment: "The owning subject's id (a plain aggregate id, no foreign key; the owner lives in another module).")
                .Annotation("Relational:ColumnOrder", 15);

            migrationBuilder.AddColumn<int>(
                name: "SubjectKind",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "The kind of subject that owns this wiki.")
                .Annotation("Relational:ColumnOrder", 14);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiFK",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "uniqueidentifier",
                nullable: false,
                comment: "FK to the owning .",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "FK to the owning root. Navigable, so the suffix is FK, not Id.");

            migrationBuilder.AlterColumn<string>(
                name: "Slug",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The derived last segment of ; not an independent authority.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The derived last segment (leaf) of , unique within its . Retained for routing and wiki:{key}:{slug} cross-links; it is computed from and is not an independent authority.");

            migrationBuilder.AlterColumn<string>(
                name: "Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The canonical full path of this page within its wiki (for example engineering/onboarding/setup), unique within the wiki.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The canonical, full namespace path of this page within its (e.g. engineering/onboarding/setup), unique within the wiki root. This is the single source of truth for addressing (DokuWiki-style): the prefix up to the last / is the \"namespace\" and the final segment is the leaf. There is no separate namespace entity. is merely the derived last segment of this path. Path is canonical and may itself be non-URL-safe; the render layer is responsible for URL-mangling it for safe links and copy. Full-text/prefix search runs against this field.");

            migrationBuilder.AddColumn<string>(
                name: "Body",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "",
                comment: "The live Markdown (or other declared format) text that readers see.")
                .Annotation("Relational:ColumnOrder", 16);

            migrationBuilder.AddColumn<string>(
                name: "ContentFormatKey",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                defaultValue: "",
                comment: "The declared content format of (for example markdown).")
                .Annotation("Relational:ColumnOrder", 17);

            migrationBuilder.AddColumn<string>(
                name: "ContentHash",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                defaultValue: "",
                comment: "SHA-256 (lower-case hex) of with line endings normalised to LF.")
                .Annotation("Relational:ColumnOrder", 18);

            migrationBuilder.AddColumn<int>(
                name: "LifecycleState",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "Publishing state, from the app-wide : Draft (never released), ForReview or Released.")
                .Annotation("Relational:ColumnOrder", 19);

            migrationBuilder.AddColumn<int>(
                name: "MirrorState",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "Whether the file copy of this page matches this row (system wikis only).")
                .Annotation("Relational:ColumnOrder", 22);

            migrationBuilder.AddColumn<DateTime>(
                name: "MirrorVerifiedOnUtc",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "datetime2",
                nullable: true,
                comment: "When the file copy was last read back and verified, or null.")
                .Annotation("Relational:ColumnOrder", 23);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReleasedOnUtc",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "datetime2",
                nullable: true,
                comment: "When this page was last released, or null if it never has been.")
                .Annotation("Relational:ColumnOrder", 20);

            migrationBuilder.AddColumn<string>(
                name: "SeedHash",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true,
                comment: "The hash of the text a module bundle last shipped for this page, or null if none did.")
                .Annotation("Relational:ColumnOrder", 21);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: true,
                comment: "FK to the owning page for page-scoped media; null for wiki-wide media.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "FK to the owning this media is attached to. Navigable, so the suffix is FK, not Id.")
                .Annotation("Relational:ColumnOrder", 12);

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceMediaFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: true,
                comment: "For a draw.io render, the id of its editable source row; otherwise null.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "Optional self-referential FK to the source media artifact this row was rendered from, used for the draw.io two-artifact pair (ADR-018, §10 of the body-storage implementation note). On a render artifact (e.g. a flattened image/svg+xml, see ) this points at the editable source artifact (e.g. the application/vnd.jgraph.mxfile, see ) the editor reopens for edit. On a source artifact (or any plain media) this is null. Navigable, so the suffix is FK, not Id. Keeping both artifacts as rows preserves a single ACL surface, a single immutable-blob lifecycle, and a single storage path derivation for the diagram pair.")
                .Annotation("Relational:ColumnOrder", 14)
                .OldAnnotation("Relational:ColumnOrder", 15);

            migrationBuilder.AlterColumn<string>(
                name: "MediaType",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The IANA media type of the blob, for example image/png.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The IANA media (MIME) type of the blob, e.g. image/png or image/svg+xml.")
                .Annotation("Relational:ColumnOrder", 16)
                .OldAnnotation("Relational:ColumnOrder", 13);

            migrationBuilder.AlterColumn<string>(
                name: "ContentHash",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: false,
                comment: "SHA-256 of the blob bytes (lower-case hex), the integrity anchor.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The content hash of the media blob, used for drift detection and to support re-verification of baked endorsement badges (ADR-018M).")
                .Annotation("Relational:ColumnOrder", 17)
                .OldAnnotation("Relational:ColumnOrder", 14);

            migrationBuilder.AlterColumn<Guid>(
                name: "BlobId",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: false,
                comment: "Identifier of the immutable blob in the object store.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "Identifier of the immutable object-store blob holding the media bytes.")
                .Annotation("Relational:ColumnOrder", 15)
                .OldAnnotation("Relational:ColumnOrder", 12);

            migrationBuilder.AddColumn<int>(
                name: "MirrorState",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "int",
                nullable: false,
                defaultValue: 0,
                comment: "Whether the file copy of this media matches this row (system wikis only).")
                .Annotation("Relational:ColumnOrder", 18);

            migrationBuilder.AddColumn<Guid>(
                name: "WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: true,
                comment: "FK to the owning wiki for wiki-wide media; null for page-scoped media.")
                .Annotation("Relational:ColumnOrder", 13);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiAcls",
                type: "uniqueidentifier",
                nullable: true,
                comment: "FK to the this grant applies to, when the grant is page-scoped. null when the grant is wiki-wide.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "FK to the this grant applies to, when the grant is page-scoped. null when the grant is wiki-wide.")
                .Annotation("Relational:ColumnOrder", 15)
                .OldAnnotation("Relational:ColumnOrder", 14);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiFK",
                schema: "wikis_wikis",
                table: "WikiAcls",
                type: "uniqueidentifier",
                nullable: true,
                comment: "FK to the root this grant applies to, when the grant is wiki-wide or namespace-scoped. null when the grant is page-scoped.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "FK to the root this grant applies to, when the grant is wiki-wide. null when the grant is page-scoped.")
                .Annotation("Relational:ColumnOrder", 14)
                .OldAnnotation("Relational:ColumnOrder", 13);

            migrationBuilder.AddColumn<string>(
                name: "PathPrefix",
                schema: "wikis_wikis",
                table: "WikiAcls",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true,
                comment: "The namespace (path prefix) this grant applies to within : the page at exactly this path and every page beneath it. null for a whole-wiki or page-scoped grant. Stored normalised, without leading or trailing separators.")
                .Annotation("Relational:ColumnOrder", 13);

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

            migrationBuilder.CreateIndex(
                name: "UX_Wiki_SubjectKind_SubjectId_Key_CultureCode",
                schema: "wikis_wikis",
                table: "Wikis",
                columns: new[] { "SubjectKind", "SubjectId", "Key", "CultureCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiMedia_WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "WikiFK");

            migrationBuilder.AddCheckConstraint(
                name: "CK_WikiMedia_ExactlyOneOwner",
                schema: "wikis_wikis",
                table: "WikiMedia",
                sql: "([WikiPageFK] IS NOT NULL AND [WikiFK] IS NULL) OR ([WikiPageFK] IS NULL AND [WikiFK] IS NOT NULL)");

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

            migrationBuilder.AddForeignKey(
                name: "FK_WikiMedia_Wikis_WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                column: "WikiFK",
                principalSchema: "wikis_wikis",
                principalTable: "Wikis",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_WikiMedia_Wikis_WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia");

            migrationBuilder.DropTable(
                name: "WikiPageDrafts",
                schema: "wikis_wikis");

            migrationBuilder.DropIndex(
                name: "UX_Wiki_SubjectKind_SubjectId_Key_CultureCode",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropIndex(
                name: "IX_WikiMedia_WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia");

            migrationBuilder.DropCheckConstraint(
                name: "CK_WikiMedia_ExactlyOneOwner",
                schema: "wikis_wikis",
                table: "WikiMedia");

            migrationBuilder.DropColumn(
                name: "CultureCode",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "IsSystemContent",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "ReleaseMode",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "RequiresReview",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "SubjectId",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "SubjectKind",
                schema: "wikis_wikis",
                table: "Wikis");

            migrationBuilder.DropColumn(
                name: "Body",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "ContentFormatKey",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "ContentHash",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "LifecycleState",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "MirrorState",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "MirrorVerifiedOnUtc",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "ReleasedOnUtc",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "SeedHash",
                schema: "wikis_wikis",
                table: "WikiPages");

            migrationBuilder.DropColumn(
                name: "MirrorState",
                schema: "wikis_wikis",
                table: "WikiMedia");

            migrationBuilder.DropColumn(
                name: "WikiFK",
                schema: "wikis_wikis",
                table: "WikiMedia");

            migrationBuilder.DropColumn(
                name: "PathPrefix",
                schema: "wikis_wikis",
                table: "WikiAcls");

            migrationBuilder.RenameIndex(
                name: "IX_Wiki_Key",
                schema: "wikis_wikis",
                table: "Wikis",
                newName: "IX_Wikis_Key");

            migrationBuilder.RenameIndex(
                name: "UX_WikiPage_WikiFK_Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                newName: "IX_WikiPages_WikiFK_Path");

            migrationBuilder.RenameIndex(
                name: "IX_WikiPage_WikiFK_Slug",
                schema: "wikis_wikis",
                table: "WikiPages",
                newName: "IX_WikiPages_WikiFK_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_WikiPage_Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                newName: "IX_WikiPages_Path");

            migrationBuilder.AlterTable(
                name: "WikiTemplates",
                schema: "wikis_wikis",
                comment: "A WikiTemplate is a reusable page scaffold (ADR-018C, build-plan Phase D step 15). It defines the shape a new page should start from — an ordered set of blocks (headings + authoring guidance) — and the structural expectations a page is later linted against (advisory by default, never blocking). Templates are themselves authored as pages (\"templates-as-pages\") under the conventional _templates/ namespace, so the same versioning, ACL, and rendering machinery applies to a template as to any page. This row is the structured, queryable projection of that template: the body prose lives in a blob like any page, while the section contract and binding live here so scaffolding and lint can reason about structure without re-parsing prose.",
                oldComment: "A WikiTemplate is a reusable page scaffold (ADR-018C, build-plan Phase D step 15). It defines the shape a new page should start from — an ordered set of blocks (headings + authoring guidance) — and the structural expectations a page is later linted against (advisory by default, never blocking). Templates are themselves authored as pages (\"templates-as-pages\") under the conventional _templates/ namespace, so the same versioning, ACL, and rendering machinery applies to a template as to any page. This row is the structured, queryable projection of that template: the body prose lives in an ordinary page body, while the section contract and binding live here so scaffolding and lint can reason about structure without re-parsing prose.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiTemplatesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiTemplatesHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "Wikis",
                schema: "wikis_wikis",
                comment: "A Wiki is a single, independently mountable wiki root (a \"space\"). It is the top of the page tree: every belongs to exactly one Wiki, and the is the stable mount key (the namespace segment used in wiki:{key}:{slug} cross-links and in routing). Multiple wikis can co-exist on the platform (per ADR-018H multi-root), so domain-neutral key + title + description is all that is modelled here; everything richer hangs off the pages.",
                oldComment: "A Wiki is one wiki owned by one subject (a person, a project, the App or a module), in one language.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikisHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikisHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "WikiPages",
                schema: "wikis_wikis",
                comment: "A WikiPage is the stable identity of a page within a . It is deliberately thin: it owns the addressing (the canonical ) and points at the current published version, but it carries no body text. All body content is immutable and lives in rows (ADR-018 immutable-blob invariant), so \"editing a page\" never mutates this row's content — it appends a new version and repoints . Addressing is DokuWiki-style: is the source of truth (prefix = namespace, last segment = leaf). is the derived leaf and is an optional, non-authoritative explicit parent link — ancestry and children are derived from the path.",
                oldComment: "A WikiPage is one page of a : its address, its live (released) text and its publishing state.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPagesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiPagesHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "WikiMedia",
                schema: "wikis_wikis",
                comment: "A media asset that lives in the vicinity of a (images, diagrams, baked badge images, draw.io SVG, etc.). Like page bodies, media is an immutable blob (ADR-018): \"replace\" means a new and a repoint, never an in-place mutation. This row is the addressable, ACL-able handle for the blob; the bytes themselves are held by the object store via Sys.Infrastructure.Media.",
                oldComment: "A WikiMedia row is an immutable handle to a media blob (an image, a draw.io source, a draw.io render) that belongs either to one page or to the whole wiki.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiMediaHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiMediaHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterTable(
                name: "WikiAcls",
                schema: "wikis_wikis",
                comment: "An access-control entry binding a principal to a permission on a wiki scope, following the framework's share-based access pattern (a TenantId-per-row model is an explicit anti-pattern here). Access is granted by issuing WikiAcl rows to principals rather than by owning a tenant. The / pair identifies who the grant is for (User, Group, Workspace, or Everyone). Exactly one scope FK is populated: an ACL applies either to a whole () or to a single (); the page-level grant is the more specific override. Every resolver applies the reader's grants and must never act as an existence/content oracle for content the reader cannot see.",
                oldComment: "An access-control entry binding a principal to a permission on a wiki scope, following the framework's share-based access pattern (a TenantId-per-row model is an explicit anti-pattern here).")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiAclsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime")
                .OldAnnotation("SqlServer:IsTemporal", true)
                .OldAnnotation("SqlServer:TemporalHistoryTableName", "WikiAclsHistory")
                .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiId",
                schema: "wikis_wikis",
                table: "WikiTemplateBindings",
                type: "uniqueidentifier",
                nullable: false,
                comment: "Id of the owning root the binding lives in. Deliberately a non-navigable aggregate id (no Wiki navigation): the binding already cascades from its (which is itself owned by the wiki), so adding a second direct Wiki -> Binding cascade would create multiple cascade paths that SQL Server rejects. This scalar is kept purely as a denormalised scope/query key, mirroring the WikiPage.CurrentVersionId \"plain id to avoid a cycle\" precedent.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "Id of the owning root the binding lives in. Deliberately a non-navigable aggregate id (no Wiki navigation): the binding already cascades from its (which is itself owned by the wiki), so adding a second direct Wiki -> Binding cascade would create multiple cascade paths that SQL Server rejects. This scalar is kept purely as a denormalised scope/query key, following the \"plain id to avoid a cycle\" precedent.");

            migrationBuilder.AddColumn<Guid>(
                name: "OwnerWorkspaceId",
                schema: "wikis_wikis",
                table: "Wikis",
                type: "uniqueidentifier",
                nullable: true,
                comment: "Opaque identifier for the related Owner Workspace aggregate.")
                .Annotation("Relational:ColumnOrder", 14);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiFK",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "uniqueidentifier",
                nullable: false,
                comment: "FK to the owning root. Navigable, so the suffix is FK, not Id.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "FK to the owning .");

            migrationBuilder.AlterColumn<string>(
                name: "Slug",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The derived last segment (leaf) of , unique within its . Retained for routing and wiki:{key}:{slug} cross-links; it is computed from and is not an independent authority.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The derived last segment of ; not an independent authority.");

            migrationBuilder.AlterColumn<string>(
                name: "Path",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The canonical, full namespace path of this page within its (e.g. engineering/onboarding/setup), unique within the wiki root. This is the single source of truth for addressing (DokuWiki-style): the prefix up to the last / is the \"namespace\" and the final segment is the leaf. There is no separate namespace entity. is merely the derived last segment of this path. Path is canonical and may itself be non-URL-safe; the render layer is responsible for URL-mangling it for safe links and copy. Full-text/prefix search runs against this field.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The canonical full path of this page within its wiki (for example engineering/onboarding/setup), unique within the wiki.");

            migrationBuilder.AddColumn<Guid>(
                name: "CurrentVersionId",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "uniqueidentifier",
                nullable: true,
                comment: "Opaque identifier for the related Current Version aggregate.")
                .Annotation("Relational:ColumnOrder", 16);

            migrationBuilder.AddColumn<Guid>(
                name: "ParentWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPages",
                type: "uniqueidentifier",
                nullable: true,
                comment: "Optional FK to a parent . Non-authoritative for addressing. Ancestry is derived from (split on /); this column is retained only as an optional explicit parent link and is null for a top-level page. A page whose path-parent does not yet exist is valid (DokuWiki-style): navigating there yields a blank page that is an invitation to create it.");

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                comment: "FK to the owning this media is attached to. Navigable, so the suffix is FK, not Id.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "FK to the owning page for page-scoped media; null for wiki-wide media.")
                .OldAnnotation("Relational:ColumnOrder", 12);

            migrationBuilder.AlterColumn<Guid>(
                name: "SourceMediaFK",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: true,
                comment: "Optional self-referential FK to the source media artifact this row was rendered from, used for the draw.io two-artifact pair (ADR-018, §10 of the body-storage implementation note). On a render artifact (e.g. a flattened image/svg+xml, see ) this points at the editable source artifact (e.g. the application/vnd.jgraph.mxfile, see ) the editor reopens for edit. On a source artifact (or any plain media) this is null. Navigable, so the suffix is FK, not Id. Keeping both artifacts as rows preserves a single ACL surface, a single immutable-blob lifecycle, and a single storage path derivation for the diagram pair.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "For a draw.io render, the id of its editable source row; otherwise null.")
                .Annotation("Relational:ColumnOrder", 15)
                .OldAnnotation("Relational:ColumnOrder", 14);

            migrationBuilder.AlterColumn<string>(
                name: "MediaType",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The IANA media (MIME) type of the blob, e.g. image/png or image/svg+xml.",
                oldClrType: typeof(string),
                oldType: "nvarchar(256)",
                oldMaxLength: 256,
                oldComment: "The IANA media type of the blob, for example image/png.")
                .Annotation("Relational:ColumnOrder", 13)
                .OldAnnotation("Relational:ColumnOrder", 16);

            migrationBuilder.AlterColumn<string>(
                name: "ContentHash",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: false,
                comment: "The content hash of the media blob, used for drift detection and to support re-verification of baked endorsement badges (ADR-018M).",
                oldClrType: typeof(string),
                oldType: "nvarchar(64)",
                oldMaxLength: 64,
                oldComment: "SHA-256 of the blob bytes (lower-case hex), the integrity anchor.")
                .Annotation("Relational:ColumnOrder", 14)
                .OldAnnotation("Relational:ColumnOrder", 17);

            migrationBuilder.AlterColumn<Guid>(
                name: "BlobId",
                schema: "wikis_wikis",
                table: "WikiMedia",
                type: "uniqueidentifier",
                nullable: false,
                comment: "Identifier of the immutable object-store blob holding the media bytes.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldComment: "Identifier of the immutable blob in the object store.")
                .Annotation("Relational:ColumnOrder", 12)
                .OldAnnotation("Relational:ColumnOrder", 15);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiPageFK",
                schema: "wikis_wikis",
                table: "WikiAcls",
                type: "uniqueidentifier",
                nullable: true,
                comment: "FK to the this grant applies to, when the grant is page-scoped. null when the grant is wiki-wide.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "FK to the this grant applies to, when the grant is page-scoped. null when the grant is wiki-wide.")
                .Annotation("Relational:ColumnOrder", 14)
                .OldAnnotation("Relational:ColumnOrder", 15);

            migrationBuilder.AlterColumn<Guid>(
                name: "WikiFK",
                schema: "wikis_wikis",
                table: "WikiAcls",
                type: "uniqueidentifier",
                nullable: true,
                comment: "FK to the root this grant applies to, when the grant is wiki-wide. null when the grant is page-scoped.",
                oldClrType: typeof(Guid),
                oldType: "uniqueidentifier",
                oldNullable: true,
                oldComment: "FK to the root this grant applies to, when the grant is wiki-wide or namespace-scoped. null when the grant is page-scoped.")
                .Annotation("Relational:ColumnOrder", 13)
                .OldAnnotation("Relational:ColumnOrder", 14);

            migrationBuilder.CreateTable(
                name: "WikiPageVersions",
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
                    WikiPageFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the owning . Navigable, so the suffix is FK, not Id."),
                    VersionNumber = table.Column<int>(type: "int", nullable: false, comment: "Monotonic version number within the page (1-based). Combined with it uniquely identifies a revision."),
                    BodyBlobId = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "The sink-agnostic body locator for this version's raw body bytes (ADR-018N §2.6). Its concrete meaning depends on the active body sink: the PK of the WikiPageVersionBody satellite row (Database sink), the object-store blob id (ObjectStore sink), or a deterministic handle from which the content-repo file path is derived (FileSystem sink). Replacing content means a new locator on a new version row, never a mutation of an existing one."),
                    ContentHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The content hash of the body. Computed identically across every body sink so a mirrored copy can be verified equal; used for staleness/drift detection and as the subject a verifiable endorsement (ADR-018M) is pinned to."),
                    ContentFormatKey = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false, comment: "The declared content format of the body (e.g. markdown), per the ADR-018E content-format DSL. Stored as a key so the parser-selection seam can resolve the right parser without a hard enum dependency at this layer."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Page Version record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Page Version record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiPageVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiPageVersions_WikiPages_WikiPageFK",
                        column: x => x.WikiPageFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPages",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "An immutable snapshot of a 's content at a point in time. This is the heart of the ADR-018 immutability invariant: a version is never edited in place. \"Editing\" appends a new WikiPageVersion and repoints . The body itself is not stored inline; is the sink-agnostic body locator (ADR-018N §2.6) addressing the version's raw body bytes in whichever body-storage sink is configured — a WikiPageVersionBody satellite row (Database sink), an immutable object-store blob (ObjectStore sink), or an external content-repo file (FileSystem sink). is the sink-independent content hash of those bytes and is what an Open-Badges / VC endorsement (ADR-018M) pins to, so a badge can be proven to be \"for this exact version\" regardless of where the bytes physically live.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPageVersionsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateTable(
                name: "WikiPageVersionBodies",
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
                    WikiPageVersionFK = table.Column<Guid>(type: "uniqueidentifier", nullable: false, comment: "FK to the owning (1:1). Under the Database sink this also equals the version's body locator (BodyBlobId), so the body can be fetched directly from the version's stored locator without a second lookup key. Navigable, so the suffix is FK, not Id."),
                    Body = table.Column<string>(type: "nvarchar(max)", nullable: false, comment: "The raw text body of the version, in the format declared by the version's ContentFormatKey (ADR-018E). Stored as unbounded Unicode text so it is full-text indexable in place."),
                    SysEndTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys End Time value for the Wiki Page Version Body record.")
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    SysStartTime = table.Column<DateTime>(type: "datetime2", nullable: false, comment: "Stores the Sys Start Time value for the Wiki Page Version Body record.")
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WikiPageVersionBodies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WikiPageVersionBodies_WikiPageVersions_WikiPageVersionFK",
                        column: x => x.WikiPageVersionFK,
                        principalSchema: "wikis_wikis",
                        principalTable: "WikiPageVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "The bytes-bearing satellite row for the Database body storage sink (ADR-018N §2.2, Seam 1). It holds the raw text body of exactly one , 1:1, via a foreign key into the version — it never alters the core row, in keeping with the ADR-018 §2.7 additive-tables seam.")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "WikiPageVersionBodiesHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "wikis_wikis")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "SysEndTime")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "SysStartTime");

            migrationBuilder.CreateIndex(
                name: "IX_Wiki_OwnerWorkspaceId",
                schema: "wikis_wikis",
                table: "Wikis",
                column: "OwnerWorkspaceId");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPage_CurrentVersionId",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "CurrentVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPages_ParentWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "ParentWikiPageFK");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageVersionBodies_Id",
                schema: "wikis_wikis",
                table: "WikiPageVersionBodies",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageVersionBodies_RecordState",
                schema: "wikis_wikis",
                table: "WikiPageVersionBodies",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageVersionBodies_WikiPageVersionFK",
                schema: "wikis_wikis",
                table: "WikiPageVersionBodies",
                column: "WikiPageVersionFK",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageVersions_Id",
                schema: "wikis_wikis",
                table: "WikiPageVersions",
                column: "Id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageVersions_RecordState",
                schema: "wikis_wikis",
                table: "WikiPageVersions",
                column: "RecordState");

            migrationBuilder.CreateIndex(
                name: "IX_WikiPageVersions_WikiPageFK_VersionNumber",
                schema: "wikis_wikis",
                table: "WikiPageVersions",
                columns: new[] { "WikiPageFK", "VersionNumber" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_WikiPages_WikiPages_ParentWikiPageFK",
                schema: "wikis_wikis",
                table: "WikiPages",
                column: "ParentWikiPageFK",
                principalSchema: "wikis_wikis",
                principalTable: "WikiPages",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
