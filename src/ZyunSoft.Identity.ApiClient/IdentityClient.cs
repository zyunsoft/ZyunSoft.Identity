using System.Net.Http.Json;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;

namespace ZyunSoft.Identity.ApiClient;

/// <summary>Типізований клієнт Identity для цільового проєкта.</summary>
public sealed class IdentityClient(HttpClient httpClient, Guid projectExternalId, string projectSecret)
{
	/// <summary>Створює auth flow для браузерного клієнта.</summary>
	public async Task<AuthFlowStartDto> StartAuthFlowAsync(string clientIpAddress, CancellationToken cancellationToken = default)
	{
		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "api/auth-flows");
		request.Content = JsonContent.Create(new StartAuthFlowRequestDto(clientIpAddress));
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync<AuthFlowStartDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty auth flow response.");
	}

	/// <summary>Підтверджує доставлений flow і створює сесію цільового проєкта.</summary>
	public async Task<SessionCredentialsDto> ConfirmAuthFlowAsync(Guid flowId, CancellationToken cancellationToken = default)
	{
		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, $"api/auth-flows/{flowId:D}/confirm");
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		_ = response.EnsureSuccessStatusCode();
		return await response.Content.ReadFromJsonAsync<SessionCredentialsDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty session response.");
	}

	/// <summary>Формує URL першого відкриття flow у браузері.</summary>
	public Uri CreateAuthFlowUri(AuthFlowStartDto flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		return new Uri(httpClient.BaseAddress ?? throw new InvalidOperationException("Identity base address is not configured."),
			$"auth/{flow.FlowId:D}?flowSecret={Uri.EscapeDataString(flow.Secret)}");
	}

	private HttpRequestMessage CreateRequest(HttpMethod method, string requestUri)
	{
		if (string.IsNullOrWhiteSpace(projectSecret))
		{
			throw new InvalidOperationException("Project secret is not configured.");
		}

		HttpRequestMessage request = new(method, requestUri);
		request.Headers.Add(ProjectAuthenticationHeaderNames.ProjectExternalId, projectExternalId.ToString("D"));
		request.Headers.Add(ProjectAuthenticationHeaderNames.ProjectSecret, projectSecret);
		return request;
	}
}
