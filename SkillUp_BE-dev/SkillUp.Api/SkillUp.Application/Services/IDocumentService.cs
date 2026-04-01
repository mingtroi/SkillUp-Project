using SkillUp.Application.DTOs;

namespace SkillUp.Application.Services
{
    public interface IDocumentService
    {
        Task<IEnumerable<DocumentDto>> GetDocumentsByCourseAsync(int courseId);
        Task<DocumentDto?> GetDocumentByIdAsync(int id);
        Task<DocumentDto> CreateDocumentAsync(CreateDocumentDto dto, int createdBy);
        Task<DocumentDto?> UpdateDocumentAsync(int id, UpdateDocumentDto dto);
        Task<bool> DeleteDocumentAsync(int id);
        Task<string?> GetDownloadUrlAsync(int documentId);
    }
}


