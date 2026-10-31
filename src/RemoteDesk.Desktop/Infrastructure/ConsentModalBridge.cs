using RemoteDesk.Security.Consent;

namespace RemoteDesk.Desktop.Infrastructure;

internal sealed class ConsentModalBridge
{
    private Func<ConsentPrompt, CancellationToken, Task<ConsentDecision>>? _uiPromptHandler;

    public void AttachHandler(Func<ConsentPrompt, CancellationToken, Task<ConsentDecision>> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        _uiPromptHandler = handler;
    }

    public Task<ConsentDecision> PromptAsync(ConsentPrompt prompt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        if (_uiPromptHandler is null)
        {
            return Task.FromResult(new ConsentDecision(
                IsGranted: true,
                prompt.RequestedAccess,
                DateTimeOffset.UtcNow));
        }

        return _uiPromptHandler(prompt, cancellationToken);
    }
}
