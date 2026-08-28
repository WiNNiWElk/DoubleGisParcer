using DoubleGisParser.Data;
using DoubleGisParser.Models;
using DoubleGisParser.Services;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;

var builder = WebApplication.CreateBuilder(args);

builder.Configuration
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .AddJsonFile("appsettings.Secrets.json", optional: true, reloadOnChange: true);  // 👈 ВАЖНО!

builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection"))
);

builder.Services.AddHttpClient<IDoubleGisService, DoubleGisService>();

builder.Services.AddScoped<INotificationService, TelegramNotificationService>();

builder.Services.Configure<DoubleGisApiSettings>(builder.Configuration.GetSection("DoubleGisApi"));

builder.Services.AddSingleton<ITelegramBotClient>(provider =>
{
    var token = builder.Configuration["Telegram:BotToken"]?? throw new Exception("BotToken не найден");
    return new TelegramBotClient(token);

});

builder.Services.AddScoped<TelegramBotService>(provider =>
{
    var botClient = provider.GetRequiredService<ITelegramBotClient>();
    var parcerService = provider.GetRequiredService<IDoubleGisService>();
    var logger = provider.GetRequiredService<ILogger<TelegramBotService>>();
    var notificationService = provider.GetRequiredService<INotificationService>();
    return new TelegramBotService(botClient, parcerService, notificationService, logger);
});

builder.Services.AddControllers();

var app = builder.Build();

app.MapControllers();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

using (var scope = app.Services.CreateScope())
{
    var botService = scope.ServiceProvider.GetRequiredService<TelegramBotService>();
    await botService.StartAsync();
}

app.Run();
