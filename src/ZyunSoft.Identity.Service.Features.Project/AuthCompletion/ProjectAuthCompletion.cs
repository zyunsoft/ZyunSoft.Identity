using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Broker;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Enums;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Exceptions;
using ZyunSoft.Identity.Service.Features.Project.AuthCompletion.Redirect;

namespace ZyunSoft.Identity.Service.Features.Project.AuthCompletion;

/// <summary>Налаштування завершення авторизації для проєкта.</summary>
public sealed class ProjectAuthCompletion
{
	/// <summary>Спосіб завершення авторизації.</summary>
	public ProjectAuthCompletionType Type { get; private set; }

	/// <summary>URL браузерного callback, якщо обрано перенаправлення.</summary>
	public ProjectAuthCompletionRedirect? Redirect { get; private set; }

	/// <summary>Налаштування брокера повідомлень, якщо обрано RabbitMQ.</summary>
	public ProjectAuthCompletionBroker? Broker { get; private set; }

	/// <summary>Чи може проєкт отримувати фонові події авторизації.</summary>
	public bool SupportsBackgroundDelivery => Type == ProjectAuthCompletionType.MessageBroker
		|| (Type == ProjectAuthCompletionType.Redirect && Redirect?.EventCallbackUrl is not null);

	private ProjectAuthCompletion(
		ProjectAuthCompletionType type,
		ProjectAuthCompletionRedirect? redirect = null,
		ProjectAuthCompletionBroker? broker = null)
	{
		Type = type;
		Redirect = redirect;
		Broker = broker;
		ValidateState();
	}

	/// <summary>Створює конфігурацію без автоматичного завершення.</summary>
	public static ProjectAuthCompletion CreateDisabled()
	{
		return new ProjectAuthCompletion(ProjectAuthCompletionType.Disabled);
	}

	/// <summary>Створює конфігурацію браузерного callback.</summary>
	public static ProjectAuthCompletion CreateRedirect(ProjectAuthCompletionRedirect redirect)
	{
		ArgumentNullException.ThrowIfNull(redirect);
		return new ProjectAuthCompletion(ProjectAuthCompletionType.Redirect, redirect);
	}

	/// <summary>Створює конфігурацію доставки через брокер повідомлень.</summary>
	public static ProjectAuthCompletion CreateBroker(ProjectAuthCompletionBroker broker)
	{
		ArgumentNullException.ThrowIfNull(broker);
		return new ProjectAuthCompletion(ProjectAuthCompletionType.MessageBroker, broker: broker);
	}

	private void ValidateState()
	{
		var isValid = Type switch
		{
			ProjectAuthCompletionType.Disabled => Redirect is null && Broker is null,
			ProjectAuthCompletionType.Redirect => Redirect is not null && Broker is null,
			ProjectAuthCompletionType.MessageBroker => Redirect is null && Broker is not null,
			_ => false
		};

		if (!isValid)
		{
			throw new ProjectAuthCompletionInvalidStateException();
		}
	}
}
