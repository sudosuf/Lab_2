using Audio;

var builder = WebApplication.CreateBuilder(args);

// Регистрируем настройки и сервисы до создания приложения.
builder.Services.AddDatabase();
builder.Services.AddJwtService(builder.Configuration);
builder.Services.AddScoped<AuthLogic>();
builder.Services.AddScoped<AudioLogic>();
builder.Services.AddControllers();

var app = builder.Build();

// При первом запуске создаём необходимые таблицы SQLite.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<Database>().Initialize();
}

app.UseAuthentication();
app.UseAuthorization();

// Подключаем контроллеры API.
app.MapControllers();

app.Run();
