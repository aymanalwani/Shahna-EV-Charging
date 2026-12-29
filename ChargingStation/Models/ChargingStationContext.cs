using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace ChargingStation.Models;

public partial class ChargingStationContext : DbContext
{
    public ChargingStationContext(DbContextOptions<ChargingStationContext> options)
        : base(options)
    {
    }

    public virtual DbSet<ChargingSession> ChargingSessions { get; set; }

    public virtual DbSet<ConnectorType> ConnectorTypes { get; set; }

    public virtual DbSet<Customer> Customers { get; set; }

    public virtual DbSet<CustomerCoupon> CustomerCoupons { get; set; }

    public virtual DbSet<HappyHour> HappyHours { get; set; }

    public virtual DbSet<LoyaltyProgram> LoyaltyPrograms { get; set; }

    public virtual DbSet<OtpRequest> OtpRequests { get; set; }

    public virtual DbSet<Owner> Owners { get; set; }

    public virtual DbSet<PricingSchedule> PricingSchedules { get; set; }

    public virtual DbSet<Review> Reviews { get; set; }

    public virtual DbSet<RewardPartner> RewardPartners { get; set; }

    public virtual DbSet<Staff> Staff { get; set; }

    public virtual DbSet<Station> Stations { get; set; }

    public virtual DbSet<StationAdmin> StationAdmins { get; set; }

    public virtual DbSet<StationConnectorType> StationConnectorTypes { get; set; }

    public virtual DbSet<SupportTicket> SupportTickets { get; set; }

    public virtual DbSet<SystemSetting> SystemSettings { get; set; }

