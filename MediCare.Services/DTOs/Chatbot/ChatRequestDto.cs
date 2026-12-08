using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Chatbot
{
    public class ChatRequestDto
    {
        [Required(ErrorMessage = "Message is required.")]
        public string Message { get; set; } = string.Empty;

        public List<ChatMessageDto> History { get; set; } = new();
    }
}