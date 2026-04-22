namespace RPSSL.Infrastructure.Abstractions.Common;

public interface IHttpApiClient
{
    public Task<TResult> GetAsync<TResult>(string uri);
    public Task<TResult> PostAsync<TInput, TResult>(string uri, TInput input);
    public Task<TResult> PutAsync<TInput, TResult>(string uri, TInput input);
    public Task<TResult> DeleteAsync<TResult>(string uri);
}