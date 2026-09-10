using Coravel;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using SecurePass.Models;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

var redisConnectionString = builder.Configuration.GetConnectionString("Redis");

builder.Services.AddScheduler();

builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
    ConnectionMultiplexer.Connect(redisConnectionString!));

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddSingleton<IMongoDatabase>(_ =>
{
    var connectionString = builder.Configuration["MONGO:URI"];

    return new MongoClient(connectionString).GetDatabase("SecurePass");
});

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

var app = builder.Build();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// MongoDB
var database = app.Services.GetRequiredService<IMongoDatabase>();

var users = database.GetCollection<User>("users");
var passwords = database.GetCollection<Password>("passwords");

// var emailIndex = new CreateIndexModel<User>(
//     Builders<User>.IndexKeys.Ascending(x => x.Email),
//     new CreateIndexOptions
//     {
//         Unique = true
//     }
// );

// users.Indexes.CreateOne(emailIndex);

app.Services.UseScheduler(scheduler =>
{
    scheduler.Schedule(async () =>
    {
        var idsToDelete = await users.AsQueryable()
            .Where(user => user.lastUse >= DateTime.UtcNow.AddDays(-30))
            .GroupJoin(passwords.AsQueryable(),
                u => u.Id.ToString(),
                p => p.UserId,
                (u, p) => new { u.Id, PasswordCount = p.Count() })
            .Where(x => x.PasswordCount == 0)
            .Select(x => x.Id)
            .ToListAsync();

        if (idsToDelete.Count() != 0)
        {
            await users.DeleteManyAsync(u => idsToDelete.Contains(u.Id));
        }

    }).Daily();
});

app.UseAuthentication();
app.UseAuthorization();

var redis = app.Services.GetRequiredService<IConnectionMultiplexer>();
IDatabase db = redis.GetDatabase();

SecurePaths paths = new(["dashboard"]);

app.Use(async (context, next) =>
{
    bool isLogedIn = await AuthExtension.IsLoggedInAsync(context, db);
    if (paths.IsSecurePath(context))
    {
        if (!isLogedIn)
        {
            context.Response.Redirect("/login");
            return;
        }
        await next();
        return;
    }

    await next();
    return;
});

app.MapControllers();

app.MapReverseProxy();

app.Run();