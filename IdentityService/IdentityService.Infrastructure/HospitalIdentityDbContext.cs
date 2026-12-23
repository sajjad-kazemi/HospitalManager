using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace IdentityService.Infrastructure
{
    public class HospitalIdentityDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
    {
        public HospitalIdentityDbContext(DbContextOptions<HospitalIdentityDbContext> options)
            : base(options)
        {
        }

        public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
        public DbSet<RolePermissionSet> RolePermissionSets => Set<RolePermissionSet>();

        public DbSet<HospitalManager.Auditing.AuditEntry> AuditEntries => Set<HospitalManager.Auditing.AuditEntry>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.Entity<RolePermissionSet>().HasKey(row => row.RoleId);
            builder.Entity<RolePermissionSet>().HasOne<IdentityRole<Guid>>().WithOne()
                .HasForeignKey<RolePermissionSet>(row => row.RoleId);
            builder.Entity<RolePermissionSet>().Property(row => row.Version).IsConcurrencyToken();
            builder.Entity<RolePermission>().HasKey(row => new { row.RoleId, row.PermissionKey });
            builder.Entity<RolePermission>().Property(row => row.PermissionKey).HasMaxLength(64);
            builder.Entity<RolePermission>().HasOne<RolePermissionSet>().WithMany()
                .HasForeignKey(row => row.RoleId);
            builder.Entity<ApplicationUser>().Property(user => user.IsActive).HasDefaultValue(true);
        }
    }
}
