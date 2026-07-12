using System.Text.Json;
using System.Text.Json.Serialization;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace ZyunSoft.Identity.Service.Platform.Extensions;

internal static class HealthCheckEndpointRouteBuilderExtensions
{
	private static readonly JsonSerializerOptions HealthCheckJsonSerializerOptions = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	internal static IEndpointRouteBuilder MapIdentityHealthChecks(this IEndpointRouteBuilder endpoints, IHostEnvironment environment)
	{
		_ = endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
		{
			Predicate = _ => false
		});

		_ = endpoints.MapHealthChecks("/health/ready", new HealthCheckOptions
		{
			Predicate = check => check.Tags.Contains("ready"),
			ResponseWriter = async (context, report) =>
			{
				context.Response.ContentType = "application/json; charset=utf-8";
				var includeDescription = environment.IsDevelopment();

				var payload = new
				{
					status = report.Status.ToString(),
					entries = report.Entries.ToDictionary(
						entry => entry.Key,
						entry => new
						{
							status = entry.Value.Status.ToString(),
							description = includeDescription ? (entry.Value.Description ?? entry.Value.Exception?.Message) : null,
							duration = entry.Value.Duration.TotalMilliseconds
						})
				};

				await context.Response.WriteAsJsonAsync(payload, HealthCheckJsonSerializerOptions);
			}
		});

		return endpoints;
	}
}
