using System;
using System.Collections.Generic;

namespace AIChat.Models
{
    public class Message
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Content { get; set; } = string.Empty;
        public bool IsUser { get; set; }
        public DateTime Timestamp { get; set; } = DateTime.Now;
        public string? ImageBase64 { get; set; } // For backward compatibility
        public List<string> ImagesBase64 { get; set; } = new List<string>(); // For multiple images
        public List<string> ImageMimeTypes { get; set; } = new List<string>();
        public string? Model { get; set; } // AI model used for this message

    }
}
