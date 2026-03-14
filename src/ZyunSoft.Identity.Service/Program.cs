using Microsoft.Extensions.Options;

using Vite.AspNetCore;

using ZyunSoft.Identity.Service.Extensions;
using ZyunSoft.Identity.Service.Presentation.Http.Extensions;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddControllers();

builder.Services.AddRazorPages()
	.AddRazorPagesOptions(options =>
	{
		options.RootDirectory = "/Presentation/Http/Razor/Pages";
	});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddViteServices();
builder.Services.AddIdentityServiceDependencies(builder.Configuration);

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
	var isDotNetWatch = Environment.GetEnvironmentVariable("DOTNET_WATCH") == "1";
	if (isDotNetWatch)
	{
		_ = app.UseViteDevelopmentServer(false);
	}

	_ = app.UseSwagger();
	_ = app.UseSwaggerUI();
}
else
{
	_ = app.UseExceptionHandler("/Errors/Server");
}

app.UseRouting();

IOptions<RequestLocalizationOptions> localizationOptions =
	app.Services.GetRequiredService<IOptions<RequestLocalizationOptions>>();

app.UseRequestLocalization(localizationOptions.Value);
app.UseWebSockets();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseStatusCodePagesWithReExecute("/Errors/Client", "?statusCode={0}");

app.MapControllers();
app.MapIdentityHealthChecks(app.Environment);
app.MapRazorPages();

app.Run();
