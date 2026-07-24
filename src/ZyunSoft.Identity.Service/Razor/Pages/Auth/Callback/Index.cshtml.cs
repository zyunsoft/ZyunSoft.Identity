using System.Text.Json;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.AuthFlow.Exceptions;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.AddProvider;
using ZyunSoft.Identity.Service.Features.AuthFlow.Steps.Registration;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Mapping;
using ZyunSoft.Identity.Service.Razor.Pages.Auth.Resources;
using ZyunSoft.Identity.Service.Razor.Services.AuthFlow;
using ZyunSoft.Identity.Service.Razor.Services.ExternalAuthentication;
using ZyunSoft.Identity.Service.SharedKernel.Enums;
using ZyunSoft.Identity.Service.SharedKernel.Exceptions;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Lifecycle;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Provider;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Registration;

using AuthFlowAggregate = ZyunSoft.Identity.Service.Features.AuthFlow.AuthFlow;

namespace ZyunSoft.Identity.Service.Razor.Pages.Auth.Callback;

/// <summary>
/// Приймає OAuth-повернення від зовнішніх провайдерів.
/// </summary>
[AllowAnonymous]
public sealed class IndexModel(
	ExternalAuthenticationStateService externalAuthenticationStateService,
	ExternalAuthenticationProviders externalAuthenticationProviders,
	RenewAuthFlowWorkflow renewAuthFlowWorkflow,
	CompleteAuthenticationWorkflow completeAuthenticationWorkflow,
	CompleteRegistrationWorkflow completeRegistrationWorkflow,
	CompleteAddProviderWorkflow completeAddProviderWorkflow,
	AuthFlowBrowserContext authFlowBrowserContext,
	ProjectRepository projectRepository,
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	IStringLocalizer<AuthResource> localizer) : PageModel
{
	/// <summary>
	/// Обробляє OAuth callback від провайдера.
	/// </summary>
	/// <param name="providerName">Назва провайдера з URL.</param>
	/// <param name="code">Одноразовий OAuth-код.</param>
	/// <param name="state">Захищений стан OAuth-запиту.</param>
	/// <param name="error">Код відмови від провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Результат callback-запиту.</returns>
	public async Task<IActionResult> OnGetAsync(
		string providerName,
		string? code,
		string? state,
		string? error,
		CancellationToken cancellationToken)
	{
		if (!TryGetProvider(providerName, out Provider routeProvider)
			|| string.IsNullOrWhiteSpace(state))
		{
			return BadRequest();
		}

		ExternalAuthenticationState? callbackState = await externalAuthenticationStateService.TakeAsync(
			state,
			cancellationToken);
		if (callbackState is null)
		{
			return BadRequest();
		}

		if (callbackState.Provider != routeProvider)
		{
			return BadRequest();
		}

		AuthFlowAggregate? flow = null;

		try
		{
			flow = await renewAuthFlowWorkflow.ExecuteAsync(
				new AuthFlowId(callbackState.FlowId),
				cancellationToken);
			if (!authFlowBrowserContext.HasAccess(flow))
			{
				return NotFound();
			}
			if (!string.IsNullOrWhiteSpace(error) || string.IsNullOrWhiteSpace(code))
			{
				if (await IsIdentityAddProviderFlowAsync(flow, cancellationToken))
				{
					return RedirectToSettings(localizer["ExternalAuthenticationCancelled"].Value);
				}
				return RedirectToFlow(flow.Id, localizer["ExternalAuthenticationCancelled"].Value);
			}

			ExternalAuthenticationProvider provider = externalAuthenticationProviders.Get(routeProvider);
			if (!provider.IsConfigured)
			{
				return NotFound();
			}

			ProviderIdentity providerIdentity = await provider.GetProviderIdentityAsync(
				code,
				callbackState.CodeVerifier,
				GetCallbackUri(routeProvider),
				cancellationToken);
			AuthFlowAggregate completedFlow = await CompleteAsync(flow, providerIdentity, cancellationToken);
			if (completedFlow.Step is AddProviderConfirmationStep
				&& await IsIdentityProjectAsync(completedFlow, cancellationToken))
			{
				return RedirectToPage("/Settings/Index");
			}
			return RedirectToFlow(completedFlow.Id);
		}
		catch (AuthFlowNotFoundException)
		{
			return NotFound();
		}
		catch (AuthFlowExpiredException)
		{
			return StatusCode(StatusCodes.Status410Gone);
		}
		catch (DomainException exception) when (flow is not null)
		{
			if (await IsIdentityAddProviderFlowAsync(flow, cancellationToken))
			{
				return RedirectToSettings(ExternalAuthenticationErrorMessageMapper.Map(exception, localizer));
			}
			return RedirectToFlow(flow.Id, ExternalAuthenticationErrorMessageMapper.Map(exception, localizer));
		}
		catch (HttpRequestException)
		{
			if (flow is not null && await IsIdentityAddProviderFlowAsync(flow, cancellationToken))
			{
				return RedirectToSettings(localizer["ExternalAuthenticationFailed"].Value);
			}
			return flow is null
				? StatusCode(StatusCodes.Status502BadGateway)
				: RedirectToFlow(flow.Id, localizer["ExternalAuthenticationFailed"].Value);
		}
		catch (SecurityTokenException) when (flow is not null)
		{
			if (await IsIdentityAddProviderFlowAsync(flow, cancellationToken))
			{
				return RedirectToSettings(localizer["ExternalAuthenticationResponseInvalid"].Value);
			}
			return RedirectToFlow(flow.Id, localizer["ExternalAuthenticationResponseInvalid"].Value);
		}
		catch (JsonException) when (flow is not null)
		{
			if (await IsIdentityAddProviderFlowAsync(flow, cancellationToken))
			{
				return RedirectToSettings(localizer["ExternalAuthenticationFailed"].Value);
			}
			return RedirectToFlow(flow.Id, localizer["ExternalAuthenticationFailed"].Value);
		}
	}

	private async Task<AuthFlowAggregate> CompleteAsync(
		AuthFlowAggregate flow,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken)
	{
		return flow.Step switch
		{
			AuthenticationStep => await completeAuthenticationWorkflow.ExecuteAsync(
				flow.Id,
				providerIdentity,
				cancellationToken),
			RegistrationStep => await completeRegistrationWorkflow.ExecuteAsync(
				flow.Id,
				providerIdentity,
				cancellationToken),
			AddProviderStep => await completeAddProviderWorkflow.ExecuteAsync(
				flow.Id,
				providerIdentity,
				cancellationToken),
			_ => throw new AuthFlowInvalidTransitionException()
		};
	}

	private RedirectToPageResult RedirectToFlow(AuthFlowId flowId, string? error = null)
	{
		if (!string.IsNullOrWhiteSpace(error))
		{
			TempData["ExternalAuthenticationError"] = error;
		}

		return RedirectToPage("/Auth/Flow/Index", new { flowId = flowId.Value });
	}

	private async Task<bool> IsIdentityProjectAsync(AuthFlowAggregate flow, CancellationToken cancellationToken)
	{
		Project project = await projectRepository.GetByIdAsync(flow.ProjectId, cancellationToken);
		return project.Data.ExternalId.Value == authenticationOptions.Value.ProjectExternalId;
	}

	private async Task<bool> IsIdentityAddProviderFlowAsync(AuthFlowAggregate flow, CancellationToken cancellationToken)
	{
		return flow.Step is AddProviderStep or AddProviderConfirmationStep
			&& await IsIdentityProjectAsync(flow, cancellationToken);
	}

	private RedirectToPageResult RedirectToSettings(string error)
	{
		TempData["ErrorMessage"] = error;
		return RedirectToPage("/Settings/Index");
	}

	private static bool TryGetProvider(string providerName, out Provider provider)
	{
		return Enum.TryParse(providerName, ignoreCase: true, out provider)
			&& provider is Provider.Discord or Provider.Telegram or Provider.Google;
	}

	private Uri GetCallbackUri(Provider provider)
	{
		var callbackUrl = Url.Page(
			"/Auth/Callback/Index",
			pageHandler: null,
			values: new { providerName = provider.ToString().ToLowerInvariant() },
			protocol: Request.Scheme,
			host: Request.Host.Value,
			fragment: null);

		return new Uri(callbackUrl ?? throw new InvalidOperationException("OAuth callback URL cannot be generated."));
	}
}
