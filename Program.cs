using AudioApi;

var builder = WebApplication.CreateBuilder(args);

// Регистрируем настройки и сервисы до создания приложения.
builder.Services.AddDatabase();
builder.Services.AddJwtService(builder.Configuration);

var app = builder.Build();

// При первом запуске создаём необходимые таблицы SQLite.
app.Services.GetRequiredService<Database>().Initialize();

app.UseAuthentication();
app.UseAuthorization();

// Каждый класс подключает свою группу адресов API.
AuthApi.MapEndpoints(app);
AudioWorker.MapEndpoints(app);

app.Run();
