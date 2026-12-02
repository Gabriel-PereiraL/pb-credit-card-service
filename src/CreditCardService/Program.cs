using CreditCardService;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var databasePath = builder.Configuration["Database:Path"] ?? "data/cards.db";
Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
builder.Services.AddDbContext<CardDb>(options => options.UseSqlite(new SqliteConnectionStringBuilder
    { DataSource = databasePath, DefaultTimeout = 5 }.ToString()));
builder.Services.AddSingleton<RabbitMq>();
builder.Services.AddScoped<IssueCards>();
builder.Services.AddHostedService<CardConsumer>();
var app = builder.Build();
using (var scope = app.Services.CreateScope()) scope.ServiceProvider.GetRequiredService<CardDb>().Database.EnsureCreated();
app.MapGet("/api/v1/cartoes/{clienteId:guid}", async (Guid clienteId, CardDb db, CancellationToken cancellationToken) =>
    Results.Ok(await db.Cards.AsNoTracking().Where(x => x.ClienteId == clienteId).OrderBy(x => x.Posicao).ToListAsync(cancellationToken)));
app.Run();
