namespace RCD.Home.Infrastructure.Options
{
    public class MailjetOptions
    {
        public string ApiKey { get; set; } = string.Empty;
        public string ApiSecret { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public List<MailjetRecipient> Recipients { get; set; } = new();
        public int ContactoTemplateId { get; set; }
    }

    public class MailjetRecipient
    {
        public string Email { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
    }
}