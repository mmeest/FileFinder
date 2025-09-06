using FileFinder.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FileFinder.Services
{
    public interface IFileSearchService
    {
        Task<IEnumerable<FileSearchResult>> SearchAsync(string query, SearchOptions options);
        Task<IEnumerable<FileSearchResult>> SearchByNameAsync(string namePattern, SearchOptions options);
        Task<IEnumerable<FileSearchResult>> SearchByContentAsync(string contentPattern, SearchOptions options);
        Task<IEnumerable<FileSearchResult>> SearchByMetadataAsync(string metadataPattern, SearchOptions options);
        void CancelSearch();
        bool IsSearching { get; }
        event EventHandler<SearchProgressEventArgs> SearchProgress;
    }

    public class SearchOptions
    {
        public string[] SearchPaths { get; set; } = { @"C:\" };
        public string[] FileExtensions { get; set; } = Array.Empty<string>();
        public DateTime? ModifiedAfter { get; set; }
        public DateTime? ModifiedBefore { get; set; }
        public long? MinSize { get; set; }
        public long? MaxSize { get; set; }
        public bool IncludeSubdirectories { get; set; } = true;
        public bool CaseSensitive { get; set; } = false;
        public bool UseRegex { get; set; } = false;
        public int MaxResults { get; set; } = 10000;
        public SearchType SearchType { get; set; } = SearchType.Name;
    }

    public enum SearchType
    {
        Name,
        Content,
        Metadata,
        All
    }

    public class SearchProgressEventArgs : EventArgs
    {
        public int FilesProcessed { get; set; }
        public int ResultsFound { get; set; }
        public string CurrentPath { get; set; } = string.Empty;
        public bool IsComplete { get; set; }
    }
}

