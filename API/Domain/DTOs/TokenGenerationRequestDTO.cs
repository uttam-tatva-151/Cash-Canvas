namespace CashCanvas.Core.DTOs
{
    public class TokenGenerationRequestDTO
    {
        public Guid UserId { get; set; }
        public string Email { get; set; } = null!;
        public string Purpose { get; set; } = null!;
        public TimeSpan Expiry { get; set; }
        public bool HttpOnly { get; set; } = true;
        public bool Secure { get; set; } = true;
        public string Fingerprint { get; set; } = null!;
        public Dictionary<string, string> AdditionalClaims { get; set; } = [];
        public string Audience { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public DateTime? NotBefore { get; set; }
    }
}

