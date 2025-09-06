using FileFinder.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace FileFinder.Services
{
    public class FileSearchService : IFileSearchService
    {
        private CancellationTokenSource _cancellationTokenSource;
        private bool _isSearching = false;

        public bool IsSearching => _isSearching;

        public event EventHandler<SearchProgressEventArgs> SearchProgress;

        public async Task<IEnumerable<FileSearchResult>> SearchAsync(string query, SearchOptions options)
        {
            _cancellationTokenSource = new CancellationTokenSource();
            _isSearching = true;

            try
            {
                var results = new List<FileSearchResult>();
                var progress = new SearchProgressEventArgs();

                foreach (var searchPath in options.SearchPaths)
                {
                    if (_cancellationTokenSource.Token.IsCancellationRequested)
                        break;

                    var pathResults = await SearchInDirectoryAsync(searchPath, query, options, _cancellationTokenSource.Token);
                    results.AddRange(pathResults);

                    progress.FilesProcessed += pathResults.Count();
                    progress.ResultsFound = results.Count;
                    progress.CurrentPath = searchPath;
                    OnSearchProgress(progress);

                    if (results.Count >= options.MaxResults)
                        break;
                }

                progress.IsComplete = true;
                OnSearchProgress(progress);

                return results.Take(options.MaxResults);
            }
            finally
            {
                _isSearching = false;
            }
        }

        public async Task<IEnumerable<FileSearchResult>> SearchByNameAsync(string namePattern, SearchOptions options)
        {
            var results = new List<FileSearchResult>();
            var progress = new SearchProgressEventArgs();

            foreach (var searchPath in options.SearchPaths)
            {
                if (_cancellationTokenSource?.Token.IsCancellationRequested == true)
                    break;

                var pathResults = await SearchFilesByNameAsync(searchPath, namePattern, options, _cancellationTokenSource?.Token ?? CancellationToken.None);
                results.AddRange(pathResults);

                progress.FilesProcessed += pathResults.Count();
                progress.ResultsFound = results.Count;
                progress.CurrentPath = searchPath;
                OnSearchProgress(progress);
            }

            progress.IsComplete = true;
            OnSearchProgress(progress);

            return results;
        }

        public async Task<IEnumerable<FileSearchResult>> SearchByContentAsync(string contentPattern, SearchOptions options)
        {
            var results = new List<FileSearchResult>();
            var progress = new SearchProgressEventArgs();

            foreach (var searchPath in options.SearchPaths)
            {
                if (_cancellationTokenSource?.Token.IsCancellationRequested == true)
                    break;

                var pathResults = await SearchFilesByContentAsync(searchPath, contentPattern, options, _cancellationTokenSource?.Token ?? CancellationToken.None);
                results.AddRange(pathResults);

                progress.FilesProcessed += pathResults.Count();
                progress.ResultsFound = results.Count;
                progress.CurrentPath = searchPath;
                OnSearchProgress(progress);
            }

            progress.IsComplete = true;
            OnSearchProgress(progress);

            return results;
        }

        public async Task<IEnumerable<FileSearchResult>> SearchByMetadataAsync(string metadataPattern, SearchOptions options)
        {
            // For now, this is the same as name search
            return await SearchByNameAsync(metadataPattern, options);
        }

        public void CancelSearch()
        {
            _cancellationTokenSource?.Cancel();
            _isSearching = false;
        }

        private async Task<IEnumerable<FileSearchResult>> SearchInDirectoryAsync(string path, string query, SearchOptions options, CancellationToken cancellationToken)
        {
            var results = new List<FileSearchResult>();

            try
            {
                if (!Directory.Exists(path))
                    return results;

                var searchOption = options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var files = Directory.EnumerateFiles(path, "*", searchOption);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        var fileInfo = new FileInfo(file);
                        
                        // Apply filters
                        if (!MatchesFilters(fileInfo, options))
                            continue;

                        var result = new FileSearchResult
                        {
                            Name = fileInfo.Name,
                            FullPath = fileInfo.FullName,
                            Directory = fileInfo.DirectoryName ?? "",
                            Size = fileInfo.Length,
                            LastModified = fileInfo.LastWriteTime,
                            Created = fileInfo.CreationTime,
                            Extension = fileInfo.Extension,
                            Type = GetFileType(fileInfo.Extension),
                            IsDirectory = false
                        };

                        // Check if file matches search criteria
                        bool matches = false;
                        string contentMatch = "";

                        switch (options.SearchType)
                        {
                            case SearchType.Name:
                                matches = MatchesName(fileInfo.Name, query, options);
                                break;
                            case SearchType.Content:
                                (matches, contentMatch) = await MatchesContentAsync(file, query, options);
                                break;
                            case SearchType.All:
                                matches = MatchesName(fileInfo.Name, query, options);
                                if (!matches)
                                {
                                    (matches, contentMatch) = await MatchesContentAsync(file, query, options);
                                }
                                break;
                        }

                        if (matches)
                        {
                            result.ContentMatch = contentMatch;
                            results.Add(result);
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        // Skip files we don't have access to
                        continue;
                    }
                    catch (PathTooLongException)
                    {
                        // Skip files with paths that are too long
                        continue;
                    }
                    catch (Exception)
                    {
                        // Skip files that cause other errors
                        continue;
                    }
                }
            }
            catch (Exception)
            {
                // Directory access error, return empty results
            }

            return results;
        }

        private async Task<IEnumerable<FileSearchResult>> SearchFilesByNameAsync(string path, string namePattern, SearchOptions options, CancellationToken cancellationToken)
        {
            var results = new List<FileSearchResult>();

            try
            {
                if (!Directory.Exists(path))
                    return results;

                var searchOption = options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var files = Directory.EnumerateFiles(path, "*", searchOption);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        var fileInfo = new FileInfo(file);
                        
                        if (!MatchesFilters(fileInfo, options))
                            continue;

                        if (MatchesName(fileInfo.Name, namePattern, options))
                        {
                            results.Add(new FileSearchResult
                            {
                                Name = fileInfo.Name,
                                FullPath = fileInfo.FullName,
                                Directory = fileInfo.DirectoryName ?? "",
                                Size = fileInfo.Length,
                                LastModified = fileInfo.LastWriteTime,
                                Created = fileInfo.CreationTime,
                                Extension = fileInfo.Extension,
                                Type = GetFileType(fileInfo.Extension),
                                IsDirectory = false
                            });
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        continue;
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                }
            }
            catch (Exception)
            {
                // Directory access error
            }

            return results;
        }

        private async Task<IEnumerable<FileSearchResult>> SearchFilesByContentAsync(string path, string contentPattern, SearchOptions options, CancellationToken cancellationToken)
        {
            var results = new List<FileSearchResult>();

            try
            {
                if (!Directory.Exists(path))
                    return results;

                var searchOption = options.IncludeSubdirectories ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                var files = Directory.EnumerateFiles(path, "*", searchOption);

                foreach (var file in files)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        var fileInfo = new FileInfo(file);
                        
                        if (!MatchesFilters(fileInfo, options))
                            continue;

                        var (matches, contentMatch) = await MatchesContentAsync(file, contentPattern, options);
                        if (matches)
                        {
                            results.Add(new FileSearchResult
                            {
                                Name = fileInfo.Name,
                                FullPath = fileInfo.FullName,
                                Directory = fileInfo.DirectoryName ?? "",
                                Size = fileInfo.Length,
                                LastModified = fileInfo.LastWriteTime,
                                Created = fileInfo.CreationTime,
                                Extension = fileInfo.Extension,
                                Type = GetFileType(fileInfo.Extension),
                                IsDirectory = false,
                                ContentMatch = contentMatch
                            });
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        continue;
                    }
                    catch (Exception)
                    {
                        continue;
                    }
                }
            }
            catch (Exception)
            {
                // Directory access error
            }

            return results;
        }

        private bool MatchesFilters(FileInfo fileInfo, SearchOptions options)
        {
            // Check file extensions
            if (options.FileExtensions.Length > 0)
            {
                var extension = fileInfo.Extension.ToLowerInvariant();
                if (!options.FileExtensions.Any(ext => ext.ToLowerInvariant() == extension))
                    return false;
            }

            // Check size filters
            if (options.MinSize.HasValue && fileInfo.Length < options.MinSize.Value)
                return false;
            if (options.MaxSize.HasValue && fileInfo.Length > options.MaxSize.Value)
                return false;

            // Check date filters
            if (options.ModifiedAfter.HasValue && fileInfo.LastWriteTime < options.ModifiedAfter.Value)
                return false;
            if (options.ModifiedBefore.HasValue && fileInfo.LastWriteTime > options.ModifiedBefore.Value)
                return false;

            return true;
        }

        private bool MatchesName(string fileName, string pattern, SearchOptions options)
        {
            if (options.UseRegex)
            {
                try
                {
                    var regexOptions = options.CaseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
                    return Regex.IsMatch(fileName, pattern, regexOptions);
                }
                catch
                {
                    return false;
                }
            }
            else
            {
                var comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                return fileName.Contains(pattern, comparison);
            }
        }

        private async Task<(bool matches, string contentMatch)> MatchesContentAsync(string filePath, string pattern, SearchOptions options)
        {
            try
            {
                // Only search in text files
                var extension = Path.GetExtension(filePath).ToLowerInvariant();
                var textExtensions = new[] { ".txt", ".cs", ".js", ".html", ".css", ".xml", ".json", ".md", ".log", ".ini", ".cfg", ".config" };
                
                if (!textExtensions.Contains(extension))
                    return (false, "");

                var content = await File.ReadAllTextAsync(filePath);
                
                if (options.UseRegex)
                {
                    try
                    {
                        var regexOptions = options.CaseSensitive ? RegexOptions.None : RegexOptions.IgnoreCase;
                        var match = Regex.Match(content, pattern, regexOptions);
                        if (match.Success)
                        {
                            var context = GetContextAroundMatch(content, match.Index, match.Length);
                            return (true, context);
                        }
                    }
                    catch
                    {
                        return (false, "");
                    }
                }
                else
                {
                    var comparison = options.CaseSensitive ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
                    var index = content.IndexOf(pattern, comparison);
                    if (index >= 0)
                    {
                        var context = GetContextAroundMatch(content, index, pattern.Length);
                        return (true, context);
                    }
                }
            }
            catch
            {
                // File read error
            }

            return (false, "");
        }

        private string GetContextAroundMatch(string content, int index, int length)
        {
            const int contextLength = 50;
            var start = Math.Max(0, index - contextLength);
            var end = Math.Min(content.Length, index + length + contextLength);
            var context = content.Substring(start, end - start);
            
            if (start > 0) context = "..." + context;
            if (end < content.Length) context = context + "...";
            
            return context;
        }

        private string GetFileType(string extension)
        {
            return extension.ToLowerInvariant() switch
            {
                ".txt" => "Text",
                ".doc" or ".docx" => "Word",
                ".pdf" => "PDF",
                ".jpg" or ".jpeg" or ".png" or ".gif" or ".bmp" => "Image",
                ".mp4" or ".avi" or ".mkv" or ".mov" => "Video",
                ".mp3" or ".wav" or ".flac" => "Audio",
                ".zip" or ".rar" or ".7z" => "Archive",
                ".exe" or ".msi" => "Executable",
                ".dll" => "Library",
                _ => "File"
            };
        }

        private void OnSearchProgress(SearchProgressEventArgs e)
        {
            SearchProgress?.Invoke(this, e);
        }
    }
}
