using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PatientService.Domain.Entities;

namespace PatientService.Infrastructure.Configurations;

public sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems");
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).HasMaxLength(40);
        builder.Property(item => item.Destination).HasMaxLength(40).IsRequired();
        builder.Property(item => item.Title).HasMaxLength(100).IsRequired();
        builder.Property(item => item.RowVersion).IsRowVersion();
        builder.HasMany(item => item.Roles).WithOne()
            .HasForeignKey(role => role.MenuItemId);
        builder.HasData(
            new { Id = "patients", Destination = "patients", Title = "بیماران", SortOrder = 10, IsVisible = true },
            new { Id = "admissions", Destination = "admissions", Title = "پذیرش‌ها", SortOrder = 11, IsVisible = true },
            new { Id = "transfers", Destination = "transfers", Title = "انتقال‌ها", SortOrder = 12, IsVisible = true },
            new { Id = "discharges", Destination = "discharges", Title = "ترخیص‌ها", SortOrder = 13, IsVisible = true },
            new { Id = "departments", Destination = "departments", Title = "بخش‌های بیمارستان", SortOrder = 14, IsVisible = true },
            new { Id = "users", Destination = "users", Title = "مدیریت کاربران", SortOrder = 20, IsVisible = true },
            new { Id = "permissions", Destination = "permissions", Title = "مدیریت دسترسی‌ها", SortOrder = 25, IsVisible = true },
            new { Id = "menu", Destination = "menu", Title = "مدیریت منو", SortOrder = 30, IsVisible = true });
    }
}

public sealed class MenuItemRoleConfiguration : IEntityTypeConfiguration<MenuItemRole>
{
    public void Configure(EntityTypeBuilder<MenuItemRole> builder)
    {
        builder.ToTable("MenuItemRoles");
        builder.HasKey(role => new { role.MenuItemId, role.Role });
        builder.Property(role => role.Role).HasMaxLength(40);
        builder.HasData(
            new MenuItemRole { MenuItemId = "patients", Role = "Admin" },
            new MenuItemRole { MenuItemId = "patients", Role = "Receptionist" },
            new MenuItemRole { MenuItemId = "patients", Role = "Doctor" },
            new MenuItemRole { MenuItemId = "patients", Role = "Nurse" },
            new MenuItemRole { MenuItemId = "admissions", Role = "Admin" },
            new MenuItemRole { MenuItemId = "admissions", Role = "Doctor" },
            new MenuItemRole { MenuItemId = "admissions", Role = "Nurse" },
            new MenuItemRole { MenuItemId = "admissions", Role = "Receptionist" },
            new MenuItemRole { MenuItemId = "transfers", Role = "Admin" },
            new MenuItemRole { MenuItemId = "transfers", Role = "Doctor" },
            new MenuItemRole { MenuItemId = "transfers", Role = "Nurse" },
            new MenuItemRole { MenuItemId = "discharges", Role = "Admin" },
            new MenuItemRole { MenuItemId = "discharges", Role = "Doctor" },
            new MenuItemRole { MenuItemId = "discharges", Role = "Nurse" },
            new MenuItemRole { MenuItemId = "discharges", Role = "Receptionist" },
            new MenuItemRole { MenuItemId = "departments", Role = "Admin" },
            new MenuItemRole { MenuItemId = "departments", Role = "Doctor" },
            new MenuItemRole { MenuItemId = "departments", Role = "Nurse" },
            new MenuItemRole { MenuItemId = "departments", Role = "Receptionist" },
            new MenuItemRole { MenuItemId = "users", Role = "Admin" },
            new MenuItemRole { MenuItemId = "permissions", Role = "Admin" },
            new MenuItemRole { MenuItemId = "menu", Role = "Admin" });
    }
}
