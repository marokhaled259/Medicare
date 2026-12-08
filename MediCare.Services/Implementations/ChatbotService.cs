using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using MediCare.Services.DTOs.Chatbot;
using MediCare.Services.DTOs.Common;
using MediCare.Services.DTOs.Doctors;
using MediCare.Services.Interfaces;
using Microsoft.Extensions.Configuration;

namespace MediCare.Services.Implementations
{
    public class ChatbotService : IChatbotService
    {
        private readonly HttpClient _httpClient;
        private readonly ISpecializationService _specializationService;
        private readonly IDoctorService _doctorService;
        private readonly string _baseUrl;
        private readonly string _model;
        private readonly string _apiKey;

        public ChatbotService(
            HttpClient httpClient,
            ISpecializationService specializationService,
            IDoctorService doctorService,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _specializationService = specializationService;
            _doctorService = doctorService;
            _baseUrl = configuration["DeployAI:BaseUrl"]
                ?? "https://api-cdn.deploy.com/api/v1/chat/completions";
            _model = configuration["DeployAI:Model"]
                ?? "deepseek-ai/deepseek-v4.1-flash-1017";
            _apiKey = configuration["DeployAI:ApiKey"] ?? string.Empty;
        }

        public async Task<ServiceResult<ChatResponseDto>> SendMessageAsync(ChatRequestDto request)
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
                return ServiceResult<ChatResponseDto>.Failure("AI API key is not configured.");

            var clinicContext = await BuildCompactClinicContextAsync();

            var messages = new List<object>
            {
                new
                {
                    role = "system",
                    content = $"""
                        You are MediCare Assistant. Answer in the user's language (Arabic/English).
                        Rules:
                        - Be very brief (max 2-3 short sentences or bullet points). No filler.
                        - Recommend ONLY doctors and specializations from the data below.
                        - Never diagnose or prescribe; advise booking a doctor.
                        {clinicContext}
                        """
                }
            };

            if (request.History != null)
            {
                foreach (var msg in request.History.TakeLast(4))
                {
                    messages.Add(new { role = msg.Role, content = msg.Content });
                }
            }

            messages.Add(new { role = "user", content = request.Message.Trim() });

            var payload = new
            {
                model = _model,
                messages = messages,
                max_tokens = 250,
                temperature = 0.3,
                reasoning_effort = "none"
            };

            var jsonPayload = JsonSerializer.Serialize(payload);
            using var httpRequest = new HttpRequestMessage(HttpMethod.Post, _baseUrl);
            httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            httpRequest.Content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

            try
            {
                using var response = await _httpClient.SendAsync(httpRequest);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return ServiceResult<ChatResponseDto>.Failure($"AI service error: {response.StatusCode}");

                using var doc = JsonDocument.Parse(responseBody);
                var reply = doc.RootElement
                    .GetProperty("choices")[0]
                    .GetProperty("message")
                    .GetProperty("content")
                    .GetString();

                return ServiceResult<ChatResponseDto>.Success(new ChatResponseDto
                {
                    Reply = reply ?? string.Empty
                });
            }
            catch (Exception ex)
            {
                return ServiceResult<ChatResponseDto>.Failure($"Failed to connect to AI service: {ex.Message}");
            }
        }

        private async Task<string> BuildCompactClinicContextAsync()
        {
            var sb = new StringBuilder();

            var specsResult = await _specializationService.GetAllAsync(activeOnly: true);
            if (specsResult.IsSuccess && specsResult.Data != null && specsResult.Data.Any())
            {
                var specNames = string.Join(", ", specsResult.Data.Select(s => s.Name));
                sb.AppendLine($"Specializations: {specNames}");
            }

            var doctorsResult = await _doctorService.SearchAsync(new DoctorSearchFilterDto
            {
                PageNumber = 1,
                PageSize = 30
            });

            if (doctorsResult.IsSuccess && doctorsResult.Data != null && doctorsResult.Data.Items.Any())
            {
                sb.AppendLine("Doctors (Name|Spec|City|Fee):");
                foreach (var d in doctorsResult.Data.Items)
                {
                    sb.AppendLine($"{d.FullName}|{d.SpecializationName}|{d.City}|{d.ConsultationFee:0}");
                }
            }
            else
            {
                sb.AppendLine("Doctors: None currently available.");
            }

            return sb.ToString();
        }
    }
}