using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using ZyunSoft.Identity.ApiClient.Contracts.Constants;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.Session;
using ZyunSoft.Identity.ApiClient.Contracts.Dtos.User;
using ZyunSoft.Identity.ApiClient.Exceptions;

namespace ZyunSoft.Identity.ApiClient;

/// <summary>Типізований клієнт Identity для цільового проєкта.</summary>
public sealed class IdentityClient(HttpClient httpClient, Guid projectExternalId, string projectSecret)
{
	private const int MaximumUserExistenceCheckSize = 500;
	private const int MaximumSessionExistenceCheckSize = 500;

	/// <summary>Створює auth flow для браузерного клієнта.</summary>
	public async Task<AuthFlowStartDto> StartAuthFlowAsync(string clientIpAddress, string? state = null, CancellationToken cancellationToken = default)
	{
		state ??= Guid.NewGuid().ToString("N");
		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "api/auth-flows");
		request.Content = JsonContent.Create(new StartAuthFlowRequestDto(clientIpAddress, state));
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (response.StatusCode == HttpStatusCode.BadRequest)
		{
			throw new AuthFlowStartRequestInvalidException();
		}

		EnsureProjectSuccess(response);
		return await response.Content.ReadFromJsonAsync<AuthFlowStartDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty auth flow response.");
	}

	/// <summary>Створює auth flow з автоматично згенерованим state.</summary>
	public Task<AuthFlowStartDto> StartAuthFlowAsync(string clientIpAddress, CancellationToken cancellationToken)
	{
		return StartAuthFlowAsync(clientIpAddress, state: null, cancellationToken);
	}

	/// <summary>
	/// Створює адресний запит авторизації, який з'являється в обліковому записі користувача з указаним UUID.
	/// Повторний виклик для того самого активного запиту повертає той самий flow.
	/// </summary>
	public async Task<AuthFlowStartDto> StartUserAuthorizationRequestByExternalIdAsync(
		Guid userExternalId,
		string clientIpAddress,
		string? state = null,
		CancellationToken cancellationToken = default)
	{
		ArgumentOutOfRangeException.ThrowIfEqual(userExternalId, Guid.Empty);
		state ??= Guid.NewGuid().ToString("N");

		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "api/auth-flows/user-requests/by-user-id");
		request.Content = JsonContent.Create(new StartUserAuthorizationRequestByExternalIdDto(userExternalId, clientIpAddress, state));
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		await EnsureUserAuthorizationRequestStartSuccessAsync(response, cancellationToken);
		return await response.Content.ReadFromJsonAsync<AuthFlowStartDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty user authorization request response.");
	}

	/// <summary>Створює адресний запит з автоматично згенерованим state.</summary>
	public Task<AuthFlowStartDto> StartUserAuthorizationRequestByExternalIdAsync(
		Guid userExternalId,
		string clientIpAddress,
		CancellationToken cancellationToken)
	{
		return StartUserAuthorizationRequestByExternalIdAsync(userExternalId, clientIpAddress, state: null, cancellationToken);
	}

	/// <summary>Створює сесію проєкта на основі вже підтвердженого auth flow.</summary>
	public async Task<SessionCredentialsDto> CreateSessionFromConfirmedAuthFlowAsync(
		Guid flowId,
		CancellationToken cancellationToken = default)
	{
		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, $"api/auth-flows/{flowId:D}/session");
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			throw new AuthFlowUnavailableException();
		}

		if (response.StatusCode == HttpStatusCode.Conflict)
		{
			throw new AuthFlowSessionCreationUnavailableException();
		}

		EnsureProjectSuccess(response);
		return await response.Content.ReadFromJsonAsync<SessionCredentialsDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty session response.");
	}

	/// <summary>
	/// Визначає, чи увімкнена двоетапна перевірка для користувача сесії.
	/// Запит вимагає автентифікацію і проєкта, і самої сесії.
	/// </summary>
	/// <param name="session">Креденшали активної сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns><see langword="true"/>, якщо потрібно запитувати TOTP-код.</returns>
	public async Task<bool> IsSessionTwoFactorAuthenticationEnabledAsync(
		SessionCredentialsDto session,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		using HttpRequestMessage request = CreateSessionRequest(
			HttpMethod.Get,
			$"api/sessions/{session.Id:D}/two-factor-authentication",
			session);
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		EnsureSessionSuccess(response);
		SessionTwoFactorAuthenticationStatusDto status = await response.Content.ReadFromJsonAsync<SessionTwoFactorAuthenticationStatusDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty two-factor authentication status response.");
		return status.IsEnabled;
	}

	/// <summary>
	/// Перевіряє TOTP-код для користувача сесії.
	/// Перед викликом перевірте <see cref="IsSessionTwoFactorAuthenticationEnabledAsync"/>.
	/// </summary>
	/// <param name="session">Креденшали активної сесії.</param>
	/// <param name="code">Шестизначний код із застосунку-автентифікатора.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання перевірки.</returns>
	public async Task VerifySessionTwoFactorAuthenticationAsync(
		SessionCredentialsDto session,
		string code,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);
		ArgumentException.ThrowIfNullOrWhiteSpace(code);

		using HttpRequestMessage request = CreateSessionRequest(
			HttpMethod.Post,
			$"api/sessions/{session.Id:D}/two-factor-authentication/verify",
			session);
		request.Content = JsonContent.Create(new VerifySessionTwoFactorAuthenticationRequestDto(code));
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (response.StatusCode == HttpStatusCode.BadRequest)
		{
			throw new TwoFactorAuthenticationCodeInvalidException();
		}

		if (response.StatusCode == HttpStatusCode.Conflict)
		{
			throw new TwoFactorAuthenticationNotEnabledException();
		}

		EnsureSessionSuccess(response);
	}

	/// <summary>
	/// Повертає користувача, якому належить активна сесія поточного проєкта.
	/// </summary>
	/// <param name="session">Креденшали активної сесії.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані користувача.</returns>
	public async Task<UserDto> GetUserBySessionAsync(
		SessionCredentialsDto session,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		using HttpRequestMessage request = CreateSessionRequest(HttpMethod.Get, $"api/sessions/{session.Id:D}/user", session);
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		EnsureSessionSuccess(response);
		return await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty user response.");
	}

	/// <summary>
	/// Завершує активну сесію поточного проєкта.
	/// Запит вимагає автентифікацію і проєкта, і самої сесії.
	/// </summary>
	/// <param name="session">Credentials сесії, яку потрібно завершити.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Завдання завершення сесії.</returns>
	public async Task LogoutAsync(
		SessionCredentialsDto session,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(session);

		using HttpRequestMessage request = CreateSessionRequest(
			HttpMethod.Delete,
			$"api/sessions/{session.Id:D}",
			session);
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		EnsureSessionSuccess(response);
	}

	/// <summary>
	/// Знаходить користувача за ідентифікатором зовнішнього провайдера.
	/// Запит доступний автентифікованому проєкту.
	/// </summary>
	/// <param name="provider">Числове значення провайдера з <see cref="AuthenticationProviders"/>.</param>
	/// <param name="providerId">Ідентифікатор користувача у провайдера.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані користувача або <see langword="null"/>, якщо користувача не знайдено.</returns>
	public async Task<UserDto?> FindUserByProviderAsync(
		long provider,
		string providerId,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(providerId);

		using HttpRequestMessage request = CreateRequest(
			HttpMethod.Get,
			$"api/users/providers/{provider}/{Uri.EscapeDataString(providerId)}");
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}

		if (!response.IsSuccessStatusCode
			&& await ReadErrorCodeAsync(response, cancellationToken) == IdentityApiErrorCodes.ProviderInvalid)
		{
			throw new UserProviderInvalidException();
		}

		EnsureProjectSuccess(response);
		return await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty user response.");
	}

	/// <summary>
	/// Знаходить користувача за його зовнішнім UUID.
	/// Запит доступний автентифікованому проєкту.
	/// </summary>
	/// <param name="externalId">Зовнішній UUID користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані користувача або <see langword="null"/>, якщо користувача не знайдено.</returns>
	public async Task<UserDto?> FindUserByExternalIdAsync(
		Guid externalId,
		CancellationToken cancellationToken = default)
	{
		ArgumentOutOfRangeException.ThrowIfEqual(externalId, Guid.Empty);

		using HttpRequestMessage request = CreateRequest(HttpMethod.Get, $"api/users/{externalId:D}");
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}

		EnsureProjectSuccess(response);
		return await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty user response.");
	}

	/// <summary>
	/// Знаходить користувача за його нікнеймом.
	/// Запит доступний автентифікованому проєкту.
	/// </summary>
	/// <param name="nickname">Нікнейм користувача.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Дані користувача або <see langword="null"/>, якщо користувача не знайдено.</returns>
	public async Task<UserDto?> FindUserByNicknameAsync(
		string nickname,
		CancellationToken cancellationToken = default)
	{
		ArgumentException.ThrowIfNullOrWhiteSpace(nickname);

		using HttpRequestMessage request = CreateRequest(
			HttpMethod.Get,
			$"api/users/by-nickname/{Uri.EscapeDataString(nickname)}");

		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);

		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}

		if (!response.IsSuccessStatusCode)
		{
			var errorCode = await ReadErrorCodeAsync(response, cancellationToken);
			EnsureNicknameError(errorCode);
		}

		EnsureProjectSuccess(response);

		return await response.Content.ReadFromJsonAsync<UserDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty user response.");
	}

	private static void EnsureNicknameError(string? errorCode)
	{
		switch (errorCode)
		{
			case IdentityApiErrorCodes.NicknameEmpty:
				throw new UserNicknameEmptyException();

			case IdentityApiErrorCodes.NicknameTooShort:
				throw new UserNicknameTooShortException();

			case IdentityApiErrorCodes.NicknameTooLong:
				throw new UserNicknameTooLongException();

			case IdentityApiErrorCodes.NicknameInvalidCharacters:
				throw new UserNicknameInvalidCharactersException();

			default:
				break;
		}
	}

	/// <summary>
	/// Повертає UUID користувачів, які досі існують в Identity.
	/// Використовуйте результат для фонової синхронізації локальних облікових записів проєкта.
	/// </summary>
	/// <param name="externalIds">UUID користувачів для перевірки; за один запит — до 500 значень.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>UUID користувачів, які існують.</returns>
	public async Task<IReadOnlySet<Guid>> FindExistingUserExternalIdsAsync(
		IReadOnlyCollection<Guid> externalIds,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(externalIds);
		Guid[] uniqueExternalIds = [.. externalIds.Distinct()];
		if (uniqueExternalIds.Length > MaximumUserExistenceCheckSize)
		{
			throw new ArgumentOutOfRangeException(
				nameof(externalIds),
				$"At most {MaximumUserExistenceCheckSize} user IDs can be checked at once.");
		}

		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "api/users/existence");
		request.Content = JsonContent.Create(new UserExistenceRequestDto(uniqueExternalIds));
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		EnsureProjectSuccess(response);
		UserExistenceDto result = await response.Content.ReadFromJsonAsync<UserExistenceDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty user existence response.");
		return result.ExistingExternalIds.ToHashSet();
	}

	/// <summary>
	/// Повертає ідентифікатори активних сесій, які належать поточному проєкту.
	/// Використовуйте результат для очищення локальних даних про завершені або прострочені сесії.
	/// </summary>
	/// <param name="sessionIds">Ідентифікатори сесій для перевірки; за один запит — до 500 значень.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	/// <returns>Ідентифікатори активних сесій поточного проєкта.</returns>
	public async Task<IReadOnlySet<Guid>> FindExistingSessionIdsAsync(
		IReadOnlyCollection<Guid> sessionIds,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(sessionIds);
		Guid[] uniqueSessionIds = [.. sessionIds.Distinct()];
		if (uniqueSessionIds.Length > MaximumSessionExistenceCheckSize)
		{
			throw new ArgumentOutOfRangeException(
				nameof(sessionIds),
				$"At most {MaximumSessionExistenceCheckSize} session IDs can be checked at once.");
		}

		using HttpRequestMessage request = CreateRequest(HttpMethod.Post, "api/sessions/existence");
		request.Content = JsonContent.Create(new SessionExistenceRequestDto(uniqueSessionIds));
		using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);
		if (!response.IsSuccessStatusCode
			&& await ReadErrorCodeAsync(response, cancellationToken) == IdentityApiErrorCodes.SessionExistenceRequestInvalid)
		{
			throw new SessionExistenceRequestInvalidException();
		}

		EnsureProjectSuccess(response);
		SessionExistenceDto result = await response.Content.ReadFromJsonAsync<SessionExistenceDto>(cancellationToken)
			?? throw new InvalidOperationException("Identity returned an empty session existence response.");
		return result.ExistingSessionIds.ToHashSet();
	}

	/// <summary>Формує URL першого відкриття flow у браузері.</summary>
	public Uri CreateAuthFlowUri(AuthFlowStartDto flow)
	{
		ArgumentNullException.ThrowIfNull(flow);
		if (Uri.TryCreate(flow.AuthorizationUrl, UriKind.Absolute, out Uri? authorizationUrl))
		{
			return authorizationUrl;
		}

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

	private static void EnsureProjectSuccess(HttpResponseMessage response)
	{
		ArgumentNullException.ThrowIfNull(response);
		if (response.StatusCode == HttpStatusCode.Unauthorized)
		{
			throw new ProjectAuthenticationFailedException();
		}

		if (!response.IsSuccessStatusCode)
		{
			throw new IdentityApiException(response.StatusCode);
		}
	}

	private static async Task EnsureUserAuthorizationRequestStartSuccessAsync(
		HttpResponseMessage response,
		CancellationToken cancellationToken)
	{
		ArgumentNullException.ThrowIfNull(response);
		if (response.IsSuccessStatusCode)
		{
			return;
		}

		if (response.StatusCode == HttpStatusCode.Unauthorized)
		{
			throw new ProjectAuthenticationFailedException();
		}

		var errorCode = await ReadErrorCodeAsync(response, cancellationToken);
		switch (errorCode)
		{
			case IdentityApiErrorCodes.ClientIpAddressInvalid:
				throw new UserAuthorizationRequestClientIpAddressInvalidException();
			case IdentityApiErrorCodes.UserAuthorizationRequestTargetUnavailable:
				throw new UserAuthorizationRequestTargetUnavailableException();
			case IdentityApiErrorCodes.UserAuthorizationRequestProjectUnavailable:
				throw new UserAuthorizationRequestProjectUnavailableException();
			case IdentityApiErrorCodes.UserAuthorizationRequestInvalid:
				throw new UserAuthorizationRequestInvalidException();
			default:
				break;
		}

		if (response.StatusCode == HttpStatusCode.BadRequest)
		{
			throw new UserAuthorizationRequestInvalidException();
		}

		EnsureProjectSuccess(response);
	}

	private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
	{
		try
		{
			IdentityApiErrorDto? error = await response.Content.ReadFromJsonAsync<IdentityApiErrorDto>(cancellationToken);
			return error?.Code;
		}
		catch (JsonException)
		{
			return null;
		}
		catch (NotSupportedException)
		{
			return null;
		}
	}

	private static void EnsureSessionSuccess(HttpResponseMessage response)
	{
		ArgumentNullException.ThrowIfNull(response);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			throw new SessionUnavailableException();
		}

		EnsureProjectSuccess(response);
	}

	private HttpRequestMessage CreateSessionRequest(
		HttpMethod method,
		string requestUri,
		SessionCredentialsDto session)
	{
		if (string.IsNullOrWhiteSpace(session.Secret))
		{
			throw new ArgumentException("Session secret is required.", nameof(session));
		}

		HttpRequestMessage request = CreateRequest(method, requestUri);
		request.Headers.Add(SessionAuthenticationHeaderNames.SessionSecret, session.Secret);
		return request;
	}
}
