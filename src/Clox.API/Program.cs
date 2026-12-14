using Clox.AI;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCloxAI(builder.Configuration);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new
{
    Service = "Clox.API",
    Status = "Healthy",
    Framework = Environment.Version.ToString()
}));

app.Run();