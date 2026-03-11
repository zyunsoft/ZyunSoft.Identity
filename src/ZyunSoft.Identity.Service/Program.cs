WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddAuthorization();
builder.Services.AddOpenApi();

WebApplication app = builder.Build();

if (app.Environment.IsDevelopment())
{
	_ = app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapGet("/health", static () =>
{
	return Results.Ok(new
	{
		service = "ZyunSoft.Identity.Service",
		status = "Статусний"
	});
})
.WithName("Health");

app.Run();
