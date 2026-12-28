namespace CommerceFlow.Common.Contracts;

public interface IDto<TId>
{
    TId Id { get; }
}
