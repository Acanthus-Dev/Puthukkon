using Modern10.WebApi;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddHttpClient<PortClient>(c => c.BaseAddress = new Uri("http://localhost/"));
builder.Services.AddSingleton<PortService>();

var app = builder.Build();
app.MapControllers();
app.Run();
