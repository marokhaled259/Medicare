using MediCare.Services.DTOs.Chatbot;
using MediCare.Services.DTOs.Common;

namespace MediCare.Services.Interfaces
{
    public interface IChatbotService
    {
        Task<ServiceResult<ChatResponseDto>> SendMessageAsync(ChatRequestDto request);
    }
}
