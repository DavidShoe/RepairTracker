using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace RepairTracker.DBModels;

public partial class GameRepairContext : DbContext
{
    public GameRepairContext()
    {
    }

    public GameRepairContext(DbContextOptions<GameRepairContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Address> Addresses { get; set; }

    public virtual DbSet<AspNetRole> AspNetRoles { get; set; }

    public virtual DbSet<AspNetRoleClaim> AspNetRoleClaims { get; set; }

    public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

    public virtual DbSet<AspNetUserClaim> AspNetUserClaims { get; set; }

    public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }

    public virtual DbSet<AspNetUserToken> AspNetUserTokens { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<Game> Games { get; set; }

    public virtual DbSet<Part> Parts { get; set; }

    public virtual DbSet<Repair> Repairs { get; set; }

    public virtual DbSet<RepairNote> RepairNotes { get; set; }

    public virtual DbSet<RepairPart> RepairParts { get; set; }

    public virtual DbSet<Technician> Technicians { get; set; }

    public virtual DbSet<WallTime> WallTimes { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Address>(entity =>
        {
            entity.Property(e => e.AddressId)
                .ValueGeneratedNever()
                .HasColumnName("AddressID");
            entity.Property(e => e.City).HasMaxLength(50);
            entity.Property(e => e.Phone).HasMaxLength(50);
            entity.Property(e => e.State).HasMaxLength(50);
            entity.Property(e => e.Street).HasMaxLength(50);
            entity.Property(e => e.Type)
                .HasMaxLength(10)
                .IsFixedLength();
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName(".UserId");
            entity.Property(e => e.Zip).HasMaxLength(50);

            entity.HasOne(d => d.User).WithMany(p => p.Addresses)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Addresses_AspNetUsers");
        });

        modelBuilder.Entity<AspNetRole>(entity =>
        {
            entity.HasIndex(e => e.NormalizedName, "RoleNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedName] IS NOT NULL)");

            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<AspNetRoleClaim>(entity =>
        {
            entity.HasIndex(e => e.RoleId, "IX_AspNetRoleClaims_RoleId");

            entity.HasOne(d => d.Role).WithMany(p => p.AspNetRoleClaims).HasForeignKey(d => d.RoleId);
        });

        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.HasIndex(e => e.NormalizedEmail, "EmailIndex");

            entity.HasIndex(e => e.NormalizedUserName, "UserNameIndex")
                .IsUnique()
                .HasFilter("([NormalizedUserName] IS NOT NULL)");

            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany().HasForeignKey("RoleId"),
                    l => l.HasOne<AspNetUser>().WithMany().HasForeignKey("UserId"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId");
                        j.ToTable("AspNetUserRoles");
                        j.HasIndex(new[] { "RoleId" }, "IX_AspNetUserRoles_RoleId");
                    });
        });

        modelBuilder.Entity<AspNetUserClaim>(entity =>
        {
            entity.HasIndex(e => e.UserId, "IX_AspNetUserClaims_UserId");

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserClaims).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserLogin>(entity =>
        {
            entity.HasKey(e => new { e.LoginProvider, e.ProviderKey });

            entity.HasIndex(e => e.UserId, "IX_AspNetUserLogins_UserId");

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.ProviderKey).HasMaxLength(128);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserLogins).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<AspNetUserToken>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.LoginProvider, e.Name });

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.Name).HasMaxLength(128);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserTokens).HasForeignKey(d => d.UserId);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
        });

        modelBuilder.Entity<Game>(entity =>
        {
            entity.Property(e => e.GameId).HasColumnName("GameID");
        });

        modelBuilder.Entity<Part>(entity =>
        {
            entity.HasIndex(e => e.CategoryId, "IX_Parts_CategoryID");

            entity.Property(e => e.PartId).HasColumnName("PartID");
            entity.Property(e => e.CategoryId).HasColumnName("CategoryID");
            entity.Property(e => e.Cost).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.Sale).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Category).WithMany(p => p.Parts).HasForeignKey(d => d.CategoryId);
        });

        modelBuilder.Entity<Repair>(entity =>
        {
            entity.HasIndex(e => e.GameId, "IX_Repairs_GameID");

            entity.Property(e => e.RepairId).HasColumnName("RepairID");
            entity.Property(e => e.ClientId)
                .HasMaxLength(450)
                .HasComment("Who brought this to our attention.  Most times will be same as AddressID")
                .HasColumnName("ClientID");
            entity.Property(e => e.GameId).HasColumnName("GameID");
            entity.Property(e => e.AddressId)
                .HasMaxLength(450)
                .HasComment("Who owns this item")
                .HasColumnName("AddressID");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasComment("Lead tech")
                .HasColumnName(".UserId");

            entity.HasOne(d => d.Client).WithMany(p => p.RepairClients)
                .HasForeignKey(d => d.ClientId)
                .HasConstraintName("FK_Repairs_Client_AspNetUsers");

            entity.HasOne(d => d.Game).WithMany(p => p.Repairs).HasForeignKey(d => d.GameId);

            entity.HasOne(d => d.Address).WithMany(p => p.RepairAddresses)
                .HasForeignKey(d => d.AddressId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Repairs_Address_AspNetUsers");

            entity.HasOne(d => d.User).WithMany(p => p.Repairs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Repairs_Technicians");
        });

        modelBuilder.Entity<RepairNote>(entity =>
        {
            entity.HasIndex(e => e.RepairId, "IX_RepairNotes_RepairID");

            entity.Property(e => e.RepairNoteId).HasColumnName("RepairNoteID");
            entity.Property(e => e.RepairId).HasColumnName("RepairID");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasComment("Who created this note")
                .HasColumnName(".UserId");

            entity.HasOne(d => d.Repair).WithMany(p => p.RepairNotes).HasForeignKey(d => d.RepairId);

            entity.HasOne(d => d.User).WithMany(p => p.RepairNotes)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_RepairNotes_AspNetUsers");
        });

        modelBuilder.Entity<RepairPart>(entity =>
        {
            entity.HasIndex(e => e.PartId, "IX_RepairParts_PartID");

            entity.HasIndex(e => e.RepairId, "IX_RepairParts_RepairID");

            entity.Property(e => e.RepairPartId).HasColumnName("RepairPartID");
            entity.Property(e => e.Cost).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.LineTotal).HasColumnType("decimal(7, 2)");
            entity.Property(e => e.PartId).HasColumnName("PartID");
            entity.Property(e => e.RepairId).HasColumnName("RepairID");
            entity.Property(e => e.Sale).HasColumnType("decimal(7, 2)");

            entity.HasOne(d => d.Part).WithMany(p => p.RepairParts).HasForeignKey(d => d.PartId);

            entity.HasOne(d => d.Repair).WithMany(p => p.RepairParts).HasForeignKey(d => d.RepairId);
        });

        modelBuilder.Entity<Technician>(entity =>
        {
            entity.HasKey(e => e.UserId);

            entity.Property(e => e.HourlyRate).HasColumnType("decimal(5, 2)");

            entity.HasOne(d => d.User).WithOne(p => p.Technician)
                .HasForeignKey<Technician>(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Technicians_AspNetUsers");
        });

        modelBuilder.Entity<WallTime>(entity =>
        {
            entity.HasIndex(e => e.RepairId, "IX_WallTimes_RepairID");

            entity.Property(e => e.WallTimeId).HasColumnName("WallTimeID");
            entity.Property(e => e.RepairId).HasColumnName("RepairID");
            entity.Property(e => e.UserId)
                .HasMaxLength(450)
                .HasColumnName(".UserId");

            entity.HasOne(d => d.Repair).WithMany(p => p.WallTimes).HasForeignKey(d => d.RepairId);

            entity.HasOne(d => d.User).WithMany(p => p.WallTimes)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_WallTimes_AspNetUsers");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
