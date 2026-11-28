using Platform.Security;
using Platform.ServiceDefaults;
var builder=WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();builder.AddPlatformSecurity("payments-api");builder.Services.AddControllers();
var app=builder.Build();app.UsePlatformSecurity();app.MapControllers();app.MapDefaultEndpoints();app.Run();
