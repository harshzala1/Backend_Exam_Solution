using BackendApiExam.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("myConnection")));

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "BackendApiExam", Version = "v1" });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter 'Bearer {token}'"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            new string[] {}
        }
    });
});

var app = builder.Build();

// ===== DATA SEEDER =====
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // Only seed if harshzala user doesn't exist yet
    if (!db.Users.Any(u => u.Email == "harshzala@gmail.com"))
    {
        // Ensure roles exist (they come from migration seed, but just in case)
        if (!db.Roles.Any())
        {
            db.Roles.AddRange(
                new BackendApiExam.Models.Role { Id = 1, Name = "MANAGER" },
                new BackendApiExam.Models.Role { Id = 2, Name = "SUPPORT" },
                new BackendApiExam.Models.Role { Id = 3, Name = "USER" }
            );
            db.SaveChanges();
        }

        // --- Users ---
        var harsh = new BackendApiExam.Models.User
        {
            Name = "Harsh Zala",
            Email = "harshzala@gmail.com",
            Password = BCrypt.Net.BCrypt.HashPassword("harsh123"),
            RoleId = 1, // MANAGER
            CreatedAt = DateTime.Now
        };

        var supportUser = new BackendApiExam.Models.User
        {
            Name = "Ravi Patel",
            Email = "ravi.patel@gmail.com",
            Password = BCrypt.Net.BCrypt.HashPassword("ravi123"),
            RoleId = 2, // SUPPORT
            CreatedAt = DateTime.Now
        };

        var regularUser1 = new BackendApiExam.Models.User
        {
            Name = "Priya Sharma",
            Email = "priya.sharma@gmail.com",
            Password = BCrypt.Net.BCrypt.HashPassword("priya123"),
            RoleId = 3, // USER
            CreatedAt = DateTime.Now
        };

        var regularUser2 = new BackendApiExam.Models.User
        {
            Name = "Amit Desai",
            Email = "amit.desai@gmail.com",
            Password = BCrypt.Net.BCrypt.HashPassword("amit123"),
            RoleId = 3, // USER
            CreatedAt = DateTime.Now
        };

        db.Users.AddRange(harsh, supportUser, regularUser1, regularUser2);
        db.SaveChanges();

        // --- Tickets ---
        var ticket1 = new BackendApiExam.Models.Ticket
        {
            Title = "Login page not loading",
            Description = "The login page shows a blank white screen on Chrome browser after the latest update.",
            Status = BackendApiExam.Models.TicketStatus.OPEN,
            Priority = BackendApiExam.Models.TicketPriority.HIGH,
            CreatedBy = regularUser1.Id,
            AssignedTo = supportUser.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-3)
        };

        var ticket2 = new BackendApiExam.Models.Ticket
        {
            Title = "Password reset email not received",
            Description = "Users are reporting that they are not receiving password reset emails even after multiple attempts.",
            Status = BackendApiExam.Models.TicketStatus.IN_PROGRESS,
            Priority = BackendApiExam.Models.TicketPriority.MEDIUM,
            CreatedBy = regularUser2.Id,
            AssignedTo = supportUser.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-5)
        };

        var ticket3 = new BackendApiExam.Models.Ticket
        {
            Title = "Dashboard charts not displaying",
            Description = "The analytics dashboard charts are broken and showing error messages instead of data visualizations.",
            Status = BackendApiExam.Models.TicketStatus.RESOLVED,
            Priority = BackendApiExam.Models.TicketPriority.LOW,
            CreatedBy = regularUser1.Id,
            AssignedTo = supportUser.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-7)
        };

        var ticket4 = new BackendApiExam.Models.Ticket
        {
            Title = "API rate limiting issue",
            Description = "The API is returning 429 errors even though the request count is well below the documented rate limits.",
            Status = BackendApiExam.Models.TicketStatus.OPEN,
            Priority = BackendApiExam.Models.TicketPriority.HIGH,
            CreatedBy = regularUser2.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-1)
        };

        var ticket5 = new BackendApiExam.Models.Ticket
        {
            Title = "Profile picture upload fails",
            Description = "Uploading profile pictures larger than 2MB results in a server error without any user-friendly message.",
            Status = BackendApiExam.Models.TicketStatus.CLOSED,
            Priority = BackendApiExam.Models.TicketPriority.MEDIUM,
            CreatedBy = regularUser1.Id,
            AssignedTo = supportUser.Id,
            CreatedAt = DateTime.UtcNow.AddDays(-10)
        };

        db.Tickets.AddRange(ticket1, ticket2, ticket3, ticket4, ticket5);
        db.SaveChanges();

        // --- Comments ---
        db.TicketComments.AddRange(
            new BackendApiExam.Models.TicketComment
            {
                TicketId = ticket1.Id,
                UserId = supportUser.Id,
                Comment = "I can reproduce this issue. Investigating the root cause now.",
                CreatedAt = DateTime.Now.AddDays(-2)
            },
            new BackendApiExam.Models.TicketComment
            {
                TicketId = ticket1.Id,
                UserId = regularUser1.Id,
                Comment = "Please prioritize this, it's blocking our team from working.",
                CreatedAt = DateTime.Now.AddDays(-2).AddHours(3)
            },
            new BackendApiExam.Models.TicketComment
            {
                TicketId = ticket2.Id,
                UserId = supportUser.Id,
                Comment = "Checking the email service logs for delivery failures.",
                CreatedAt = DateTime.Now.AddDays(-4)
            },
            new BackendApiExam.Models.TicketComment
            {
                TicketId = ticket3.Id,
                UserId = supportUser.Id,
                Comment = "Fixed the chart rendering library version mismatch. Please verify.",
                CreatedAt = DateTime.Now.AddDays(-5)
            },
            new BackendApiExam.Models.TicketComment
            {
                TicketId = ticket5.Id,
                UserId = harsh.Id,
                Comment = "This has been fixed by increasing the upload limit. Closing the ticket.",
                CreatedAt = DateTime.Now.AddDays(-8)
            }
        );
        db.SaveChanges();

        // --- Status Logs ---
        db.TicketStatusLogs.AddRange(
            new BackendApiExam.Models.TicketStatusLog
            {
                TicketId = ticket2.Id,
                OldStatus = BackendApiExam.Models.TicketStatus.OPEN,
                NewStatus = BackendApiExam.Models.TicketStatus.IN_PROGRESS,
                ChangedBy = supportUser.Id,
                ChangedAt = DateTime.Now.AddDays(-4)
            },
            new BackendApiExam.Models.TicketStatusLog
            {
                TicketId = ticket3.Id,
                OldStatus = BackendApiExam.Models.TicketStatus.OPEN,
                NewStatus = BackendApiExam.Models.TicketStatus.IN_PROGRESS,
                ChangedBy = supportUser.Id,
                ChangedAt = DateTime.Now.AddDays(-6)
            },
            new BackendApiExam.Models.TicketStatusLog
            {
                TicketId = ticket3.Id,
                OldStatus = BackendApiExam.Models.TicketStatus.IN_PROGRESS,
                NewStatus = BackendApiExam.Models.TicketStatus.RESOLVED,
                ChangedBy = supportUser.Id,
                ChangedAt = DateTime.Now.AddDays(-5)
            },
            new BackendApiExam.Models.TicketStatusLog
            {
                TicketId = ticket5.Id,
                OldStatus = BackendApiExam.Models.TicketStatus.OPEN,
                NewStatus = BackendApiExam.Models.TicketStatus.IN_PROGRESS,
                ChangedBy = supportUser.Id,
                ChangedAt = DateTime.Now.AddDays(-9)
            },
            new BackendApiExam.Models.TicketStatusLog
            {
                TicketId = ticket5.Id,
                OldStatus = BackendApiExam.Models.TicketStatus.IN_PROGRESS,
                NewStatus = BackendApiExam.Models.TicketStatus.RESOLVED,
                ChangedBy = supportUser.Id,
                ChangedAt = DateTime.Now.AddDays(-8)
            },
            new BackendApiExam.Models.TicketStatusLog
            {
                TicketId = ticket5.Id,
                OldStatus = BackendApiExam.Models.TicketStatus.RESOLVED,
                NewStatus = BackendApiExam.Models.TicketStatus.CLOSED,
                ChangedBy = harsh.Id,
                ChangedAt = DateTime.Now.AddDays(-8)
            }
        );
        db.SaveChanges();

        Console.WriteLine("=== Database seeded successfully! ===");
    }
    else
    {
        Console.WriteLine("=== Database already seeded, skipping... ===");
    }
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();