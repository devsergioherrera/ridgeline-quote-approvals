using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ridgeline.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CUSTOMER",
                columns: table => new
                {
                    ID = table.Column<string>(type: "TEXT", nullable: false),
                    NAME = table.Column<string>(type: "TEXT", nullable: false),
                    REGION = table.Column<string>(type: "TEXT", nullable: false),
                    PRICING_TIER = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CUSTOMER", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ERP_EXPORT",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    EXPORTED_AT = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SYNCED_AT = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ERP_EXPORT", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "PRODUCT",
                columns: table => new
                {
                    PART_NUMBER = table.Column<string>(type: "TEXT", nullable: false),
                    DESCRIPTION = table.Column<string>(type: "TEXT", nullable: false),
                    UNIT = table.Column<string>(type: "TEXT", nullable: false),
                    LIST_PRICE = table.Column<decimal>(type: "TEXT", nullable: false),
                    IS_ACTIVE = table.Column<bool>(type: "INTEGER", nullable: false),
                    REPLACED_BY = table.Column<string>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PRODUCT", x => x.PART_NUMBER);
                });

            migrationBuilder.CreateTable(
                name: "RULE",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    NAME = table.Column<string>(type: "TEXT", nullable: false),
                    KIND = table.Column<string>(type: "TEXT", nullable: false),
                    PRIORITY = table.Column<int>(type: "INTEGER", nullable: false),
                    REQUIRED_ROLE = table.Column<string>(type: "TEXT", nullable: true),
                    FLAG_KIND = table.Column<string>(type: "TEXT", nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RULE", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "USER",
                columns: table => new
                {
                    ID = table.Column<string>(type: "TEXT", nullable: false),
                    NAME = table.Column<string>(type: "TEXT", nullable: false),
                    ROLE = table.Column<string>(type: "TEXT", nullable: false),
                    REGION = table.Column<string>(type: "TEXT", nullable: false),
                    BACKUP_ID = table.Column<string>(type: "TEXT", nullable: true),
                    OUT_OF_OFFICE_FROM = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    OUT_OF_OFFICE_TO = table.Column<DateOnly>(type: "TEXT", nullable: true),
                    IS_ACTIVE = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_USER", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "CONTRACT_PRICE",
                columns: table => new
                {
                    CUSTOMER_ID = table.Column<string>(type: "TEXT", nullable: false),
                    PART_NUMBER = table.Column<string>(type: "TEXT", nullable: false),
                    VALID_FROM = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PRICE = table.Column<decimal>(type: "TEXT", nullable: false),
                    VALID_TO = table.Column<DateOnly>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CONTRACT_PRICE", x => new { x.CUSTOMER_ID, x.PART_NUMBER, x.VALID_FROM });
                    table.ForeignKey(
                        name: "FK_CONTRACT_PRICE_CUSTOMER",
                        column: x => x.CUSTOMER_ID,
                        principalTable: "CUSTOMER",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CONTRACT_PRICE_PRODUCT",
                        column: x => x.PART_NUMBER,
                        principalTable: "PRODUCT",
                        principalColumn: "PART_NUMBER",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "QUOTE",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "TEXT", nullable: false),
                    DRAFT_ID = table.Column<string>(type: "TEXT", nullable: false),
                    RFQ_ID = table.Column<string>(type: "TEXT", nullable: false),
                    CUSTOMER_ID = table.Column<string>(type: "TEXT", nullable: false),
                    PREPARED_BY = table.Column<string>(type: "TEXT", nullable: false),
                    PROPOSED_DISCOUNT_PCT = table.Column<decimal>(type: "TEXT", nullable: false),
                    FINGERPRINT = table.Column<string>(type: "TEXT", nullable: false),
                    DRAFT_CREATED_AT = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RECEIVED_AT = table.Column<DateTime>(type: "TEXT", nullable: false),
                    COMPLETED_AT = table.Column<DateTime>(type: "TEXT", nullable: true),
                    STATUS = table.Column<string>(type: "TEXT", nullable: false),
                    LIST_TOTAL = table.Column<decimal>(type: "TEXT", nullable: true),
                    NET_TOTAL = table.Column<decimal>(type: "TEXT", nullable: true),
                    REQUIRED_ROLE = table.Column<string>(type: "TEXT", nullable: true),
                    APPROVER_ID = table.Column<string>(type: "TEXT", nullable: true),
                    RULE_ID = table.Column<int>(type: "INTEGER", nullable: true),
                    DUPLICATE_OF = table.Column<string>(type: "TEXT", nullable: true),
                    VERSION = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QUOTE", x => x.ID);
                    table.ForeignKey(
                        name: "FK_QUOTE_RULE",
                        column: x => x.RULE_ID,
                        principalTable: "RULE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RULE_CONDITION",
                columns: table => new
                {
                    ID = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    METRIC = table.Column<string>(type: "TEXT", nullable: false),
                    COMPARISON = table.Column<string>(type: "TEXT", nullable: false),
                    VALUE = table.Column<decimal>(type: "TEXT", nullable: false),
                    RULE_ID = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RULE_CONDITION", x => x.ID);
                    table.ForeignKey(
                        name: "FK_RULE_CONDITION_RULE",
                        column: x => x.RULE_ID,
                        principalTable: "RULE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "APPROVAL_STEP",
                columns: table => new
                {
                    ID = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KIND = table.Column<string>(type: "TEXT", nullable: false),
                    ASSIGNED_TO = table.Column<string>(type: "TEXT", nullable: true),
                    RULE_ID = table.Column<int>(type: "INTEGER", nullable: true),
                    CREATED_AT = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DECISION = table.Column<string>(type: "TEXT", nullable: false),
                    DECIDED_BY = table.Column<string>(type: "TEXT", nullable: true),
                    DECIDED_AT = table.Column<DateTime>(type: "TEXT", nullable: true),
                    NOTE = table.Column<string>(type: "TEXT", nullable: true),
                    QUOTE_ID = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_APPROVAL_STEP", x => x.ID);
                    table.ForeignKey(
                        name: "FK_APPROVAL_STEP_ASSIGNED_USER",
                        column: x => x.ASSIGNED_TO,
                        principalTable: "USER",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APPROVAL_STEP_DECIDING_USER",
                        column: x => x.DECIDED_BY,
                        principalTable: "USER",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_APPROVAL_STEP_QUOTE",
                        column: x => x.QUOTE_ID,
                        principalTable: "QUOTE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_APPROVAL_STEP_RULE",
                        column: x => x.RULE_ID,
                        principalTable: "RULE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "AUDIT_ENTRY",
                columns: table => new
                {
                    ID = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    OCCURRED_AT = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ACTOR_ID = table.Column<string>(type: "TEXT", nullable: true),
                    ENTITY_TYPE = table.Column<string>(type: "TEXT", nullable: false),
                    ENTITY_KEY = table.Column<string>(type: "TEXT", nullable: false),
                    ACTION = table.Column<string>(type: "TEXT", nullable: false),
                    STATUS_BEFORE = table.Column<string>(type: "TEXT", nullable: true),
                    STATUS_AFTER = table.Column<string>(type: "TEXT", nullable: true),
                    FIELD = table.Column<string>(type: "TEXT", nullable: true),
                    VALUE_BEFORE = table.Column<string>(type: "TEXT", nullable: true),
                    VALUE_AFTER = table.Column<string>(type: "TEXT", nullable: true),
                    DETAIL = table.Column<string>(type: "TEXT", nullable: true),
                    QUOTE_ID = table.Column<Guid>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AUDIT_ENTRY", x => x.ID);
                    table.ForeignKey(
                        name: "FK_AUDIT_ENTRY_QUOTE",
                        column: x => x.QUOTE_ID,
                        principalTable: "QUOTE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AUDIT_ENTRY_USER",
                        column: x => x.ACTOR_ID,
                        principalTable: "USER",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "QUOTE_LINE",
                columns: table => new
                {
                    ID = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    LINE_NUMBER = table.Column<int>(type: "INTEGER", nullable: false),
                    PART_NUMBER = table.Column<string>(type: "TEXT", nullable: false),
                    DESCRIPTION = table.Column<string>(type: "TEXT", nullable: false),
                    QUANTITY = table.Column<int>(type: "INTEGER", nullable: false),
                    UNIT = table.Column<string>(type: "TEXT", nullable: false),
                    EXTRACTION_CONFIDENCE = table.Column<decimal>(type: "TEXT", nullable: false),
                    LIST_PRICE = table.Column<decimal>(type: "TEXT", nullable: true),
                    UNIT_PRICE = table.Column<decimal>(type: "TEXT", nullable: true),
                    PRICE_SOURCE = table.Column<string>(type: "TEXT", nullable: false),
                    STOCK_STATUS = table.Column<string>(type: "TEXT", nullable: false),
                    STOCK_TOTAL = table.Column<int>(type: "INTEGER", nullable: true),
                    STOCK_AS_OF = table.Column<DateTime>(type: "TEXT", nullable: true),
                    QUOTE_ID = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QUOTE_LINE", x => x.ID);
                    table.ForeignKey(
                        name: "FK_QUOTE_LINE_QUOTE",
                        column: x => x.QUOTE_ID,
                        principalTable: "QUOTE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "REVIEW_FLAG",
                columns: table => new
                {
                    ID = table.Column<long>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KIND = table.Column<string>(type: "TEXT", nullable: false),
                    LINE_NUMBER = table.Column<int>(type: "INTEGER", nullable: true),
                    REASON = table.Column<string>(type: "TEXT", nullable: false),
                    RULE_ID = table.Column<int>(type: "INTEGER", nullable: true),
                    RAISED_AT = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RESOLVED_BY = table.Column<string>(type: "TEXT", nullable: true),
                    RESOLVED_AT = table.Column<DateTime>(type: "TEXT", nullable: true),
                    QUOTE_ID = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_REVIEW_FLAG", x => x.ID);
                    table.ForeignKey(
                        name: "FK_REVIEW_FLAG_QUOTE",
                        column: x => x.QUOTE_ID,
                        principalTable: "QUOTE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_REVIEW_FLAG_RULE",
                        column: x => x.RULE_ID,
                        principalTable: "RULE",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_STEP_ASSIGNED_TO",
                table: "APPROVAL_STEP",
                column: "ASSIGNED_TO");

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_STEP_DECIDED_BY",
                table: "APPROVAL_STEP",
                column: "DECIDED_BY");

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_STEP_QUOTE_ID",
                table: "APPROVAL_STEP",
                column: "QUOTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_APPROVAL_STEP_RULE_ID",
                table: "APPROVAL_STEP",
                column: "RULE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_ENTRY_ACTOR_ID",
                table: "AUDIT_ENTRY",
                column: "ACTOR_ID");

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_ENTRY_ENTITY",
                table: "AUDIT_ENTRY",
                columns: new[] { "ENTITY_TYPE", "ENTITY_KEY" });

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_ENTRY_OCCURRED_AT",
                table: "AUDIT_ENTRY",
                column: "OCCURRED_AT");

            migrationBuilder.CreateIndex(
                name: "IX_AUDIT_ENTRY_QUOTE_ID",
                table: "AUDIT_ENTRY",
                column: "QUOTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_CONTRACT_PRICE_PART_NUMBER",
                table: "CONTRACT_PRICE",
                column: "PART_NUMBER");

            migrationBuilder.CreateIndex(
                name: "UQ_ERP_EXPORT_EXPORTED_AT",
                table: "ERP_EXPORT",
                column: "EXPORTED_AT",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QUOTE_FINGERPRINT",
                table: "QUOTE",
                column: "FINGERPRINT");

            migrationBuilder.CreateIndex(
                name: "IX_QUOTE_RULE_ID",
                table: "QUOTE",
                column: "RULE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_QUOTE_STATUS",
                table: "QUOTE",
                column: "STATUS");

            migrationBuilder.CreateIndex(
                name: "UQ_QUOTE_DRAFT_ID",
                table: "QUOTE",
                column: "DRAFT_ID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_QUOTE_LINE_QUOTE_ID",
                table: "QUOTE_LINE",
                column: "QUOTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_REVIEW_FLAG_QUOTE_ID",
                table: "REVIEW_FLAG",
                column: "QUOTE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_REVIEW_FLAG_RULE_ID",
                table: "REVIEW_FLAG",
                column: "RULE_ID");

            migrationBuilder.CreateIndex(
                name: "IX_RULE_CONDITION_RULE_ID",
                table: "RULE_CONDITION",
                column: "RULE_ID");

            // The audit history is append-only, even for someone with direct access to the database.
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_AUDIT_ENTRY_NO_UPDATE BEFORE UPDATE ON AUDIT_ENTRY
                BEGIN SELECT RAISE(ABORT, 'AUDIT_ENTRY is append-only'); END;
                """);
            migrationBuilder.Sql("""
                CREATE TRIGGER TR_AUDIT_ENTRY_NO_DELETE BEFORE DELETE ON AUDIT_ENTRY
                BEGIN SELECT RAISE(ABORT, 'AUDIT_ENTRY is append-only'); END;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "APPROVAL_STEP");

            migrationBuilder.DropTable(
                name: "AUDIT_ENTRY");

            migrationBuilder.DropTable(
                name: "CONTRACT_PRICE");

            migrationBuilder.DropTable(
                name: "ERP_EXPORT");

            migrationBuilder.DropTable(
                name: "QUOTE_LINE");

            migrationBuilder.DropTable(
                name: "REVIEW_FLAG");

            migrationBuilder.DropTable(
                name: "RULE_CONDITION");

            migrationBuilder.DropTable(
                name: "USER");

            migrationBuilder.DropTable(
                name: "CUSTOMER");

            migrationBuilder.DropTable(
                name: "PRODUCT");

            migrationBuilder.DropTable(
                name: "QUOTE");

            migrationBuilder.DropTable(
                name: "RULE");
        }
    }
}
