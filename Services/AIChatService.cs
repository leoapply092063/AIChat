using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using AIChat.Models;
using Newtonsoft.Json;

namespace AIChat.Services
{
    public class AIChatService
    {
        private readonly HttpClient _httpClient;
        private readonly string _apiKey;
        private readonly string _apiUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent";

        public AIChatService()
        {
            _apiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY") 
                     ?? Environment.GetEnvironmentVariable("AI_API_KEY")
                     ?? throw new InvalidOperationException("API key not found in environment variables. Please set GEMINI_API_KEY or AI_API_KEY.");

            _httpClient = new HttpClient();
        }

        public async Task<string> SendMessageAsync(List<Message> messages, List<string>? imagesBase64 = null)
        {
            var apiUrl = $"{_apiUrl}?key={_apiKey}";
            
            var contents = BuildContents(messages, imagesBase64);

            var requestBody = new
            {
                contents = contents,
                generationConfig = new
                {
                    maxOutputTokens = 2000,
                    temperature = 0.3
                }
            };

            var json = JsonConvert.SerializeObject(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(apiUrl, content);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                
                // Check if it's a rate limit error (429)
                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    try
                    {
                        var errorObj = JsonConvert.DeserializeObject<dynamic>(errorContent);
                        var retryDelay = errorObj?.error?.details?[0]?.retryDelay;
                        var delaySeconds = retryDelay != null ? int.Parse(retryDelay.ToString().Replace("s", "")) : 60;
                        
                        throw new HttpRequestException($"Rate limit exceeded. Please wait {delaySeconds} seconds before trying again. " +
                            $"If you're on the free tier, gemini-2.0-flash is not available. Consider using gemini-1.5-flash instead.");
                    }
                    catch
                    {
                        throw new HttpRequestException($"Rate limit exceeded. Please wait before trying again. " +
                            $"If you're on the free tier, gemini-2.0-flash is not available. Consider using gemini-1.5-flash instead.");
                    }
                }
                
                throw new HttpRequestException($"API request failed with status {response.StatusCode}: {errorContent}");
            }
            
            response.EnsureSuccessStatusCode();

            var responseJson = await response.Content.ReadAsStringAsync();
            var responseObj = JsonConvert.DeserializeObject<dynamic>(responseJson);

            try
            {
                var text = responseObj?.candidates[0]?.content?.parts[0]?.text?.ToString();
                return text ?? "No response received.";
            }
            catch
            {
                return "Error parsing response from Gemini API.";
            }
        }

        private List<object> BuildContents(List<Message> messages, List<string>? imagesBase64 = null)
        {
            var result = new List<object>();

            foreach (var message in messages)
            {
                var parts = new List<object>();

                // Add text content if available
                if (!string.IsNullOrEmpty(message.Content))
                {
                    parts.Add(new { text = message.Content });
                }

                // Add images from message (support both old single image and new multiple images)
                var imagesToAdd = new List<string>();
                
                // Add from new multiple images list
                if (message.ImagesBase64 != null && message.ImagesBase64.Count > 0)
                {
                    imagesToAdd.AddRange(message.ImagesBase64);
                }
                // Fallback to single image for backward compatibility
                else if (!string.IsNullOrEmpty(message.ImageBase64))
                {
                    imagesToAdd.Add(message.ImageBase64);
                }
                
                // Add all images to parts
                for (int i = 0; i < imagesToAdd.Count; i++)
                {
                    var imageBase64 = imagesToAdd[i];
                    var mimeType = message.ImageMimeTypes.Count > i ? message.ImageMimeTypes[i] : "image/png";
                
                    parts.Add(new
                    {
                        inline_data = new
                        {
                            mime_type = mimeType, // Default, can be enhanced to detect from original file
                            data = imageBase64
                        }
                    });
                }
                
                // Add pending images if this is the last message (current message being sent)
                if (imagesBase64 != null && imagesBase64.Count > 0 && message == messages[messages.Count - 1] && message.IsUser)
                {
                    foreach (var imageBase64 in imagesBase64)
                    {
                        parts.Add(new
                        {
                            inline_data = new
                            {
                                mime_type = "image/png",
                                data = imageBase64
                            }
                        });
                    }
                }

                if (parts.Count > 0)
                {
                    result.Add(new
                    {
                        role = message.IsUser ? "user" : "model",
                        parts = parts
                    });
                }
            }

            return result;
        }

        public string ConvertImageToBase64(string imagePath)
        {
            if (!File.Exists(imagePath))
                throw new FileNotFoundException("Image file not found.", imagePath);

            var bytes = File.ReadAllBytes(imagePath);
            return Convert.ToBase64String(bytes);
        }

        public string GetMimeType(string imagePath)
        {
            var extension = Path.GetExtension(imagePath).ToLower();
            return extension switch
            {
                ".png" => "image/png",
                ".jpg" or ".jpeg" => "image/jpeg",
                ".gif" => "image/gif",
                ".webp" => "image/webp",
                _ => "image/png"
            };
        }
    }
}
