using Microsoft.EntityFrameworkCore;
using RunPlcNet.Domain.Entities;

namespace RunPlcNet.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public DbSet<PlcInfo> PlcInfos => Set<PlcInfo>();
    public DbSet<PlcAddr> PlcAddrs => Set<PlcAddr>();
    public DbSet<PlcRun> PlcRuns => Set<PlcRun>();
    public DbSet<PlcRunDetail> PlcRunDetails => Set<PlcRunDetail>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlcInfo>(b =>
        {
            b.ToTable("plc_info");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.IpAddr).HasColumnName("ip_addr").IsRequired();
            b.Property(x => x.PortNo).HasColumnName("port_no").IsRequired();
            b.HasIndex(x => new { x.IpAddr, x.PortNo }).IsUnique();
        });

        modelBuilder.Entity<PlcAddr>(b =>
        {
            b.ToTable("plc_addr");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.PlcNo).HasColumnName("plc_no").IsRequired();
            b.Property(x => x.Name).HasColumnName("name").IsRequired();
            b.Property(x => x.Type).HasColumnName("type").IsRequired();
            b.Property(x => x.PlcInfoId).HasColumnName("plc_info_id").IsRequired();

            b.HasIndex(x => new { x.PlcInfoId, x.PlcNo }).IsUnique();
            b.HasOne(x => x.PlcInfo)
                .WithMany(x => x.PlcAddrs)
                .HasForeignKey(x => x.PlcInfoId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PlcRun>(b =>
        {
            b.ToTable("plc_run");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.Name).HasColumnName("name").IsRequired();
            b.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<PlcRunDetail>(b =>
        {
            b.ToTable("plc_run_detail");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).HasColumnName("id");
            b.Property(x => x.PlcRunId).HasColumnName("plc_run_id").IsRequired();
            b.Property(x => x.PlcAddrId).HasColumnName("plc_addr_id").IsRequired();
            b.Property(x => x.SortNo).HasColumnName("sort_no").IsRequired();
            b.Property(x => x.PlcValue).HasColumnName("plc_value").IsRequired();
            b.Property(x => x.TimeOutSecond).HasColumnName("time_out_second").IsRequired();

            b.HasOne(x => x.PlcRun)
                .WithMany(x => x.Details)
                .HasForeignKey(x => x.PlcRunId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(x => x.PlcAddr)
                .WithMany()
                .HasForeignKey(x => x.PlcAddrId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
