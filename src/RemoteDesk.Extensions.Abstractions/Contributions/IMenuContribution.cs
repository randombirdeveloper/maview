namespace RemoteDesk.Extensions.Abstractions.Contributions;

public interface IMenuContribution
{
    string MenuId { get; }

    string LabelKey { get; }
}
