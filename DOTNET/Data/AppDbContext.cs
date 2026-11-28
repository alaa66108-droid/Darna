using Darana.Models;
using Microsoft.EntityFrameworkCore;

namespace Darana.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Admin> Admins => Set<Admin>();
    public DbSet<HomeOwner> HomeOwners => Set<HomeOwner>();
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<ServiceProvider> ServiceProviders => Set<ServiceProvider>();
    public DbSet<PortfolioFile> PortfolioFiles => Set<PortfolioFile>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<ServiceArea> ServiceAreas => Set<ServiceArea>();
    public DbSet<ServiceOffering> ServiceOfferings => Set<ServiceOffering>();
    public DbSet<SubscriptionPlan> SubscriptionPlans => Set<SubscriptionPlan>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Rating> Ratings => Set<Rating>();

    public DbSet<ProviderAvailability> ProviderAvailabilities => Set<ProviderAvailability>();
    public DbSet<FailedJob> FailedJobs => Set<FailedJob>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Admin>(e =>
        {
            e.ToTable("Admin", t => t.HasCheckConstraint("CK_Admin_phone", "phoneNumber LIKE '5[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'"));
            e.HasKey(x => x.AdminID).HasName("PK_Admin");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_Admin_email");
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsUnicode(false).IsRequired();
            e.Property(x => x.PhoneNumber).HasColumnType("char(9)").IsRequired();
            e.Property(x => x.DOB).HasColumnType("date");
            e.Property(x => x.Password).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(x => x.RegistrationDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.JobTitle).HasMaxLength(80).IsRequired();
        });

        b.Entity<HomeOwner>(e =>
        {
            e.ToTable("HomeOwner", t =>
            {
                t.HasCheckConstraint("CK_HomeOwner_phone", "phoneNumber LIKE '5[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
                t.HasCheckConstraint("CK_HomeOwner_status", "accountStatus IN ('Active', 'Suspended')");
            });
            e.HasKey(x => x.HomeOwnerID).HasName("PK_HomeOwner");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_HomeOwner_email");
            e.HasIndex(x => x.PhoneNumber).IsUnique().HasDatabaseName("UQ_HomeOwner_phone");
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsUnicode(false).IsRequired();
            e.Property(x => x.PhoneNumber).HasColumnType("char(9)").IsRequired();
            e.Property(x => x.DOB).HasColumnType("date");
            e.Property(x => x.Password).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(x => x.RegistrationDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.AccountStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Active");
            e.HasOne(x => x.Admin).WithMany().HasForeignKey(x => x.AdminID).HasConstraintName("FK_HomeOwner_Admin").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Address>(e =>
        {
            e.ToTable("Address", t => t.HasCheckConstraint("CK_Address_postal", "postalCode LIKE '[1-9][0-9][0-9][0-9][0-9]'"));
            e.HasKey(x => x.AddressID).HasName("PK_Address");
            e.HasIndex(x => x.HomeOwnerID).HasDatabaseName("IX_Address_owner");
            e.Property(x => x.Street).HasMaxLength(120).IsRequired();
            e.Property(x => x.District).HasMaxLength(80).IsRequired();
            e.Property(x => x.City).HasMaxLength(60).IsRequired();
            e.Property(x => x.Region).HasMaxLength(60).IsRequired();
            e.Property(x => x.PostalCode).HasColumnType("char(5)").IsRequired();
            e.HasOne(x => x.Owner).WithMany(o => o.Addresses).HasForeignKey(x => x.HomeOwnerID).HasConstraintName("FK_Address_HomeOwner").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ServiceProvider>(e =>
        {
            e.ToTable("ServiceProvider", t =>
            {
                t.HasCheckConstraint("CK_SP_phone", "phoneNumber LIKE '5[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
                t.HasCheckConstraint("CK_SP_whatsapp", "whatsappNumber LIKE '5[0-9][0-9][0-9][0-9][0-9][0-9][0-9][0-9]'");
                t.HasCheckConstraint("CK_SP_status", "accountStatus IN ('Active', 'Suspended')");
                t.HasCheckConstraint("CK_SP_approval", "approvalStatus IN ('Pending', 'Approved', 'Rejected')");
                t.HasCheckConstraint("CK_SP_years", "yearsOfExperince BETWEEN 0 AND 50");
                t.HasCheckConstraint("CK_SP_admin", "approvalStatus = 'Pending' OR adminID IS NOT NULL");
            });
            e.HasKey(x => x.ServiceProviderID).HasName("PK_ServiceProvider");
            e.HasIndex(x => x.Email).IsUnique().HasDatabaseName("UQ_SP_email");
            e.HasIndex(x => x.PhoneNumber).IsUnique().HasDatabaseName("UQ_SP_phone");
            e.Property(x => x.FirstName).HasMaxLength(50).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(50).IsRequired();
            e.Property(x => x.Password).HasMaxLength(255).IsUnicode(false).IsRequired();
            e.Property(x => x.RegistrationDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.AccountStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Active");
            e.Property(x => x.DOB).HasColumnType("date");
            e.Property(x => x.Email).HasMaxLength(150).IsUnicode(false).IsRequired();
            e.Property(x => x.PhoneNumber).HasColumnType("char(9)").IsRequired();
            e.Property(x => x.WhatsappNumber).HasColumnType("char(9)").IsRequired();
            e.Property(x => x.SocialMediaLink).HasMaxLength(255);
            e.Property(x => x.ApprovalStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Pending");
            e.HasOne(x => x.Admin).WithMany().HasForeignKey(x => x.AdminID).HasConstraintName("FK_SP_Admin").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<PortfolioFile>(e =>
        {
            e.ToTable("PortfolioFile", t =>
            {
                t.HasCheckConstraint("CK_PF_type", "fileType IN ('PDF', 'JPG', 'PNG')");
                t.HasCheckConstraint("CK_PF_size", "fileSize BETWEEN 1 AND 10485760");
            });
            e.HasKey(x => x.PortfolioFileID).HasName("PK_PortfolioFile");
            e.HasIndex(x => x.ServiceProviderID).HasDatabaseName("IX_PF_provider");
            e.Property(x => x.FileName).HasMaxLength(150).IsRequired();
            e.Property(x => x.FileType).HasMaxLength(10).IsUnicode(false).IsRequired();
            e.Property(x => x.FilePath).HasMaxLength(300).IsRequired();
            e.Property(x => x.LastUpdatedDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Provider).WithMany(p => p.Portfolio).HasForeignKey(x => x.ServiceProviderID).HasConstraintName("FK_PF_SP").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Service>(e =>
        {
            e.ToTable("Service");
            e.HasKey(x => x.ServiceID).HasName("PK_Service");
            e.HasIndex(x => x.ServiceName).IsUnique().HasDatabaseName("UQ_Service_name");
            e.Property(x => x.ServiceName).HasMaxLength(80).IsRequired();
            e.Property(x => x.Description).HasMaxLength(400).IsRequired();
            e.Property(x => x.IconClass).HasMaxLength(40).IsUnicode(false).HasDefaultValue("bi-tools");
            e.HasOne<Admin>().WithMany().HasForeignKey(x => x.AdminID).HasConstraintName("FK_Service_Admin").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ServiceArea>(e =>
        {
            e.ToTable("ServiceArea");
            e.HasKey(x => x.ServiceAreaID).HasName("PK_ServiceArea");
            e.HasIndex(x => new { x.Region, x.City }).IsUnique().HasDatabaseName("UQ_ServiceArea");
            e.Property(x => x.Region).HasMaxLength(60).IsRequired();
            e.Property(x => x.City).HasMaxLength(60).IsRequired();
            e.HasOne<Admin>().WithMany().HasForeignKey(x => x.AdminID).HasConstraintName("FK_ServiceArea_Admin").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ServiceOffering>(e =>
        {
            e.ToTable("ServiceOffering");
            e.HasKey(x => x.ServiceOfferingID).HasName("PK_ServiceOffering");
            e.HasIndex(x => new { x.ServiceProviderID, x.ServiceID, x.ServiceAreaID }).IsUnique().HasDatabaseName("UQ_ServiceOffering");
            e.HasIndex(x => new { x.ServiceID, x.ServiceAreaID }).HasDatabaseName("IX_SO_search");
            e.HasOne(x => x.Provider).WithMany(p => p.Offerings).HasForeignKey(x => x.ServiceProviderID).HasConstraintName("FK_SO_SP").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Service).WithMany(s => s.Offerings).HasForeignKey(x => x.ServiceID).HasConstraintName("FK_SO_Service").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Area).WithMany(a => a.Offerings).HasForeignKey(x => x.ServiceAreaID).HasConstraintName("FK_SO_Area").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<SubscriptionPlan>(e =>
        {
            e.ToTable("SubscriptionPlan", t =>
            {
                t.HasCheckConstraint("CK_Plan_price", "price BETWEEN 1 AND 100000");
                t.HasCheckConstraint("CK_Plan_duration", "duration BETWEEN 1 AND 36");
            });
            e.HasKey(x => x.SubscriptionPlanID).HasName("PK_SubscriptionPlan");
            e.HasIndex(x => x.PlanName).IsUnique().HasDatabaseName("UQ_Plan_name");
            e.Property(x => x.PlanName).HasMaxLength(60).IsRequired();
            e.Property(x => x.Description).HasMaxLength(300).IsRequired();
            e.Property(x => x.Price).HasColumnType("decimal(8,2)");
            e.HasOne<Admin>().WithMany().HasForeignKey(x => x.AdminID).HasConstraintName("FK_Plan_Admin").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Subscription>(e =>
        {
            e.ToTable("Subscription", t => t.HasCheckConstraint("CK_Sub_status", "subscriptionStatus IN ('Pending', 'Active', 'Expired', 'Cancelled')"));
            e.HasKey(x => x.SubscriptionID).HasName("PK_Subscription");
            e.HasIndex(x => x.ServiceProviderID).IsUnique().HasFilter("[subscriptionStatus] = 'Active'").HasDatabaseName("UX_Sub_one_active");
            e.Property(x => x.StartDate).HasColumnType("date");
            e.Property(x => x.SubscriptionStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Pending");
            e.HasOne(x => x.Provider).WithMany(p => p.Subscriptions).HasForeignKey(x => x.ServiceProviderID).HasConstraintName("FK_Sub_SP").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Plan).WithMany(p => p.Subscriptions).HasForeignKey(x => x.SubscriptionPlanID).HasConstraintName("FK_Sub_Plan").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Payment>(e =>
        {
            e.ToTable("Payment", t =>
            {
                t.HasCheckConstraint("CK_Pay_amount", "amount > 0");
                t.HasCheckConstraint("CK_Pay_status", "paymentStatus IN ('Pending', 'Paid', 'Failed', 'Refunded')");
                t.HasCheckConstraint("CK_Pay_method", "paymentMethod IN ('Mada', 'Visa', 'Mastercard', 'Apple Pay')");
                t.HasCheckConstraint("CK_Pay_ref", "paymentStatus NOT IN ('Paid', 'Refunded') OR transactionRef IS NOT NULL");
            });
            e.HasKey(x => x.PaymentID).HasName("PK_Payment");
            e.HasIndex(x => x.SubscriptionID).IsUnique().HasDatabaseName("UQ_Payment_sub");
            e.HasIndex(x => x.TransactionRef).IsUnique().HasFilter("[transactionRef] IS NOT NULL").HasDatabaseName("UX_Pay_ref");
            e.Property(x => x.PaymentDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.Amount).HasColumnType("decimal(8,2)");
            e.Property(x => x.PaymentStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Pending");
            e.Property(x => x.PaymentMethod).HasMaxLength(12).IsUnicode(false).IsRequired();
            e.Property(x => x.TransactionRef).HasMaxLength(40).IsUnicode(false);
            e.HasOne(x => x.Subscription).WithOne(s => s.Payment).HasForeignKey<Payment>(x => x.SubscriptionID).HasConstraintName("FK_Pay_Sub").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Project>(e =>
        {
            e.ToTable("Project", t => t.HasCheckConstraint("CK_Project_status", "projectStatus IN ('Active', 'Completed', 'Deleted')"));
            e.HasKey(x => x.ProjectID).HasName("PK_Project");
            e.HasIndex(x => new { x.HomeOwnerID, x.ProjectStatus }).HasDatabaseName("IX_Project_owner");
            e.Property(x => x.ProjectName).HasMaxLength(80).IsRequired();
            e.Property(x => x.StartDate).HasColumnType("date");
            e.Property(x => x.ProjectStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Active");
            e.HasOne(x => x.Owner).WithMany(o => o.Projects).HasForeignKey(x => x.HomeOwnerID).HasConstraintName("FK_Project_HomeOwner").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Address).WithMany(a => a.Projects).HasForeignKey(x => x.AddressID).HasConstraintName("FK_Project_Address").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Appointment>(e =>
        {
            e.ToTable("Appointment", t =>
            {
                t.HasCheckConstraint("CK_Appt_status", "appointmentStatus IN ('Pending', 'Accepted', 'Rejected', 'Cancelled', 'Completed')");
                t.HasCheckConstraint("CK_Appt_time", "appointmentTime BETWEEN '08:00' AND '21:30' AND DATEPART(MINUTE, appointmentTime) IN (0, 30)");
            });
            e.HasKey(x => x.AppointmentID).HasName("PK_Appointment");
            e.HasIndex(x => new { x.ServiceOfferingID, x.AppointmentDate }).HasDatabaseName("IX_Appt_offering");
            e.Property(x => x.AppointmentDate).HasColumnType("date");
            e.Property(x => x.AppointmentTime).HasColumnType("time(0)");
            e.Property(x => x.Description).HasMaxLength(500);
            e.Property(x => x.AppointmentStatus).HasMaxLength(10).IsUnicode(false).HasDefaultValue("Accepted");
            e.HasOne(x => x.Project).WithMany(p => p.Appointments).HasForeignKey(x => x.ProjectID).HasConstraintName("FK_Appt_Project").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Offering).WithMany(o => o.Appointments).HasForeignKey(x => x.ServiceOfferingID).HasConstraintName("FK_Appt_SO").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ServiceRequest>(e =>
        {
            e.ToTable("ServiceRequest", t =>
            {
                t.HasCheckConstraint("CK_SR_status", "serviceStatus IN ('Pending', 'Accepted', 'Rejected', 'In Progress', 'Completed', 'Cancelled')");
                t.HasCheckConstraint("CK_SR_progress", "serviceProgress BETWEEN 0 AND 100 AND (serviceStatus <> 'Completed' OR serviceProgress = 100) AND (serviceStatus NOT IN ('Pending', 'Rejected', 'Accepted') OR serviceProgress = 0)");
                t.HasCheckConstraint("CK_SR_dates", "statusUpdatedAt >= requestDate");
            });
            e.HasKey(x => x.ServiceRequestID).HasName("PK_ServiceRequest");
            e.HasIndex(x => new { x.ServiceOfferingID, x.ServiceStatus }).HasDatabaseName("IX_SR_offering");
            e.HasIndex(x => x.ProjectID).HasDatabaseName("IX_SR_project");
            e.Property(x => x.StartDate).HasColumnType("date");
            e.Property(x => x.ServiceProgress).HasDefaultValue(0);
            e.Property(x => x.ServiceStatus).HasMaxLength(12).IsUnicode(false).HasDefaultValue("Pending");
            e.Property(x => x.RequestDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.StatusUpdatedAt).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Project).WithMany(p => p.Requests).HasForeignKey(x => x.ProjectID).HasConstraintName("FK_SR_Project").OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Offering).WithMany(o => o.Requests).HasForeignKey(x => x.ServiceOfferingID).HasConstraintName("FK_SR_SO").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<Rating>(e =>
        {
            e.ToTable("Rating", t => t.HasCheckConstraint("CK_Rating_values", "qualityRating BETWEEN 1 AND 5 AND timeRating BETWEEN 1 AND 5 AND costRating BETWEEN 1 AND 5"));
            e.HasKey(x => x.RatingID).HasName("PK_Rating");
            e.HasIndex(x => x.ServiceRequestID).IsUnique().HasDatabaseName("UQ_Rating_request");
            e.Property(x => x.RatingDate).HasColumnType("datetime2(0)").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Request).WithOne(r => r.Rating).HasForeignKey<Rating>(x => x.ServiceRequestID).HasConstraintName("FK_Rating_SR").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<ProviderAvailability>(e =>
        {
            e.ToTable("ProviderAvailability", t =>
            {
                t.HasCheckConstraint("CK_PA_day", "dayOfWeek BETWEEN 0 AND 6");
                t.HasCheckConstraint("CK_PA_range", "endTime > startTime");
                t.HasCheckConstraint("CK_PA_hours", "startTime >= '08:00' AND endTime <= '22:00' AND DATEPART(MINUTE, startTime) IN (0, 30) AND DATEPART(MINUTE, endTime) IN (0, 30)");
            });
            e.HasKey(x => x.AvailabilityID).HasName("PK_ProviderAvailability");
            e.HasIndex(x => new { x.ServiceProviderID, x.DayOfWeek, x.StartTime }).IsUnique().HasDatabaseName("UQ_PA_slot");
            e.HasIndex(x => new { x.ServiceProviderID, x.DayOfWeek }).HasDatabaseName("IX_PA_provider");
            e.Property(x => x.StartTime).HasColumnType("time(0)");
            e.Property(x => x.EndTime).HasColumnType("time(0)");
            e.HasOne(x => x.Provider).WithMany(p => p.Availability).HasForeignKey(x => x.ServiceProviderID).HasConstraintName("FK_PA_SP").OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<FailedJob>(e =>
        {
            e.ToTable("failed_jobs");
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Uuid).IsUnique();
            e.Property(x => x.FailedAt).HasDefaultValueSql("GETDATE()");
        });
    }
}

[System.ComponentModel.DataAnnotations.Schema.Table("failed_jobs")]
public class FailedJob
{
    [System.ComponentModel.DataAnnotations.Schema.Column("id")] public long Id { get; set; }
    [System.ComponentModel.DataAnnotations.Schema.Column("uuid")] public string Uuid { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.Column("connection")] public string Connection { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.Column("queue")] public string Queue { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.Column("payload")] public string Payload { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.Column("exception")] public string Exception { get; set; } = "";
    [System.ComponentModel.DataAnnotations.Schema.Column("failed_at")] public DateTime FailedAt { get; set; }
}
