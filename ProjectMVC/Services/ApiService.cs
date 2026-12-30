using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ProjectMVC.Services
{
    public class ApiResponse<T>
    {
        public bool IsSuccess { get; set; }
        public T? Data { get; set; }
        public string? ErrorMessage { get; set; }
    }

    public class ApiService
    {
        private readonly HttpClient _httpClient;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ApiService(HttpClient httpClient, IConfiguration configuration, IHttpContextAccessor httpContextAccessor)
        {
            _httpClient = httpClient;
            _httpContextAccessor = httpContextAccessor;
            
            var baseUrl = configuration["ApiSettings:BaseUrl"] ?? "https://localhost:7001/api/";
            _httpClient.BaseAddress = new Uri(baseUrl);
        }

        private void AddAuthHeader()
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            var token = session?.GetString("JWToken");
            if (string.IsNullOrEmpty(token))
            {
                token = _httpContextAccessor.HttpContext?.User?.FindFirst("JWToken")?.Value;
            }

            if (!string.IsNullOrEmpty(token))
            {
                _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
            else
            {
                _httpClient.DefaultRequestHeaders.Authorization = null;
            }
        }

        private async Task<ApiResponse<T>> HandleResponseAsync<T>(HttpResponseMessage response)
        {
            var result = new ApiResponse<T>();
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                result.IsSuccess = true;
                if (!string.IsNullOrEmpty(responseContent))
                {
                    if (typeof(T) == typeof(string))
                    {
                        result.Data = (T)(object)responseContent;
                    }
                    else
                    {
                        result.Data = JsonConvert.DeserializeObject<T>(responseContent);
                    }
                }
            }
            else
            {
                result.IsSuccess = false;
                if (!string.IsNullOrWhiteSpace(responseContent))
                {
                    try
                    {
                        var jObj = JObject.Parse(responseContent);
                        if (jObj["message"] != null && !string.IsNullOrWhiteSpace(jObj["message"]!.ToString()))
                        {
                            result.ErrorMessage = jObj["message"]!.ToString();
                        }
                        else if (jObj["errors"] != null)
                        {
                            var errorMessages = new List<string>();
                            foreach (var prop in jObj["errors"]!.Children<JProperty>())
                            {
                                foreach (var err in prop.Value)
                                {
                                    errorMessages.Add(err.ToString());
                                }
                            }
                            result.ErrorMessage = errorMessages.Count > 0 ? string.Join(". ", errorMessages) : "Validation failed.";
                        }
                        else if (jObj["title"] != null)
                        {
                            result.ErrorMessage = jObj["title"]!.ToString();
                        }
                        else
                        {
                            result.ErrorMessage = responseContent.Length < 250 ? responseContent : $"API returned {(int)response.StatusCode}: {response.ReasonPhrase}";
                        }
                    }
                    catch
                    {
                        result.ErrorMessage = responseContent.Length < 250 ? responseContent : $"API returned {(int)response.StatusCode}: {response.ReasonPhrase}";
                    }
                }
                else
                {
                    result.ErrorMessage = $"API returned {(int)response.StatusCode}: {response.ReasonPhrase}";
                }
            }

            return result;
        }

        public async Task<ApiResponse<T>> GetAsync<T>(string endpoint)
        {
            AddAuthHeader();
            var response = await _httpClient.GetAsync(endpoint);
            return await HandleResponseAsync<T>(response);
        }

        public async Task<ApiResponse<TResponse>> PostAsync<TRequest, TResponse>(string endpoint, TRequest requestData)
        {
            AddAuthHeader();
            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(endpoint, content);
            return await HandleResponseAsync<TResponse>(response);
        }

        public async Task<ApiResponse<string>> PostAsync<TRequest>(string endpoint, TRequest requestData)
        {
            AddAuthHeader();
            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(endpoint, content);
            return await HandleResponseAsync<string>(response);
        }

        public async Task<ApiResponse<TResponse>> PutAsync<TRequest, TResponse>(string endpoint, TRequest requestData)
        {
            AddAuthHeader();
            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(endpoint, content);
            return await HandleResponseAsync<TResponse>(response);
        }

        public async Task<ApiResponse<string>> PutAsync<TRequest>(string endpoint, TRequest requestData)
        {
            AddAuthHeader();
            var json = JsonConvert.SerializeObject(requestData);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PutAsync(endpoint, content);
            return await HandleResponseAsync<string>(response);
        }

        public async Task<ApiResponse<TResponse>> DeleteAsync<TResponse>(string endpoint)
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync(endpoint);
            return await HandleResponseAsync<TResponse>(response);
        }

        public async Task<ApiResponse<string>> DeleteAsync(string endpoint)
        {
            AddAuthHeader();
            var response = await _httpClient.DeleteAsync(endpoint);
            return await HandleResponseAsync<string>(response);
        }
    }
}
