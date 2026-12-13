namespace Marilog.Contracts.DTOs.Requests.DocumentGroupDTOs
{
    public class CreateDocumentGroupRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}