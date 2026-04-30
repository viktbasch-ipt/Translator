namespace BotApp.Models
{
    public class StudentState
    {
        public string LastMessage { get; set; } = string.Empty;
        public DateTime LastRequestTime { get; set; } = DateTime.Now;
    }
}
