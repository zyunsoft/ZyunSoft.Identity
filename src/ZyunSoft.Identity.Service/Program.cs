using Microsoft.Extensions.Options;

using Vite.AspNetCore;

using ZyunSoft.Identity.Service.Extensions;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddControllers();
builder.Services.AddHttpClient();

builder.Services.AddRazorPages()
	.AddRazorPagesOptions(options =>
	{
		options.RootDirectory = "/Presentation/Razor/Pages";
	});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddViteServices();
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
app.UseWebSockets();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseStatusCodePagesWithReExecute("/Errors/Client", "?statusCode={0}");

app.MapControllers();
app.MapRazorPages();
app.UseIdentityServiceDependencies();

app.Run();
