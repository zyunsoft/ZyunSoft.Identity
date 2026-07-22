using Microsoft.Extensions.Options;

using Vite.AspNetCore;

using ZyunSoft.Identity.Service.Extensions;
using ZyunSoft.Identity.Service.Http.Extensions;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddHealthChecks();
builder.Services.AddControllers();
builder.Services.AddHttpClient();

builder.Services.AddRazorPages()
	.AddRazorPagesOptions(options =>
	{
		options.RootDirectory = "/Razor/Pages";
	});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddViteServices();
builder.Services.AddIdentityServiceDependencies(builder.Configuration);

WebApplication app = builder.Build();

app.UseIdentityServiceDependencies();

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
app.UseStatusCodePagesWithReExecute("/Errors/Client", "?statusCode={0}");
app.UseWebSockets();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapAuthFlowWebSocketEndpoint();
app.MapSessionWebSocketEndpoint();
app.MapUserAuthorizationRequestWebSocketEndpoint();
app.MapRazorPages();

app.Run();
