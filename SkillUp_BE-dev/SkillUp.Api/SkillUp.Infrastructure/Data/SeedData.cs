using SkillUp.Domain.Entities;

namespace SkillUp.Infrastructure.Data
{
    public static class SeedData
    {
        public static async Task SeedAsync(SkillUpDbContext context)
        {
            Console.WriteLine("Starting seed data...");
            // Seed Roles
            if (!context.Roles.Any())
            {
                var roles = new List<Role>
                {
                    new Role { Name = "Admin", Description = "System Administrator", CreatedAt = DateTime.UtcNow },
                    new Role { Name = "Manager", Description = "Department Manager", CreatedAt = DateTime.UtcNow },
                    new Role { Name = "Lecturer", Description = "Course Instructor", CreatedAt = DateTime.UtcNow },
                    new Role { Name = "Employee", Description = "Regular Employee", CreatedAt = DateTime.UtcNow }
                };

                context.Roles.AddRange(roles);
                await context.SaveChangesAsync();
            }

        // Seed Admin User
        if (!context.Users.Any())
        {
            var adminUser = new User
            {
                FullName = "System Administrator",
                Email = "admin@skillup.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Active = true,
                CreatedAt = DateTime.UtcNow
            };

            context.Users.Add(adminUser);
            await context.SaveChangesAsync();

            // Assign Admin role to admin user
            var adminRole = context.Roles.FirstOrDefault(r => r.Name == "Admin");
            if (adminRole != null)
            {
                var userRole = new UserRole
                {
                    UserId = adminUser.UserId,
                    RoleId = adminRole.RoleId
                };
                context.UserRoles.Add(userRole);
                await context.SaveChangesAsync();
            }

            // Create sample users
            var sampleUsers = new List<User>
            {
                new User
                {
                    FullName = "John Manager",
                    Email = "manager@skillup.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager123!"),
                    Active = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    FullName = "Jane Lecturer",
                    Email = "lecturer@skillup.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Lecturer123!"),
                    Active = true,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    FullName = "Bob Employee",
                    Email = "employee@skillup.com",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword("Employee123!"),
                    Active = true,
                    CreatedAt = DateTime.UtcNow
                }
            };

            context.Users.AddRange(sampleUsers);
            await context.SaveChangesAsync();

            // Assign roles to sample users
            var managerRole = context.Roles.FirstOrDefault(r => r.Name == "Manager");
            var lecturerRole = context.Roles.FirstOrDefault(r => r.Name == "Lecturer");
            var employeeRole = context.Roles.FirstOrDefault(r => r.Name == "Employee");

            if (managerRole != null)
            {
                context.UserRoles.Add(new UserRole { UserId = sampleUsers[0].UserId, RoleId = managerRole.RoleId });
            }
            if (lecturerRole != null)
            {
                context.UserRoles.Add(new UserRole { UserId = sampleUsers[1].UserId, RoleId = lecturerRole.RoleId });
            }
            if (employeeRole != null)
            {
                context.UserRoles.Add(new UserRole { UserId = sampleUsers[2].UserId, RoleId = employeeRole.RoleId });
            }

            await context.SaveChangesAsync();
            Console.WriteLine("Seed data completed successfully!");
        }

        if (!context.CourseTypeLookups.Any())
        {
            var defaultCourseTypes = new List<CourseTypeLookup>
            {
                new() { Name = "JavaScript", DisplayOrder = 1 },
                new() { Name = "Python", DisplayOrder = 2 },
                new() { Name = "Java", DisplayOrder = 3 },
                new() { Name = "C#", DisplayOrder = 4 },
                new() { Name = "TypeScript", DisplayOrder = 5 },
                new() { Name = "Go", DisplayOrder = 6 },
                new() { Name = "Rust", DisplayOrder = 7 },
                new() { Name = "Kotlin", DisplayOrder = 8 },
                new() { Name = "Swift", DisplayOrder = 9 },
                new() { Name = "Other", DisplayOrder = 100 }
            };

            context.CourseTypeLookups.AddRange(defaultCourseTypes);
            await context.SaveChangesAsync();
        }

        if (!context.UserLevelLookups.Any())
        {
            var defaultLevels = new List<UserLevelLookup>
            {
                new() { Name = "Intern", DisplayOrder = 1 },
                new() { Name = "Fresher", DisplayOrder = 2 },
                new() { Name = "Junior", DisplayOrder = 3 },
                new() { Name = "Middle", DisplayOrder = 4 },
                new() { Name = "Senior", DisplayOrder = 5 },
                new() { Name = "Other", DisplayOrder = 100 }
            };

            context.UserLevelLookups.AddRange(defaultLevels);
            await context.SaveChangesAsync();
        }
        }
    }
}
