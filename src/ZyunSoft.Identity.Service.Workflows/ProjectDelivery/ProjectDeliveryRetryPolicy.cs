namespace ZyunSoft.Identity.Service.Workflows.ProjectDelivery;

internal static class ProjectDeliveryRetryPolicy
{
	internal static TimeSpan GetDelay(int attemptCount)
	{
		var seconds = Math.Min(300, Math.Pow(2, Math.Min(attemptCount, 8)));
		return TimeSpan.FromSeconds(seconds);
	}

	internal static string FormatError(Exception exception)
	{
		ArgumentNullException.ThrowIfNull(exception);

		var error = exception.ToString();
		return error[..Math.Min(error.Length, 4000)];
	}
}
