using System.Text.Json;

namespace RPSSL.Infrastructure.Helpers;

public static class BaseApiClientHelpers
{
        public static async Task<TResult> GetAsync<TResult>(
            this HttpClient httpClient, 
            string uri, 
            CancellationToken cancellationToken = default)
        {
            using var requestMessage = CreateHttpRequestMessage<dynamic>(uri, HttpMethod.Get);
            using var responseMessage = await httpClient.SendAsync(requestMessage, cancellationToken);
            await using var stream = await responseMessage.Content.ReadAsStreamAsync(cancellationToken);
            var response = await JsonSerializer.DeserializeAsync<TResult>(stream, cancellationToken: cancellationToken);
            return response ?? throw new InvalidOperationException("No response returned");
        }

        public static Task<TResult> PostAsync<TInput, TResult>(string uri, TInput input, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public static Task<TResult> PutAsync<TInput, TResult>(string uri, TInput input, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        public static Task<TResult> DeleteAsync<TResult>(string uri, CancellationToken cancellationToken = default)
        {
            throw new NotImplementedException();
        }

        private static HttpRequestMessage CreateHttpRequestMessage<T>(string uri, HttpMethod method, Dictionary<string, string>? headers = null, T? data = default)
        {
            var httpRequestMessage = new HttpRequestMessage(method, uri);
            switch (method)
            {
                case not null when method == HttpMethod.Get:
                case not null when method == HttpMethod.Delete:
                    break;
                case not null when method == HttpMethod.Post:
                case not null when method == HttpMethod.Put:
                    if (data is not null)                {
                        httpRequestMessage.Content = new StringContent(JsonSerializer.Serialize(data), System.Text.Encoding.UTF8, "application/json");
                    }
                    break;
                 default:
                    throw new NotSupportedException($"Unsupported HTTP method: {method}");
            }

            if (headers is null) return httpRequestMessage;
            
            foreach (var header in headers)
            {
                httpRequestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }

            return httpRequestMessage;
        }
}