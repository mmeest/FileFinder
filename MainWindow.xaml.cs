using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using FileFinder.Models;
using FileFinder.Services;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Windows.Storage;
using Windows.Storage.Pickers;
using Microsoft.UI.Xaml.Media.Animation;

namespace FileFinder
{
    public sealed partial class MainWindow : Window
    {
        private FileSearchService _searchService;
        private ObservableCollection<FileSearchResult> _searchResults;
        private bool _isSearching = false;

        public MainWindow()
        {
            this.InitializeComponent();
            _searchService = new FileSearchService();
            _searchResults = new ObservableCollection<FileSearchResult>();
            
            // Set up data binding
            ResultsListView.ItemsSource = _searchResults;
            
            // Subscribe to search progress events
            _searchService.SearchProgress += OnSearchProgress;
            
            // Set up keyboard shortcuts
            this.KeyDown += MainWindow_KeyDown;
            
            // Focus search box on startup
            SearchTextBox.Focus(FocusState.Programmatic);
        }

        private void MainWindow_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Escape && _isSearching)
            {
                StopSearch();
            }
        }

        private async void SearchButton_Click(object sender, RoutedEventArgs e)
        {
            if (_isSearching)
            {
                StopSearch();
                return;
            }

            await StartSearch();
        }

        private void StopButton_Click(object sender, RoutedEventArgs e)
        {
            StopSearch();
        }

        private async void SearchTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
        {
            if (e.Key == Windows.System.VirtualKey.Enter && !_isSearching)
            {
                await StartSearch();
            }
        }

        private async Task StartSearch()
        {
            var query = SearchTextBox.Text?.Trim();
            if (string.IsNullOrEmpty(query))
            {
                ShowStatus("Please enter a search term", false);
                return;
            }

            _isSearching = true;
            _searchResults.Clear();
            
            SearchButton.Content = "Stop";
            SearchButton.IsEnabled = true;
            StopButton.IsEnabled = true;
            SearchProgressBar.Visibility = Visibility.Visible;
            
            ShowStatus("Searching...", true);

            try
            {
                var options = GetSearchOptions();
                var results = await _searchService.SearchAsync(query, options);
                
                foreach (var result in results)
                {
                    _searchResults.Add(result);
                }

                ShowStatus($"Found {_searchResults.Count} results", false);
            }
            catch (Exception ex)
            {
                ShowStatus($"Search error: {ex.Message}", false);
            }
            finally
            {
                _isSearching = false;
                SearchButton.Content = "Find Now";
                SearchButton.IsEnabled = true;
                StopButton.IsEnabled = false;
                SearchProgressBar.Visibility = Visibility.Collapsed;
            }
        }

        private void StopSearch()
        {
            if (_isSearching)
            {
                _searchService.CancelSearch();
                _isSearching = false;
                SearchButton.Content = "Find Now";
                SearchButton.IsEnabled = true;
                StopButton.IsEnabled = false;
                SearchProgressBar.Visibility = Visibility.Collapsed;
                ShowStatus("Search stopped", false);
            }
        }

        private SearchOptions GetSearchOptions()
        {
            var options = new SearchOptions
            {
                SearchPaths = new[] { @"C:\" },
                IncludeSubdirectories = IncludeSubdirsCheckBox.IsChecked ?? true,
                CaseSensitive = CaseSensitiveCheckBox.IsChecked ?? false,
                UseRegex = UseRegexCheckBox.IsChecked ?? false,
                MaxResults = 10000
            };

            // Set search type
            if (SearchNameRadio.IsChecked == true)
                options.SearchType = SearchType.Name;
            else if (SearchContentRadio.IsChecked == true)
                options.SearchType = SearchType.Content;
            else if (SearchAllRadio.IsChecked == true)
                options.SearchType = SearchType.All;

            // Set file extensions
            if (FileTypeComboBox.SelectedItem is ComboBoxItem selectedType && selectedType.Tag is string extensions)
            {
                if (!string.IsNullOrEmpty(extensions))
                {
                    options.FileExtensions = extensions.Split(';');
                }
            }

            // Set size filter
            if (SizeComboBox.SelectedItem is ComboBoxItem selectedSize && selectedSize.Tag is string sizeRange)
            {
                if (!string.IsNullOrEmpty(sizeRange))
                {
                    var parts = sizeRange.Split('-');
                    if (parts.Length == 2)
                    {
                        options.MinSize = long.Parse(parts[0]);
                        options.MaxSize = long.Parse(parts[1]);
                    }
                    else if (parts.Length == 1)
                    {
                        options.MinSize = long.Parse(parts[0]);
                    }
                }
            }

            // Set date filter
            if (DateComboBox.SelectedItem is ComboBoxItem selectedDate && selectedDate.Tag is string dateRange)
            {
                if (!string.IsNullOrEmpty(dateRange))
                {
                    var now = DateTime.Now;
                    switch (dateRange)
                    {
                        case "today":
                            options.ModifiedAfter = now.Date;
                            break;
                        case "yesterday":
                            options.ModifiedAfter = now.Date.AddDays(-1);
                            options.ModifiedBefore = now.Date;
                            break;
                        case "week":
                            options.ModifiedAfter = now.Date.AddDays(-7);
                            break;
                        case "month":
                            options.ModifiedAfter = now.Date.AddDays(-30);
                            break;
                        case "year":
                            options.ModifiedAfter = now.Date.AddDays(-365);
                            break;
                    }
                }
            }

            return options;
        }

        private void OnSearchProgress(object sender, SearchProgressEventArgs e)
        {
            DispatcherQueue.TryEnqueue(() =>
            {
                if (e.IsComplete)
                {
                    ShowStatus($"Search complete - Found {e.ResultsFound} results", false);
                }
                else
                {
                    ShowStatus($"Searching... {e.FilesProcessed} files processed, {e.ResultsFound} results found", true);
                }
            });
        }

        private void ShowStatus(string message, bool isSearching)
        {
            StatusText.Text = message;
            SearchProgressBar.Visibility = isSearching ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void ResultsListView_DragItemsStarting(object sender, DragItemsStartingEventArgs e)
        {
            var items = e.Items.Cast<FileSearchResult>().ToList();
            var filePaths = items.Select(item => item.FullPath).ToList();
            
            e.Data.SetText(string.Join("\n", filePaths));
            e.Data.RequestedOperation = Windows.ApplicationModel.DataTransfer.DataPackageOperation.Copy;
        }

        private async void NewSearchButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = "";
            _searchResults.Clear();
            ShowStatus("Ready to search", false);
            
            // Reset filters to default
            SearchNameRadio.IsChecked = true;
            FileTypeComboBox.SelectedIndex = 0;
            SizeComboBox.SelectedIndex = 0;
            DateComboBox.SelectedIndex = 0;
            CaseSensitiveCheckBox.IsChecked = false;
            UseRegexCheckBox.IsChecked = false;
            IncludeSubdirsCheckBox.IsChecked = true;
            
            SearchTextBox.Focus(FocusState.Programmatic);
        }

        private async void OpenFolderButton_Click(object sender, RoutedEventArgs e)
        {
            var folderPicker = new FolderPicker();
            folderPicker.FileTypeFilter.Add("*");
            
            var hwnd = WinRT.Interop.WindowNative.GetWindowHandle(this);
            WinRT.Interop.InitializeWithWindow.Initialize(folderPicker, hwnd);
            
            var folder = await folderPicker.PickSingleFolderAsync();
            if (folder != null)
            {
                // Update search paths to include selected folder
                // This would require modifying the search service to accept custom paths
                ShowStatus($"Selected folder: {folder.Path}", false);
            }
        }

        private void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            // TODO: Implement settings dialog
            ShowStatus("Settings not implemented yet", false);
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
