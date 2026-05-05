using ChessSimulator.Application.Services;
using ChessSimulator.Domain.Models;
using ChessSimulator.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<IChessRepo, InMemoryChessRepository>();

builder.Services.AddSingleton<MoveValidator>();

builder.Services.AddControllers();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAngularApp", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAngularApp");

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();
app.Run();
