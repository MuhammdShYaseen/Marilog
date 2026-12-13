using Marilog.Domain.Entities.SystemEntities;
using Microsoft.EntityFrameworkCore;

namespace Marilog.Application.Extensions
{
    public static class DocumentTreeExtensions
    {
        /// <summary>
        /// Walks up from a document to its top-level document (the root) and returns the root's id
        /// and the group it holds — the group of the whole tree.
        /// forbiddenId: a document that must not be met on the way up. Linking document X under a parent
        /// passes X here: meeting X means the parent is X itself or one of X's own children.
        /// Whole rows are loaded (no projection) so the walk also works where DocumentGroupId isn't mapped (the ship).
        /// </summary>
        public static async Task<(int RootId, int? GroupId)> FindRootAsync(this IQueryable<Document> documents,
            int documentId, CancellationToken ct, int? forbiddenId = null)
        {
            var visited = new HashSet<int>();
            var currentId = documentId;

            while (true)
            {
                if (currentId == forbiddenId)
                    throw new InvalidOperationException("A document can't be linked under itself or one of its own children.");

                if (!visited.Add(currentId))
                    throw new InvalidOperationException(
                        $"The parent links above document {documentId} loop back on themselves. Fix the parent links first.");

                var document = await documents.AsNoTracking().FirstOrDefaultAsync(x => x.Id == currentId, ct)
                    ?? throw new KeyNotFoundException($"Document {currentId} not found.");

                if (document.ParentDocumentId is not int parentId)
                    return (document.Id, document.DocumentGroupId);

                currentId = parentId;
            }
        }
    }
}