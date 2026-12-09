using System.Net.Http.Json;

namespace MyPet.Services
{
    // Talks to Ollama: an AI model that runs on this computer (free, no API key, nothing leaves the computer).
    //   Install Ollama, then once:  ollama pull llama3.1      (it answers on http://localhost:11434)
    // The address and the model are in appsettings.json ("Ollama": { "Url", "Model" }).
    // Program.cs registers it with builder.Services.AddHttpClient<OllamaService>(), so a controller only asks
    // for it in its constructor, the same way it asks for ApplicationDbContext.
    public class OllamaService
    {
        private readonly HttpClient _http;

        // the model's name, e.g. "llama3.1" (AIReports.Model keeps it with each AI report)
        public string Model { get; }

        public OllamaService(HttpClient http, IConfiguration config)
        {
            _http = http;
            _http.BaseAddress = new Uri(config["Ollama:Url"] ?? "http://localhost:11434");
            _http.Timeout = TimeSpan.FromSeconds(120);      // the first answer is slow: Ollama loads the model first
            Model = config["Ollama:Model"] ?? "llama3.1";
        }

        // Sends a conversation and returns the AI's answer,
        // or null when Ollama is not running or does not answer (the pages then show a message).
        //   messages: the "system" message first (the rules), then "user" and "assistant" messages in order
        public async Task<string?> ChatAsync(List<OllamaMessage> messages)
        {
            // what Ollama's /api/chat expects (sent as JSON):
            //   stream = false: the whole answer in one response
            //   num_ctx: how much text the model reads at once (the rules and the database lists are long)
            //   temperature: low = sticks to the facts it was given
            //   num_predict: the longest answer (in tokens, about 3/4 of a word each), so an answer can't go on forever
            //   think = false: models that "think" first (like qwen3.5) answer straight away; the others ignore it
            var request = new
            {
                model = Model,
                messages = messages,
                stream = false,
                think = false,
                options = new { num_ctx = 8192, temperature = 0.3, num_predict = 800 }
            };

            try
            {
                var response = await _http.PostAsJsonAsync("/api/chat", request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;            // e.g. the model is not pulled yet
                }

                // Ollama answers { "message": { "role": "assistant", "content": "..." }, ... }
                var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>();
                string? answer = result?.Message?.Content;
                if (string.IsNullOrWhiteSpace(answer))
                {
                    return null;
                }
                return answer.Trim();
            }
            catch (HttpRequestException)
            {
                return null;                // Ollama is not running
            }
            catch (TaskCanceledException)
            {
                return null;                // no answer within the timeout
            }
        }
    }

    // one message of the conversation: Role = "system", "user" or "assistant"
    public class OllamaMessage
    {
        public string Role { get; set; } = "";
        public string Content { get; set; } = "";
    }

    // the part of Ollama's answer we read
    public class OllamaChatResponse
    {
        public OllamaMessage? Message { get; set; }
    }
}
