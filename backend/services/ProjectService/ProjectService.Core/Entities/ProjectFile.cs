namespace ProjectService.Core.Entities
{
    public class ProjectFile
    {
        public Guid Id { get; set; }
        public Guid ProjectId { get; set; }
        public Project Project { get; set; }

        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string FileType { get; set; }
        public long FileSize { get; set; }

        public bool IsDeleted { get; set; } = false;

        public DateTime UploadedAt { get; set; }
        public DateTime LastModifiedAt { get; set; }
        public ProjectFile()
        {
            
        }
    }

}
