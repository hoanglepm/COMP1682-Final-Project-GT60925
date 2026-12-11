namespace SecurePR.Core;

public class SecurePrException(string message, Dictionary<string, object>? details = null)
    : Exception(message)
{
    public Dictionary<string, object> Details { get; } = details ?? [];
}

public class ConfigurationException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class LlmProviderException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class VcsIntegrationException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class QueueException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class RagException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class PipelineException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class ValidationException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);

public class WebhookException(string message, Dictionary<string, object>? details = null)
    : SecurePrException(message, details);
