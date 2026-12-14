namespace API.Contracts
{
    public record ApiErrorContract(string Message, IDictionary<string, string[]>? Errors = null);
}
