namespace Crm.SharedKernel.Security;

/// <summary>Authentication names shared by the host and the Access module (ADR-004).</summary>
public static class CrmAuthentication
{
    /// <summary>The CRM session cookie's authentication scheme. State-changing requests it authenticates need an antiforgery token.</summary>
    public const string SessionScheme = "crm-session";
}
