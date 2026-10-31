namespace RemoteDesk.Extensions.Abstractions.Contributions;

public interface ISessionPanelContribution
{
    string PanelId { get; }

    string TitleKey { get; }
}
