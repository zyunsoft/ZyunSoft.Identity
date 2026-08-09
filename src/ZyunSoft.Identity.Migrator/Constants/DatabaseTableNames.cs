namespace ZyunSoft.Identity.Migrator.Constants;

internal static class DatabaseTableNames
{
	internal const string Users = "users";
	internal const string UserExternalAccounts = "user_external_accounts";
	internal const string Projects = "projects";
	internal const string ProjectTranslations = "project_translations";
	internal const string Sessions = "sessions";
	internal const string UserProjectAccesses = "user_project_accesses";
	internal const string SessionTerminationDeliveries = "session_termination_deliveries";
	internal const string UserDeletionDeliveries = "user_deletion_deliveries";
	internal const string UserNicknameChangedDeliveries = "user_nickname_changed_deliveries";
	internal const string UserTwoFactorAuthenticationChangedDeliveries = "user_two_factor_authentication_changed_deliveries";
	internal const string UserNotificationSubscriptions = "user_notification_subscriptions";
	internal const string UserNotificationDeliveries = "user_notification_deliveries";
	internal const string AuthFlows = "auth_flows";
	internal const string AuthFlowDeliveries = "auth_flow_deliveries";
	internal const string DataProtectionKeys = "data_protection_keys";
}
