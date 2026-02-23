using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AIChat.Models;
using Newtonsoft.Json;

namespace AIChat.Services
{
    public class ConversationStorage
    {
        private readonly string _storagePath;
        private const string StorageFileName = "conversations.json";

        public ConversationStorage()
        {
            var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var appFolder = Path.Combine(appDataPath, "AIChat");
            Directory.CreateDirectory(appFolder);
            _storagePath = Path.Combine(appFolder, StorageFileName);
        }

        public List<Conversation> LoadConversations()
        {
            if (!File.Exists(_storagePath))
                return new List<Conversation>();

            try
            {
                var json = File.ReadAllText(_storagePath);
                return JsonConvert.DeserializeObject<List<Conversation>>(json) ?? new List<Conversation>();
            }
            catch
            {
                return new List<Conversation>();
            }
        }

        public void SaveConversations(List<Conversation> conversations)
        {
            try
            {
                var json = JsonConvert.SerializeObject(conversations, Formatting.Indented);
                File.WriteAllText(_storagePath, json);
            }
            catch
            {
                // Handle error silently or log it
            }
        }

        public void SaveConversation(Conversation conversation)
        {
            var conversations = LoadConversations();
            var existing = conversations.FirstOrDefault(c => c.Id == conversation.Id);
            
            if (existing != null)
            {
                existing.Title = conversation.Title;
                existing.Messages = conversation.Messages;
                existing.UpdatedAt = DateTime.Now;
            }
            else
            {
                conversations.Add(conversation);
            }

            SaveConversations(conversations);
        }

        public void DeleteConversation(string conversationId)
        {
            var conversations = LoadConversations();
            conversations.RemoveAll(c => c.Id == conversationId);
            SaveConversations(conversations);
        }
    }
}
