// Data Access layer: the DbContext (this IS the data access layer) with Fluent API mappings for all 12 tables.
using GameStore.DataAccessLayer.Entities;
using Microsoft.EntityFrameworkCore;

namespace GameStore.DataAccessLayer;

public class GameStoreDbContext : DbContext
{
    public GameStoreDbContext(DbContextOptions<GameStoreDbContext> options) : base(options)
    {
    }

    public DbSet<BankAccount> BankAccounts => Set<BankAccount>();
    public DbSet<BankTransaction> BankTransactions => Set<BankTransaction>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Seller> Sellers => Set<Seller>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<GameGenre> GameGenres => Set<GameGenre>();
    public DbSet<CustomerInterest> CustomerInterests => Set<CustomerInterest>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<GameListEntry> GameListEntries => Set<GameListEntry>();
    public DbSet<RefundRequest> RefundRequests => Set<RefundRequest>();

    /// <summary>Maps entities to the snake_case tables of docs/design/erd.dbml and adds seed data.</summary>
    protected override void OnModelCreating(ModelBuilder b)
    {
        // ===== bank_accounts =====
        b.Entity<BankAccount>(e =>
        {
            e.ToTable("bank_accounts", t => t.HasCheckConstraint("ck_bank_accounts_balance", "balance >= 0"));
            e.HasKey(x => x.AccountNo);
            e.Property(x => x.AccountNo).HasColumnName("account_no").HasMaxLength(20).ValueGeneratedNever();
            e.Property(x => x.OwnerName).HasColumnName("owner_name").HasMaxLength(100);
            e.Property(x => x.Balance).HasColumnName("balance").HasColumnType("numeric(12,2)").HasDefaultValue(0m);
            e.Property(x => x.IsFrozen).HasColumnName("is_frozen").HasDefaultValue(false);
        });

        // ===== bank_transactions =====
        b.Entity<BankTransaction>(e =>
        {
            e.ToTable("bank_transactions", t => t.HasCheckConstraint("ck_bank_transactions_amount", "amount > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.AccountNo).HasColumnName("account_no").HasMaxLength(20);
            e.Property(x => x.Type).HasColumnName("type").HasConversion<short>();
            e.Property(x => x.Amount).HasColumnName("amount").HasColumnType("numeric(12,2)");
            e.Property(x => x.Reference).HasColumnName("reference").HasMaxLength(50);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.HasOne<BankAccount>().WithMany().HasForeignKey(x => x.AccountNo).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.AccountNo).HasDatabaseName("ix_bank_transactions_account_no");
        });

        // ===== customers =====
        b.Entity<Customer>(e =>
        {
            e.ToTable("customers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(100);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(200);
            e.Property(x => x.BankAccountNo).HasColumnName("bank_account_no").HasMaxLength(20);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_customers_email");
            e.HasOne(x => x.BankAccount).WithMany().HasForeignKey(x => x.BankAccountNo).OnDelete(DeleteBehavior.Restrict);
        });

        // ===== sellers =====
        b.Entity<Seller>(e =>
        {
            e.ToTable("sellers");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.DisplayName).HasColumnName("display_name").HasMaxLength(100);
            e.Property(x => x.Email).HasColumnName("email").HasMaxLength(200);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("ux_sellers_email");
        });

        // ===== genres (id entered manually, no identity, D8) =====
        b.Entity<Genre>(e =>
        {
            e.ToTable("genres");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(50);
            e.HasIndex(x => x.Name).IsUnique().HasDatabaseName("ux_genres_name");
        });

        // ===== games =====
        b.Entity<Game>(e =>
        {
            e.ToTable("games", t => t.HasCheckConstraint("ck_games_price", "price > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.SellerId).HasColumnName("seller_id");
            e.Property(x => x.Title).HasColumnName("title").HasMaxLength(150);
            e.Property(x => x.Description).HasColumnName("description").HasColumnType("text");
            e.Property(x => x.Price).HasColumnName("price").HasColumnType("numeric(12,2)");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<short>().HasDefaultValue(GameStatus.Draft);
            e.Property(x => x.ReleaseDate).HasColumnName("release_date").HasColumnType("date");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasColumnType("timestamptz");
            e.HasOne(x => x.Seller).WithMany().HasForeignKey(x => x.SellerId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.SellerId).HasDatabaseName("ix_games_seller_id");
            e.HasIndex(x => x.Status).HasDatabaseName("ix_games_status");
        });

        // ===== game_genres (composite PK) =====
        b.Entity<GameGenre>(e =>
        {
            e.ToTable("game_genres");
            e.HasKey(x => new { x.GameId, x.GenreId });
            e.Property(x => x.GameId).HasColumnName("game_id");
            e.Property(x => x.GenreId).HasColumnName("genre_id");
            // Cascade (unlike the other FKs): join rows are replaced as a whole set by PUT interests / seller game edits; nothing deletes games or customers.
            e.HasOne(x => x.Game).WithMany(g => g.GameGenres).HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Genre).WithMany().HasForeignKey(x => x.GenreId).OnDelete(DeleteBehavior.Restrict);
        });

        // ===== customer_interests (composite PK) =====
        b.Entity<CustomerInterest>(e =>
        {
            e.ToTable("customer_interests");
            e.HasKey(x => new { x.CustomerId, x.GenreId });
            e.Property(x => x.CustomerId).HasColumnName("customer_id");
            e.Property(x => x.GenreId).HasColumnName("genre_id");
            // Cascade (unlike the other FKs): join rows are replaced as a whole set by PUT interests / seller game edits; nothing deletes games or customers.
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Genre).WithMany().HasForeignKey(x => x.GenreId).OnDelete(DeleteBehavior.Restrict);
        });

        // ===== orders =====
        b.Entity<Order>(e =>
        {
            e.ToTable("orders", t => t.HasCheckConstraint("ck_orders_total_amount", "total_amount > 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CustomerId).HasColumnName("customer_id");
            e.Property(x => x.OrderedAt).HasColumnName("ordered_at").HasColumnType("timestamptz");
            e.Property(x => x.TotalAmount).HasColumnName("total_amount").HasColumnType("numeric(12,2)");
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        // ===== order_items =====
        b.Entity<OrderItem>(e =>
        {
            e.ToTable("order_items");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.OrderId).HasColumnName("order_id");
            e.Property(x => x.GameId).HasColumnName("game_id");
            e.Property(x => x.UnitPrice).HasColumnName("unit_price").HasColumnType("numeric(12,2)");
            e.Property(x => x.RefundedAt).HasColumnName("refunded_at").HasColumnType("timestamptz");
            e.HasOne(x => x.Order).WithMany(o => o.Items).HasForeignKey(x => x.OrderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.OrderId, x.GameId }).IsUnique().HasDatabaseName("ux_order_items_order_id_game_id");
        });

        // ===== game_list_entries =====
        b.Entity<GameListEntry>(e =>
        {
            e.ToTable("game_list_entries", t => t.HasCheckConstraint("ck_game_list_entries_playtime", "playtime_minutes >= 0"));
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.CustomerId).HasColumnName("customer_id");
            e.Property(x => x.GameId).HasColumnName("game_id");
            e.Property(x => x.OrderItemId).HasColumnName("order_item_id");
            e.Property(x => x.AddedAt).HasColumnName("added_at").HasColumnType("timestamptz");
            e.Property(x => x.PlaytimeMinutes).HasColumnName("playtime_minutes").HasDefaultValue(0);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Game).WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Restrict);
            // One order item gives exactly one entry (1:1), so order_item_id is unique.
            e.HasOne(x => x.OrderItem).WithOne().HasForeignKey<GameListEntry>(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => new { x.CustomerId, x.GameId }).IsUnique().HasDatabaseName("ux_game_list_entries_customer_id_game_id");
        });

        // ===== refund_requests =====
        b.Entity<RefundRequest>(e =>
        {
            e.ToTable("refund_requests");
            e.HasKey(x => x.Id);
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.OrderItemId).HasColumnName("order_item_id");
            e.Property(x => x.RequestedAt).HasColumnName("requested_at").HasColumnType("timestamptz");
            e.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(500);
            e.Property(x => x.PlaytimeMinutes).HasColumnName("playtime_minutes");
            e.Property(x => x.Status).HasColumnName("status").HasConversion<short>();
            e.Property(x => x.DecisionNote).HasColumnName("decision_note").HasMaxLength(200);
            e.HasOne(x => x.OrderItem).WithMany().HasForeignKey(x => x.OrderItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(x => x.OrderItemId).HasDatabaseName("ix_refund_requests_order_item_id");
        });

        SeedData.Apply(b);
    }
}