    public virtual DbSet<TierConfig> TierConfigs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ChargingSession>(entity =>
        {
            entity.HasKey(e => e.SessionId).HasName("PK__Charging__C9F492907D3D2C91");

            entity.ToTable("ChargingSession");

            entity.HasIndex(e => e.CustomerId, "UQ_ChargingSession_InProgress")
                .IsUnique()
                .HasFilter("([SessionStatus]='InProgress')");

            entity.HasIndex(e => new { e.StationId, e.StartTime }, "IX_ChargingSession_Station_StartTime");

            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.KWhConsumed)
                .HasDefaultValue(0m, "DF_ChargingSession_kWh")
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("kWhConsumed");
            entity.Property(e => e.MeterPhotoPath).HasMaxLength(255);
            entity.Property(e => e.PointsEarned).HasDefaultValue(0, "DF_ChargingSession_Points");
            entity.Property(e => e.SessionStatus)
                .HasMaxLength(20)
                .HasDefaultValue("InProgress", "DF_ChargingSession_Status");
            entity.Property(e => e.StartTime)
                .HasDefaultValueSql("(getdate())", "DF_ChargingSession_StartTime")
                .HasColumnType("datetime");
            entity.Property(e => e.TotalPrice)
                .HasDefaultValue(0m, "DF_ChargingSession_TotalPrice")
                .HasColumnType("decimal(10, 3)");

            entity.HasOne(d => d.Customer).WithMany(p => p.ChargingSessions)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_ChargingSession_Customer");

            entity.HasOne(d => d.Staff).WithMany(p => p.ChargingSessions)
                .HasForeignKey(d => d.StaffId)
                .HasConstraintName("FK_ChargingSession_Staff");

            entity.HasOne(d => d.Station).WithMany(p => p.ChargingSessions)
                .HasForeignKey(d => d.StationId)
                .HasConstraintName("FK_ChargingSession_Station");
        });

        modelBuilder.Entity<ConnectorType>(entity =>
        {
            entity.HasKey(e => e.ConnectorTypeId).HasName("PK__Connecto__E8889E5B6B1A6993");

            entity.ToTable("ConnectorType");

            entity.HasIndex(e => e.Code, "UQ_ConnectorType_Code").IsUnique();

            entity.Property(e => e.Code).HasMaxLength(30);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasKey(e => e.CustomerId).HasName("PK__Customer__A4AE64D81ABCDA46");

            entity.ToTable("Customer");

            entity.HasIndex(e => e.Email, "UQ_Customer_Email")
                .IsUnique()
                .HasFilter("([Email] IS NOT NULL)");

            entity.HasIndex(e => e.Phone, "UQ_Customer_Phone")
                .IsUnique()
                .HasFilter("([Phone] IS NOT NULL)");

            entity.HasIndex(e => e.PlateNumber, "UQ_Customer_PlateNumber")
                .IsUnique()
                .HasFilter("([PlateNumber] IS NOT NULL)");

            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.LastFailedLogin).HasColumnType("datetime");
            entity.Property(e => e.LockoutEnd).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(10);
            entity.Property(e => e.PlateNumber).HasMaxLength(20);
        });

        modelBuilder.Entity<CustomerCoupon>(entity =>
        {
            entity.HasKey(e => e.CouponId).HasName("PK__Customer__384AF1BAD9291216");

            entity.ToTable("CustomerCoupon");

            entity.Property(e => e.RedeemedDate)
                .HasDefaultValueSql("(getdate())", "DF_CustomerCoupon_RedeemedDate")
                .HasColumnType("datetime");
            entity.Property(e => e.Status).HasMaxLength(20);

            entity.HasOne(d => d.Customer).WithMany(p => p.CustomerCoupons)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_CustomerCoupon_Customer");

            entity.HasOne(d => d.Reward).WithMany(p => p.CustomerCoupons)
                .HasForeignKey(d => d.RewardId)
                .HasConstraintName("FK_CustomerCoupon_RewardPartner");
        });

        modelBuilder.Entity<HappyHour>(entity =>
        {
            entity.HasKey(e => e.HappyHourId).HasName("PK__HappyHou__03F1D0AFA4D0A522");

            entity.ToTable("HappyHour");

            entity.Property(e => e.DayOfWeek).HasMaxLength(20);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_HappyHour_IsActive");
            entity.Property(e => e.PointsMultiplier)
                .HasDefaultValue(2.0m, "DF_HappyHour_Multiplier")
                .HasColumnType("decimal(3, 1)");

            entity.HasOne(d => d.Station).WithMany(p => p.HappyHours)
                .HasForeignKey(d => d.StationId)
                .HasConstraintName("FK_HappyHour_Station");
        });

        modelBuilder.Entity<LoyaltyProgram>(entity =>
        {
            entity.HasKey(e => e.LoyaltyId).HasName("PK__LoyaltyP__8D457933513CE1B7");

            entity.ToTable("LoyaltyProgram");

            entity.HasIndex(e => e.CustomerId, "UQ_LoyaltyProgram_Customer").IsUnique();

            entity.Property(e => e.CurrentTier)
                .HasMaxLength(20)
                .HasDefaultValue("Bronze", "DF_LoyaltyProgram_CurrentTier");
            entity.Property(e => e.LastUpdated)
                .HasDefaultValueSql("(getdate())", "DF_LoyaltyProgram_LastUpdated")
                .HasColumnType("datetime");
            entity.Property(e => e.LifetimePoints).HasDefaultValue(0, "DF_LoyaltyProgram_LifetimePoints");
            entity.Property(e => e.TotalPoints).HasDefaultValue(0, "DF_LoyaltyProgram_TotalPoints");

            entity.HasOne(d => d.Customer).WithOne(p => p.LoyaltyProgram)
                .HasForeignKey<LoyaltyProgram>(d => d.CustomerId)
                .HasConstraintName("FK_LoyaltyProgram_Customer");
        });

        modelBuilder.Entity<OtpRequest>(entity =>
        {
            entity.HasKey(e => e.OtpId).HasName("PK__OtpReque__3143C4A36DDED924");

            entity.ToTable("OtpRequest");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())", "DF_OtpRequest_CreatedAt")
                .HasColumnType("datetime");
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.ExpiresAt).HasColumnType("datetime");
            entity.Property(e => e.OtpCode).HasMaxLength(6);
            entity.Property(e => e.Purpose).HasMaxLength(30);
            entity.Property(e => e.Status)
                .HasMaxLength(10)
                .HasDefaultValue("Active", "DF_OtpRequest_Status");
        });

        modelBuilder.Entity<Owner>(entity =>
        {
            entity.HasKey(e => e.OwnerId).HasName("PK__Owner__819385B896BF6809");

            entity.ToTable("Owner");

            entity.HasIndex(e => e.Email, "UQ_Owner_Email").IsUnique();

            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.LastFailedLogin).HasColumnType("datetime");
            entity.Property(e => e.LockoutEnd).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Password).HasMaxLength(255);
        });

        modelBuilder.Entity<PricingSchedule>(entity =>
        {
            entity.HasKey(e => e.PriceId).HasName("PK__PricingS__49575BAF1A9BDB43");

            entity.ToTable("PricingSchedule");

            entity.Property(e => e.Label).HasMaxLength(50);
            entity.Property(e => e.PricePerKwh).HasColumnType("decimal(10, 2)");

            entity.HasOne(d => d.Station).WithMany(p => p.PricingSchedules)
                .HasForeignKey(d => d.StationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Pricing_Station");
        });

        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(e => e.ReviewId).HasName("PK__Review__74BC79CE82D306BC");

            entity.ToTable("Review");

            entity.HasIndex(e => e.SessionId, "UQ_Review_Session")
                .IsUnique()
                .HasFilter("([SessionId] IS NOT NULL)");

            entity.Property(e => e.Comment).HasMaxLength(500);
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())", "DF_Review_CreatedAt")
                .HasColumnType("datetime");

            entity.HasOne(d => d.Customer).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_Review_Customer");

            entity.HasOne(d => d.Session).WithOne(p => p.Review)
                .HasForeignKey<Review>(d => d.SessionId)
                .HasConstraintName("FK_Review_Session");

            entity.HasOne(d => d.Staff).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.StaffId)
                .HasConstraintName("FK_Review_Staff");

            entity.HasOne(d => d.Station).WithMany(p => p.Reviews)
                .HasForeignKey(d => d.StationId)
                .HasConstraintName("FK_Review_Station");
        });

        modelBuilder.Entity<RewardPartner>(entity =>
        {
            entity.HasKey(e => e.RewardId).HasName("PK__RewardPa__825015B98B056DC5");

            entity.ToTable("RewardPartner");

            entity.Property(e => e.ExpiredDate).HasColumnType("datetime");
            entity.Property(e => e.PartnerCode).HasMaxLength(20);
            entity.Property(e => e.PartnerName).HasMaxLength(100);
            entity.Property(e => e.StartDate).HasColumnType("datetime");
        });

        modelBuilder.Entity<Staff>(entity =>
        {
            entity.HasKey(e => e.StaffId).HasName("PK__Staff__96D4AB17EA7F39B6");

            entity.HasIndex(e => e.Email, "UQ_Staff_Email")
                .IsUnique()
                .HasFilter("([Email] IS NOT NULL)");

            entity.HasIndex(e => e.Phone, "UQ_Staff_Phone")
                .IsUnique()
                .HasFilter("([Phone] IS NOT NULL)");

            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Staff_IsActive");
            entity.Property(e => e.LastFailedLogin).HasColumnType("datetime");
            entity.Property(e => e.LockoutEnd).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(10);

            entity.HasOne(d => d.Admin).WithMany(p => p.Staff)
                .HasForeignKey(d => d.AdminId)
                .HasConstraintName("FK_Staff_StationAdmin");

            entity.HasOne(d => d.Station).WithMany(p => p.Staff)
                .HasForeignKey(d => d.StationId)
                .HasConstraintName("FK_Staff_Station");
        });

        modelBuilder.Entity<Station>(entity =>
        {
            entity.HasKey(e => e.StationId).HasName("PK__Station__E0D8A6BDB60BB1C6");

            entity.ToTable("Station");

            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_Station_IsActive");
            entity.Property(e => e.KWhPrice)
                .HasColumnType("decimal(10, 2)")
                .HasColumnName("kWhPrice");
            entity.Property(e => e.LocationCoordinates).HasMaxLength(100);
            entity.Property(e => e.StationName).HasMaxLength(100);

            entity.HasOne(d => d.Admin).WithMany(p => p.Stations)
                .HasForeignKey(d => d.AdminId)
                .HasConstraintName("FK_Station_StationAdmin");
        });

        modelBuilder.Entity<StationAdmin>(entity =>
        {
            entity.HasKey(e => e.AdminId).HasName("PK__StationA__719FE48833541A5A");

            entity.ToTable("StationAdmin");

            entity.HasIndex(e => e.Email, "UQ_StationAdmin_Email").IsUnique();

            entity.HasIndex(e => e.Phone, "UQ_StationAdmin_Phone")
                .IsUnique()
                .HasFilter("([Phone] IS NOT NULL)");

            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.IsActive).HasDefaultValue(true, "DF_StationAdmin_IsActive");
            entity.Property(e => e.LastFailedLogin).HasColumnType("datetime");
            entity.Property(e => e.LockoutEnd).HasColumnType("datetime");
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Password).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(10);
            entity.Property(e => e.SubscriptionStatus).HasMaxLength(20);

            entity.HasOne(d => d.Owner).WithMany(p => p.StationAdmins)
                .HasForeignKey(d => d.OwnerId)
                .HasConstraintName("FK_StationAdmin_Owner");
        });

        modelBuilder.Entity<StationConnectorType>(entity =>
        {
            entity.HasKey(e => e.StationConnectorId).HasName("PK__StationC__ED9704A174442693");

            entity.ToTable("StationConnectorType");

            entity.HasIndex(e => new { e.StationId, e.ConnectorTypeId }, "UQ_Station_Connector").IsUnique();

            entity.HasOne(d => d.ConnectorType).WithMany(p => p.StationConnectorTypes)
                .HasForeignKey(d => d.ConnectorTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StationConnectorType_ConnectorType");

            entity.HasOne(d => d.Station).WithMany(p => p.StationConnectorTypes)
                .HasForeignKey(d => d.StationId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_StationConnectorType_Station");
        });

        modelBuilder.Entity<SupportTicket>(entity =>
        {
            entity.HasKey(e => e.TicketId).HasName("PK__SupportT__712CC6071E59252A");

            entity.ToTable("SupportTicket");

            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("(getdate())", "DF_SupportTicket_CreatedAt")
                .HasColumnType("datetime");
            entity.Property(e => e.ResolvedAt).HasColumnType("datetime");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .HasDefaultValue("Open", "DF_SupportTicket_Status");
            entity.Property(e => e.Title).HasMaxLength(200);

            entity.HasOne(d => d.Admin).WithMany(p => p.SupportTickets)
                .HasForeignKey(d => d.AdminId)
                .HasConstraintName("FK_SupportTicket_StationAdmin");

            entity.HasOne(d => d.Customer).WithMany(p => p.SupportTickets)
                .HasForeignKey(d => d.CustomerId)
                .HasConstraintName("FK_SupportTicket_Customer");
        });

        modelBuilder.Entity<SystemSetting>(entity =>
        {
            entity.HasKey(e => e.SettingId).HasName("PK__SystemSe__54372B1D61516E9F");

            entity.Property(e => e.PointsPerDinar).HasDefaultValue(10, "DF_SystemSettings_PointsPerDinar");
        });

        modelBuilder.Entity<TierConfig>(entity =>
        {
            entity.HasKey(e => e.TierId).HasName("PK__TierConf__362F561DCCDBE1E9");

            entity.ToTable("TierConfig");

            entity.Property(e => e.TierName).HasMaxLength(20);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
