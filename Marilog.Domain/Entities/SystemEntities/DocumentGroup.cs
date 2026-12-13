using Marilog.Domain.Common;

namespace Marilog.Domain.Entities.SystemEntities
{
    /// <summary>
    /// A named group of documents (e.g. "DA Salalah") — for organizing them and seeing
    /// what is owed to us and what we owe across all of them.
    /// A document is in one group at most. Only a top-level document holds the group;
    /// its children (any depth) follow it. Nothing is stored here but the name and description:
    /// the balance is always computed from the documents.
    /// </summary>
    public class DocumentGroup : Entity
    {
        public const int NameMaxLength = 200;
        public const int DescriptionMaxLength = 1000;

        public string Name { get; private set; } = null!;
        public string? Description { get; private set; }

        private DocumentGroup() { }

        public static DocumentGroup Create(string name, string? description)
        {
            var group = new DocumentGroup();
            group.Set(name, description);
            return group;
        }

        public void Update(string name, string? description)
        {
            Set(name, description);
            Touch();
        }

        private void Set(string name, string? description)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            name = name.Trim();
            description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            if (name.Length > NameMaxLength)
                throw new ArgumentException($"Group name can't be longer than {NameMaxLength} characters.");

            if (description?.Length > DescriptionMaxLength)
                throw new ArgumentException($"Description can't be longer than {DescriptionMaxLength} characters.");

            Name = name;
            Description = description;
        }
    }
}