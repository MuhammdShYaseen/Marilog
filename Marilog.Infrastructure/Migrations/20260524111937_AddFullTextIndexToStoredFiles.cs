using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marilog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddFullTextIndexToStoredFiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Only where the engine has full-text search: not LocalDB (Marilog Personal),
            // not a SQL Server installed without it (e.g. the Docker image).
            // EXEC(...): the full-text statements are never compiled where they can't run.
            // The catalog is created here if missing (a fresh install has none).
            migrationBuilder.Sql(@"
        IF ISNULL(CAST(SERVERPROPERTY('IsLocalDB') AS int), 0) = 0
           AND FULLTEXTSERVICEPROPERTY('IsFullTextInstalled') = 1
        BEGIN
            IF NOT EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'StoredFilesCatalog')
                EXEC(N'CREATE FULLTEXT CATALOG StoredFilesCatalog;');

            EXEC(N'CREATE FULLTEXT INDEX ON StoredFiles(Content)
                   KEY INDEX PK_StoredFiles
                   ON StoredFilesCatalog
                   WITH CHANGE_TRACKING AUTO;');
        END
    ", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
        IF EXISTS (SELECT 1 FROM sys.fulltext_indexes WHERE object_id = OBJECT_ID(N'StoredFiles'))
            EXEC(N'DROP FULLTEXT INDEX ON StoredFiles;');

        IF EXISTS (SELECT 1 FROM sys.fulltext_catalogs WHERE name = N'StoredFilesCatalog')
            EXEC(N'DROP FULLTEXT CATALOG StoredFilesCatalog;');
    ", suppressTransaction: true);
        }
    }
}