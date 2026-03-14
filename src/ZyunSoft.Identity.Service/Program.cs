using Microsoft.Extensions.Options;

using Vite.AspNetCore;

using ZyunSoft.Identity.Service.Extensions;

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
builder.Services.AddViteServices(options =>
{
	options.Base = "dist";
	options.Manifest = ".vite/manifest.json";
});
builder.Services.AddIdentityServiceDependencies(builder.Configuration);

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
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
app.UseAuthentication();
app.UseAuthorization();
app.UseStatusCodePagesWithReExecute("/Errors/Client", "?statusCode={0}");

app.MapControllers();
app.MapHealthChecks("/health/live", new() { Predicate = _ => false });
app.MapHealthChecks("/health/ready", new() { Predicate = check => check.Tags.Contains("ready") });

app.MapStaticAssets();
app.MapRazorPages();

app.Run();
