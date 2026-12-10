using System.ComponentModel.DataAnnotations;

namespace MediCare.Services.DTOs.Chatbot
{
    public class ChatRequestDto
    {
        [Required(ErrorMessage = "Message is required.")]
        [StringLength(1000, ErrorMessage = "Message is too long (max 1000 characters).")]
        public string Message { get; set; } = string.Empty;

        public List<ChatMessageDto> History { get; set; } = new();
    }
}
