using Microsoft.EntityFrameworkCore;
using invoice-api.Data;
using invoice-api.Repositories;
using invoice-api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddDbContext<InvoiceContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IInvoiceRepository, InvoiceRepository>();

builder.Services.AddScoped<IInvoiceService, InvoiceService>();
builder.Services.AddScoped<IInventoryService, InventoryService>();
builder.Services.AddScoped<ISagaService, SagaService>();

builder.Services.AddHttpClient<IInventoryService, InventoryService>(client =>
{
    var baseUrl = builder.Configuration["InventoryService:BaseUrl"];
    client.BaseAddress = new Uri(baseUrl ?? "http://localhost:8081");
    client.Timeout = TimeSpan.FromSeconds(30);
});


builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
{
    try
    {
        using (var scope = app.Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<NotaFiscalContext>();
            context.Database.EnsureCreated();
            Console.WriteLine("✅ Banco de dados inicializado com sucesso");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"⚠️  Aviso: Não foi possível conectar ao banco de dados: {ex.Message}");
        Console.WriteLine("   A aplicação continuará funcionando, mas algumas funcionalidades podem não estar disponíveis.");
    }
}

app.Run();
