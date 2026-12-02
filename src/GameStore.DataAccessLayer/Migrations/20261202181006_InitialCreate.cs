using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace GameStore.DataAccessLayer.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "bank_accounts",
                columns: table => new
                {
                    account_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    owner_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    balance = table.Column<decimal>(type: "numeric(12,2)", nullable: false, defaultValue: 0m),
                    is_frozen = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_accounts", x => x.account_no);
                    table.CheckConstraint("ck_bank_accounts_balance", "balance >= 0");
                });

            migrationBuilder.CreateTable(
                name: "genres",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_genres", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "sellers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sellers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "bank_transactions",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    account_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    type = table.Column<short>(type: "smallint", nullable: false),
                    amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_bank_transactions", x => x.id);
                    table.CheckConstraint("ck_bank_transactions_amount", "amount > 0");
                    table.ForeignKey(
                        name: "FK_bank_transactions_bank_accounts_account_no",
                        column: x => x.account_no,
                        principalTable: "bank_accounts",
                        principalColumn: "account_no",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    display_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    bank_account_no = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customers", x => x.id);
                    table.ForeignKey(
                        name: "FK_customers_bank_accounts_bank_account_no",
                        column: x => x.bank_account_no,
                        principalTable: "bank_accounts",
                        principalColumn: "account_no",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "games",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    seller_id = table.Column<int>(type: "integer", nullable: false),
                    title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    status = table.Column<short>(type: "smallint", nullable: false, defaultValue: (short)0),
                    release_date = table.Column<DateOnly>(type: "date", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_games", x => x.id);
                    table.CheckConstraint("ck_games_price", "price > 0");
                    table.ForeignKey(
                        name: "FK_games_sellers_seller_id",
                        column: x => x.seller_id,
                        principalTable: "sellers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_interests",
                columns: table => new
                {
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    genre_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_interests", x => new { x.customer_id, x.genre_id });
                    table.ForeignKey(
                        name: "FK_customer_interests_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_customer_interests_genres_genre_id",
                        column: x => x.genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "orders",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    ordered_at = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    total_amount = table.Column<decimal>(type: "numeric(12,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_orders", x => x.id);
                    table.CheckConstraint("ck_orders_total_amount", "total_amount > 0");
                    table.ForeignKey(
                        name: "FK_orders_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "game_genres",
                columns: table => new
                {
                    game_id = table.Column<int>(type: "integer", nullable: false),
                    genre_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_genres", x => new { x.game_id, x.genre_id });
                    table.ForeignKey(
                        name: "FK_game_genres_games_game_id",
                        column: x => x.game_id,
                        principalTable: "games",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_game_genres_genres_genre_id",
                        column: x => x.genre_id,
                        principalTable: "genres",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "order_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_id = table.Column<int>(type: "integer", nullable: false),
                    game_id = table.Column<int>(type: "integer", nullable: false),
                    unit_price = table.Column<decimal>(type: "numeric(12,2)", nullable: false),
                    refunded_at = table.Column<DateTime>(type: "timestamptz", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_order_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_order_items_games_game_id",
                        column: x => x.game_id,
                        principalTable: "games",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_order_items_orders_order_id",
                        column: x => x.order_id,
                        principalTable: "orders",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "game_list_entries",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    customer_id = table.Column<int>(type: "integer", nullable: false),
                    game_id = table.Column<int>(type: "integer", nullable: false),
                    order_item_id = table.Column<int>(type: "integer", nullable: false),
                    added_at = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    playtime_minutes = table.Column<int>(type: "integer", nullable: false, defaultValue: 0)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_game_list_entries", x => x.id);
                    table.CheckConstraint("ck_game_list_entries_playtime", "playtime_minutes >= 0");
                    table.ForeignKey(
                        name: "FK_game_list_entries_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_game_list_entries_games_game_id",
                        column: x => x.game_id,
                        principalTable: "games",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_game_list_entries_order_items_order_item_id",
                        column: x => x.order_item_id,
                        principalTable: "order_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "refund_requests",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    order_item_id = table.Column<int>(type: "integer", nullable: false),
                    requested_at = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    playtime_minutes = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<short>(type: "smallint", nullable: false),
                    decision_note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refund_requests", x => x.id);
                    table.ForeignKey(
                        name: "FK_refund_requests_order_items_order_item_id",
                        column: x => x.order_item_id,
                        principalTable: "order_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "bank_accounts",
                columns: new[] { "account_no", "balance", "owner_name" },
                values: new object[,]
                {
                    { "123-4-56789-0", 20000.00m, "Somchai Jaidee" },
                    { "234-5-67890-1", 50.00m, "Malee Sukjai" }
                });

            migrationBuilder.InsertData(
                table: "bank_accounts",
                columns: new[] { "account_no", "balance", "is_frozen", "owner_name" },
                values: new object[] { "345-6-78901-2", 5000.00m, true, "Preecha Rungrueang" });

            migrationBuilder.InsertData(
                table: "genres",
                columns: new[] { "id", "name" },
                values: new object[,]
                {
                    { 1, "Action" },
                    { 2, "RPG" },
                    { 3, "Strategy" },
                    { 4, "Puzzle" },
                    { 5, "Simulation" },
                    { 6, "Adventure" },
                    { 7, "Racing" },
                    { 8, "Horror" }
                });

            migrationBuilder.InsertData(
                table: "sellers",
                columns: new[] { "id", "created_at", "display_name", "email" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 10, 15, 3, 0, 0, 0, DateTimeKind.Utc), "Moonlit Pixel Studio", "hello@moonlitpixel.example" },
                    { 2, new DateTime(2026, 10, 16, 3, 0, 0, 0, DateTimeKind.Utc), "Copper Kettle Games", "contact@copperkettle.example" }
                });

            migrationBuilder.InsertData(
                table: "bank_transactions",
                columns: new[] { "id", "account_no", "amount", "created_at", "reference", "type" },
                values: new object[,]
                {
                    { 1, "123-4-56789-0", 20459.00m, new DateTime(2026, 11, 1, 5, 0, 0, 0, DateTimeKind.Utc), "DEPOSIT", (short)1 },
                    { 2, "123-4-56789-0", 459.00m, new DateTime(2026, 11, 10, 9, 0, 0, 0, DateTimeKind.Utc), "ORDER-1", (short)0 }
                });

            migrationBuilder.InsertData(
                table: "customers",
                columns: new[] { "id", "bank_account_no", "created_at", "display_name", "email" },
                values: new object[,]
                {
                    { 1, "123-4-56789-0", new DateTime(2026, 11, 1, 3, 0, 0, 0, DateTimeKind.Utc), "Somchai", "somchai@example.com" },
                    { 2, "234-5-67890-1", new DateTime(2026, 11, 2, 3, 0, 0, 0, DateTimeKind.Utc), "Malee", "malee@example.com" },
                    { 3, "345-6-78901-2", new DateTime(2026, 11, 3, 3, 0, 0, 0, DateTimeKind.Utc), "Preecha", "preecha@example.com" }
                });

            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "id", "created_at", "description", "price", "release_date", "seller_id", "status", "title" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 1, 4, 0, 0, 0, DateTimeKind.Utc), "Turn-based strategy among drifting space stations.", 459.00m, new DateOnly(2026, 9, 20), 1, (short)1, "Starfall Tactics" },
                    { 2, new DateTime(2026, 11, 1, 4, 0, 0, 0, DateTimeKind.Utc), "Light puzzles in a sleepy lighthouse town.", 199.00m, new DateOnly(2026, 9, 25), 1, (short)1, "Lantern Keeper" },
                    { 3, new DateTime(2026, 11, 2, 4, 0, 0, 0, DateTimeKind.Utc), "Survive the night in an abandoned orchard house.", 329.00m, new DateOnly(2026, 10, 5), 1, (short)1, "Crimson Hollow" },
                    { 4, new DateTime(2026, 11, 2, 4, 0, 0, 0, DateTimeKind.Utc), "Relaxed kart racing across rolling hills.", 279.00m, new DateOnly(2026, 10, 12), 1, (short)1, "Drift Meadow" },
                    { 5, new DateTime(2026, 11, 3, 4, 0, 0, 0, DateTimeKind.Utc), "Story-driven role-playing with a forge at its heart.", 890.00m, new DateOnly(2026, 10, 20), 1, (short)1, "Ember Blade Chronicles" },
                    { 6, new DateTime(2026, 11, 3, 4, 0, 0, 0, DateTimeKind.Utc), "Build and manage a small fishing harbor.", 349.00m, new DateOnly(2026, 10, 28), 1, (short)1, "Tiny Harbor Tycoon" },
                    { 7, new DateTime(2026, 11, 4, 4, 0, 0, 0, DateTimeKind.Utc), "Fast side-scrolling action with folded paper foes.", 159.00m, new DateOnly(2026, 11, 1), 1, (short)1, "Paper Fox Run" },
                    { 8, new DateTime(2026, 11, 4, 4, 0, 0, 0, DateTimeKind.Utc), "Decode ocean currents in a puzzle adventure.", 249.00m, new DateOnly(2026, 11, 8), 1, (short)1, "Tidal Cipher" },
                    { 9, new DateTime(2026, 11, 5, 4, 0, 0, 0, DateTimeKind.Utc), null, 129.00m, null, 1, (short)1, "Quiet Orbit" },
                    { 10, new DateTime(2026, 11, 1, 4, 0, 0, 0, DateTimeKind.Utc), "Brew, trade and expand your tea empire.", 399.00m, new DateOnly(2026, 9, 30), 2, (short)1, "Kettle Kingdoms" },
                    { 11, new DateTime(2026, 11, 2, 4, 0, 0, 0, DateTimeKind.Utc), "Salvage-yard cars, no brakes, lots of sparks.", 299.00m, new DateOnly(2026, 10, 8), 2, (short)1, "Rustbound Racers" },
                    { 12, new DateTime(2026, 11, 2, 4, 0, 0, 0, DateTimeKind.Utc), "Cozy city builder grown from living walls.", 369.00m, new DateOnly(2026, 10, 15), 2, (short)1, "Moss and Mortar" },
                    { 13, new DateTime(2026, 11, 3, 4, 0, 0, 0, DateTimeKind.Utc), "Run an inn for ghosts and keep them happy.", 219.00m, new DateOnly(2026, 10, 22), 2, (short)1, "Hollow Lantern Inn" },
                    { 14, new DateTime(2026, 11, 3, 4, 0, 0, 0, DateTimeKind.Utc), "Arcade dogfights with clockwork planes.", 189.00m, new DateOnly(2026, 11, 3), 2, (short)1, "Gearwing Skirmish" },
                    { 15, new DateTime(2026, 11, 4, 4, 0, 0, 0, DateTimeKind.Utc), "Explore drowned cities with a mapmaker's tools.", 559.00m, new DateOnly(2026, 11, 10), 2, (short)1, "Sunken Atlas" },
                    { 16, new DateTime(2026, 11, 4, 4, 0, 0, 0, DateTimeKind.Utc), "Tactical role-playing with a stitched magic system.", 679.00m, new DateOnly(2026, 11, 15), 2, (short)1, "Thread of Embers" },
                    { 17, new DateTime(2026, 11, 1, 4, 0, 0, 0, DateTimeKind.Utc), "Classic maze puzzler, withdrawn from the store.", 99.00m, new DateOnly(2026, 8, 1), 2, (short)2, "Old Clockwork Maze" }
                });

            migrationBuilder.InsertData(
                table: "games",
                columns: new[] { "id", "created_at", "description", "price", "release_date", "seller_id", "title" },
                values: new object[] { 18, new DateTime(2026, 11, 6, 4, 0, 0, 0, DateTimeKind.Utc), "Work in progress: a gardening horror story.", 149.00m, null, 2, "Nightbloom Garden" });

            migrationBuilder.InsertData(
                table: "customer_interests",
                columns: new[] { "customer_id", "genre_id" },
                values: new object[,]
                {
                    { 1, 3 },
                    { 1, 4 },
                    { 2, 1 },
                    { 2, 2 },
                    { 3, 7 }
                });

            migrationBuilder.InsertData(
                table: "game_genres",
                columns: new[] { "game_id", "genre_id" },
                values: new object[,]
                {
                    { 1, 3 },
                    { 2, 4 },
                    { 3, 6 },
                    { 3, 8 },
                    { 4, 7 },
                    { 5, 2 },
                    { 5, 6 },
                    { 6, 3 },
                    { 6, 5 },
                    { 7, 1 },
                    { 8, 4 },
                    { 8, 6 },
                    { 9, 5 },
                    { 9, 6 },
                    { 10, 3 },
                    { 10, 5 },
                    { 11, 1 },
                    { 11, 7 },
                    { 12, 3 },
                    { 12, 5 },
                    { 13, 5 },
                    { 13, 8 },
                    { 14, 1 },
                    { 15, 4 },
                    { 15, 6 },
                    { 16, 2 },
                    { 16, 3 },
                    { 17, 4 },
                    { 18, 5 },
                    { 18, 8 }
                });

            migrationBuilder.InsertData(
                table: "orders",
                columns: new[] { "id", "customer_id", "ordered_at", "total_amount" },
                values: new object[] { 1, 1, new DateTime(2026, 11, 10, 9, 0, 0, 0, DateTimeKind.Utc), 459.00m });

            migrationBuilder.InsertData(
                table: "order_items",
                columns: new[] { "id", "game_id", "order_id", "refunded_at", "unit_price" },
                values: new object[] { 1, 1, 1, null, 459.00m });

            migrationBuilder.InsertData(
                table: "game_list_entries",
                columns: new[] { "id", "added_at", "customer_id", "game_id", "order_item_id", "playtime_minutes" },
                values: new object[] { 1, new DateTime(2026, 11, 10, 9, 0, 0, 0, DateTimeKind.Utc), 1, 1, 1, 45 });

            migrationBuilder.CreateIndex(
                name: "ix_bank_transactions_account_no",
                table: "bank_transactions",
                column: "account_no");

            migrationBuilder.CreateIndex(
                name: "IX_customer_interests_genre_id",
                table: "customer_interests",
                column: "genre_id");

            migrationBuilder.CreateIndex(
                name: "IX_customers_bank_account_no",
                table: "customers",
                column: "bank_account_no");

            migrationBuilder.CreateIndex(
                name: "ux_customers_email",
                table: "customers",
                column: "email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_game_genres_genre_id",
                table: "game_genres",
                column: "genre_id");

            migrationBuilder.CreateIndex(
                name: "IX_game_list_entries_game_id",
                table: "game_list_entries",
                column: "game_id");

            migrationBuilder.CreateIndex(
                name: "IX_game_list_entries_order_item_id",
                table: "game_list_entries",
                column: "order_item_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_game_list_entries_customer_id_game_id",
                table: "game_list_entries",
                columns: new[] { "customer_id", "game_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_games_seller_id",
                table: "games",
                column: "seller_id");

            migrationBuilder.CreateIndex(
                name: "ix_games_status",
                table: "games",
                column: "status");

            migrationBuilder.CreateIndex(
                name: "ux_genres_name",
                table: "genres",
                column: "name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_order_items_game_id",
                table: "order_items",
                column: "game_id");

            migrationBuilder.CreateIndex(
                name: "ux_order_items_order_id_game_id",
                table: "order_items",
                columns: new[] { "order_id", "game_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_orders_customer_id",
                table: "orders",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_refund_requests_order_item_id",
                table: "refund_requests",
                column: "order_item_id");

            migrationBuilder.CreateIndex(
                name: "ux_sellers_email",
                table: "sellers",
                column: "email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "bank_transactions");

            migrationBuilder.DropTable(
                name: "customer_interests");

            migrationBuilder.DropTable(
                name: "game_genres");

            migrationBuilder.DropTable(
                name: "game_list_entries");

            migrationBuilder.DropTable(
                name: "refund_requests");

            migrationBuilder.DropTable(
                name: "genres");

            migrationBuilder.DropTable(
                name: "order_items");

            migrationBuilder.DropTable(
                name: "games");

            migrationBuilder.DropTable(
                name: "orders");

            migrationBuilder.DropTable(
                name: "sellers");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.DropTable(
                name: "bank_accounts");
        }
    }
}
