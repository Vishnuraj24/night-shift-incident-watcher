using WatcherApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register watcher services
builder.Services.AddSingleton<ICheckpointService, CheckpointService>();
builder.Services.AddSingleton<IIncidentsService, IncidentsService>();
builder.Services.AddTransient<ICheckRunner, CheckRunner>();
builder.Services.AddHttpClient<IAgentRunner, OmegaAgentRunner>();
builder.Services.AddHostedService<LogWatcherBackgroundService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
