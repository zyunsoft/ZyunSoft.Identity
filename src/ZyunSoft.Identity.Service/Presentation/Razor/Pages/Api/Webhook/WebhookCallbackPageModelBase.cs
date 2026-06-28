using System.Text.Json;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using ZyunSoft.Identity.Service.Application.Features.User.Services;
using ZyunSoft.Identity.Service.Domain.AuthFlow;
using ZyunSoft.Identity.Service.Domain.AuthFlow.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.Enums;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.AuthFlowId;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.Nickname;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.ProviderIdentity;
using ZyunSoft.Identity.Service.Domain.Shared.ValueObjects.UserId;
using ZyunSoft.Identity.Service.Domain.User;
using ZyunSoft.Identity.Service.Domain.User.ValueObjects.Permissions;

using DomainUser = ZyunSoft.Identity.Service.Domain.User.User;

namespace ZyunSoft.Identity.Service.Presentation.Razor.Pages.Api.Webhook;

/// <summary>
/// Базовий PageModel для webhook callback провайдерів.
/// </summary>
public abstract class WebhookCallbackPageModelBase(
	AuthFlowRepository authFlowRepository,
	UserRepository userRepository,
	UserNicknameReservationService userNicknameReservationService) : PageModel
{
	/// <summary>
	/// Заголовок помилки для відображення в шаблоні.
	/// </summary>
	public string? ErrorTitle { get; private set; }

	/// <summary>
	/// Текст помилки для відображення в шаблоні.
	/// </summary>
	public string? ErrorMessage { get; private set; }

	/// <summary>
	/// HTTP-статус для помилки.
	/// </summary>
	public int ErrorStatusCode { get; private set; } = StatusCodes.Status200OK;

	/// <summary>
	/// Ознака, що callback завершився помилкою.
	/// </summary>
	public bool HasError => ErrorMessage is not null;

	/// <summary>
	/// UUID auth flow, на який треба повернутися після callback.
	/// </summary>
	public Guid? ReturnAuthFlowId { get; private set; }

	/// <summary>
	/// Провайдер, з яким працює callback.
	/// </summary>
	protected abstract Provider Provider { get; }

	/// <summary>
	/// Людська назва провайдера.
	/// </summary>
	protected abstract string ProviderDisplayName { get; }

	/// <summary>
	/// Дістає ідентифікатор користувача провайдера за code.
	/// </summary>
	protected abstract Task<string> GetProviderUserIdAsync(
		AuthFlow authFlow,
		string code,
		CancellationToken cancellationToken);

	/// <summary>
	/// Обробляє стандартний OAuth callback.
	/// </summary>
	protected async Task<IActionResult> HandleCallbackAsync(
		string? code,
		string? state,
		string? error,
		string? errorDescription,
		CancellationToken cancellationToken)
	{
		try
		{
			if (!string.IsNullOrWhiteSpace(error))
			{
				return ShowError(
					$"{ProviderDisplayName} авторизація не вдалася",
					errorDescription ?? error,
					StatusCodes.Status400BadRequest);
			}

			if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
			{
				return ShowError(
					"Недостатньо даних",
					$"{ProviderDisplayName} не передав усі потрібні дані авторизації.",
					StatusCodes.Status400BadRequest);
			}

			if (!Guid.TryParse(state, out Guid authFlowId))
			{
				return ShowError(
					"Недійсний стан авторизації",
					"Ідентифікатор сесії авторизації недійсний.",
					StatusCodes.Status400BadRequest);
			}

			ReturnAuthFlowId = authFlowId;

			AuthFlow? authFlow = await authFlowRepository.FindByIdAsync(new AuthFlowId(authFlowId), cancellationToken);
			if (authFlow is null)
			{
				return ShowError(
					"Сесію не знайдено",
					"Сесія авторизації вже не існує або була втрачена.",
					StatusCodes.Status404NotFound);
			}

			if (authFlow.Data.Status is not AuthFlowStatus.Pending
				|| authFlow.Data.Type is not (
					AuthFlowType.Authentication
					or AuthFlowType.Registration
					or AuthFlowType.AddProvider))
			{
				return ShowError(
					"Сесія авторизації не готова",
					"Ця сесія авторизації вже завершена або перебуває у невірному стані.",
					StatusCodes.Status409Conflict);
			}

			var providerUserId = await GetProviderUserIdAsync(authFlow, code, cancellationToken);
			ProviderIdentity providerIdentity = new(Provider, providerUserId);

			return await HandleAuthFlowAsync(authFlow, providerIdentity, cancellationToken);
		}
		catch (HttpRequestException)
		{
			return ShowError(
				$"Не вдалося підключитися до {ProviderDisplayName}",
				"Під час обміну даними з провайдером сталася помилка мережі.",
				StatusCodes.Status502BadGateway);
		}
		catch (JsonException)
		{
			return ShowError(
				$"Не вдалося обробити відповідь {ProviderDisplayName}",
				$"{ProviderDisplayName} повернув неочікувані дані. Спробуйте ще раз.",
				StatusCodes.Status502BadGateway);
		}
		catch (InvalidOperationException ex)
		{
			return ShowError(
				"Помилка обробки авторизації",
				ex.Message,
				StatusCodes.Status400BadRequest);
		}
	}

	/// <summary>
	/// Обробляє auth flow після отримання provider identity.
	/// </summary>
	protected async Task<IActionResult> HandleAuthFlowAsync(
		AuthFlow authFlow,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken)
	{
		return authFlow.Data.Type switch
		{
			AuthFlowType.Registration => await CompleteRegistrationAsync(
				authFlow,
				providerIdentity,
				cancellationToken),
			AuthFlowType.Authentication => await CompleteAuthenticationAsync(
				authFlow,
				providerIdentity,
				cancellationToken),
			AuthFlowType.AddProvider => await CompleteAddProviderAsync(
				authFlow,
				providerIdentity,
				cancellationToken),
			_ => ShowError(
				"Непідтримуваний тип сесії",
				"Цей тип сесії авторизації не підтримується.",
				StatusCodes.Status400BadRequest)
		};
	}

	private async Task<IActionResult> CompleteRegistrationAsync(
		AuthFlow authFlow,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken)
	{
		if (!authFlow.CanComplete(AuthFlowType.Registration))
		{
			return ShowError(
				"Сесія авторизації не готова",
				"Ця сесія авторизації вже завершена або перебуває у невірному стані.",
				StatusCodes.Status409Conflict);
		}

		Nickname nickname = authFlow.Data.Nickname
			?? throw new InvalidOperationException("Registration nickname is missing.");

		DomainUser? existingUser = await userRepository.FindByProviderAsync(
			Provider,
			providerIdentity.ProviderId,
			cancellationToken);
		if (existingUser is not null)
		{
			return ShowError(
				$"{ProviderDisplayName} уже прив'язаний",
				$"Цей {ProviderDisplayName} акаунт вже використовується іншим користувачем.",
				StatusCodes.Status409Conflict);
		}

		DomainUser user = DomainUser.Create(nickname, new UserPermissions());
		user.Data.LinkProvider(user.Id, Provider, providerIdentity.ProviderId);
		UserId savedUserId = await userRepository.SaveAsync(user.Data, cancellationToken: cancellationToken);

		_ = await userNicknameReservationService.ReleaseAsync(
			nickname,
			authFlow.Id.Value,
			cancellationToken);

		authFlow.CompleteSuccess(savedUserId, providerIdentity);
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);

		return RedirectToAuth(authFlow.Id.Value);
	}

	private async Task<IActionResult> CompleteAuthenticationAsync(
		AuthFlow authFlow,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken)
	{
		if (!authFlow.CanComplete(AuthFlowType.Authentication))
		{
			return ShowError(
				"Сесія авторизації не готова",
				"Ця сесія авторизації вже завершена або перебуває у невірному стані.",
				StatusCodes.Status409Conflict);
		}

		DomainUser? existingUser = await userRepository.FindByProviderAsync(
			Provider,
			providerIdentity.ProviderId,
			cancellationToken);
		if (existingUser is null)
		{
			return ShowError(
				$"{ProviderDisplayName} не прив'язаний",
				$"Цей {ProviderDisplayName} акаунт ще не прив'язаний до жодного користувача.",
				StatusCodes.Status404NotFound);
		}

		authFlow.CompleteSuccess(existingUser.Id, providerIdentity);
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);

		return RedirectToAuth(authFlow.Id.Value);
	}

	private async Task<IActionResult> CompleteAddProviderAsync(
		AuthFlow authFlow,
		ProviderIdentity providerIdentity,
		CancellationToken cancellationToken)
	{
		if (!authFlow.CanComplete(AuthFlowType.AddProvider))
		{
			return ShowError(
				"Сесія авторизації не готова",
				"Ця сесія авторизації вже завершена або перебуває у невірному стані.",
				StatusCodes.Status409Conflict);
		}

		UserId userId = authFlow.Data.UserId
			?? throw new InvalidOperationException("Auth flow user is missing.");

		DomainUser user = await userRepository.GetByIdAsync(userId, cancellationToken);
		DomainUser? existingUser = await userRepository.FindByProviderAsync(
			Provider,
			providerIdentity.ProviderId,
			cancellationToken);
		if (existingUser is not null && existingUser.Id != user.Id)
		{
			return ShowError(
				$"{ProviderDisplayName} уже прив'язаний",
				$"Цей {ProviderDisplayName} акаунт вже прив'язаний до іншого користувача.",
				StatusCodes.Status409Conflict);
		}

		user.Data.LinkProvider(user.Id, Provider, providerIdentity.ProviderId);
		_ = await userRepository.SaveAsync(user.Data, user.Id, cancellationToken);

		authFlow.CompleteSuccess(user.Id, providerIdentity);
		_ = await authFlowRepository.SaveAsync(authFlow.Data, authFlow.Id, cancellationToken);

		return RedirectToAuth(authFlow.Id.Value);
	}

	/// <summary>
	/// Встановлює помилку і повертає поточну сторінку.
	/// </summary>
	protected PageResult ShowError(string title, string message, int statusCode)
	{
		ErrorTitle = title;
		ErrorMessage = message;
		ErrorStatusCode = statusCode;
		Response.StatusCode = statusCode;
		return Page();
	}

	/// <summary>
	/// Повертає URL для повернення в auth.
	/// </summary>
	public string GetAuthReturnUrl()
	{
		return ReturnAuthFlowId.HasValue
			? $"/auth/{ReturnAuthFlowId.Value:D}"
			: "/auth";
	}

	/// <summary>
	/// Повертає редірект на auth flow.
	/// </summary>
	private RedirectResult RedirectToAuth(Guid authFlowId)
	{
		return Redirect($"/auth/{authFlowId:D}");
	}
}
