using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;

using ZyunSoft.Identity.Service.Features.AuthFlow;
using ZyunSoft.Identity.Service.Features.Project;
using ZyunSoft.Identity.Service.Razor.Configuration.Authentication;
using ZyunSoft.Identity.Service.Razor.Services.ClientIpAddress;
using ZyunSoft.Identity.Service.SharedKernel.ValueObjects.IpAddress;
using ZyunSoft.Identity.Service.Workflows.AuthFlow.Authentication;

namespace ZyunSoft.Identity.Service.Razor.Pages.Auth;

/// <summary>
/// Починає auth flow для поточного клієнта.
/// </summary>
[AllowAnonymous]
public sealed class IndexModel(
	IOptions<AuthenticationEnvironmentOptions> authenticationOptions,
	ClientIpAddressService clientIpAddressService,
	StartAuthenticationWorkflow startAuthenticationWorkflow) : PageModel
{
	/// <summary>
	/// Починає або повертає активний auth flow.
	/// </summary>
	public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
	{
		if (User.Identity?.IsAuthenticated == true)
		{
			return RedirectToPage("/Index");
		}

		ProjectExternalId projectExternalId = new(authenticationOptions.Value.ProjectExternalId);
		IpAddress clientIpAddress = clientIpAddressService.GetCurrentIpAddress();
		AuthFlow flow = await startAuthenticationWorkflow.ExecuteAsync(
			projectExternalId,
			clientIpAddress,
			cancellationToken);

		return RedirectToPage("/Auth/Flow/Index", new { flowId = flow.Id.Value });
	}
}
