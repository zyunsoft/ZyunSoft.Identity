using ZyunSoft.Identity.ApiClient.Contracts.Dtos.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;

namespace ZyunSoft.Identity.Service.Workflows.AuthFlow.Delivery;

/// <summary>Надсилає повідомлення про підтверджений auth flow через транспорт проєкта.</summary>
public abstract class ProjectAuthenticationDeliveryDispatcher
{
	/// <summary>Надсилає повідомлення цільовому проєкту.</summary>
	/// <param name="project">Цільовий проєкт.</param>
	/// <param name="message">Повідомлення про авторизацію.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task DispatchAsync(
		Project project,
		AuthFlowDeliveryDto message,
		CancellationToken cancellationToken = default);
}
