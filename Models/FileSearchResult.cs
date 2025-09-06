using System;

namespace FileFinder.Models
{
    public class FileSearchResult
    {
        public string Name { get; set; } = string.Empty;
        public string FullPath { get; set; } = string.Empty;
        public string Directory { get; set; } = string.Empty;
        public long Size { get; set; }
        public DateTime LastModified { get; set; }
        public DateTime Created { get; set; }
        public string Extension { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public bool IsDirectory { get; set; }
        public string ContentMatch { get; set; } = string.Empty;
        public int MatchScore { get; set; }
    }
}

