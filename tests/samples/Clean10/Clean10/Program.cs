using Clean10;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient<PortClient>(c => c.BaseAddress = new Uri("http://localhost/"));
builder.Services.AddOptions<PortOptions>().BindConfiguration("Ports");
builder.Services.AddSingleton<PortService>();

var app = builder.Build();
app.MapGet("ports/{id:int}", (int id, PortService service, CancellationToken cancellationToken) => service.FindAsync(id, cancellationToken));
app.Run();
