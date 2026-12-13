namespace Marilog.Contracts.DTOs.Requests.DocumentGroupDTOs
{
    public class AddDocumentsToGroupRequest
    {
        // Top-level documents only — their children come with them.
        public List<int> DocumentIds { get; set; } = [];
    }
}