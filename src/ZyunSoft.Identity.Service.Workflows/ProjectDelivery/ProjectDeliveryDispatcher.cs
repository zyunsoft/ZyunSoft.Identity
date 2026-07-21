using ZyunSoft.Identity.Service.Features.Project;

namespace ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

/// <summary>Надсилає інтеграційні події через налаштований транспорт проєкта.</summary>
public abstract class ProjectDeliveryDispatcher
{
	/// <summary>Надсилає інтеграційну подію цільовому проєкту.</summary>
	/// <param name="project">Цільовий проєкт.</param>
	/// <param name="eventType">Стабільний тип події.</param>
	/// <param name="deliveryId">Ідентифікатор доставки.</param>
	/// <param name="attempt">Номер спроби.</param>
	/// <param name="message">Payload події.</param>
	/// <param name="cancellationToken">Токен скасування.</param>
	public abstract Task DispatchAsync(
		Project project,
		string eventType,
		Guid deliveryId,
		int attempt,
		object message,
		CancellationToken cancellationToken = default);
}
