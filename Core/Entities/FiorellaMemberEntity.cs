namespace MyEventApi.Core.Entities
{
    public class FiorellaMemberEntity
    {
        public string Phone { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}