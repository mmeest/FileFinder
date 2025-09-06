# File Finder

A modern Windows file search desktop application that combines the simplicity of Windows 95/98 file search with modern UI and fast NTFS MFT-based searching.

## Features

- **Fast File Search**: Uses NTFS Master File Table (MFT) for quick file name searching
- **Content Search**: Search within file contents using regular expressions
- **Modern UI**: WinUI 3 interface that resembles the classic Windows 95/98 Find Files dialog
- **Advanced Filters**: Filter by file type, size, date modified, and more
- **Drag & Drop**: Drag search results directly to other applications
- **Keyboard Shortcuts**: Alt+Space to focus search box, Enter to search
- **No Background Service**: Lightweight application without heavy indexing

## Requirements

- Windows 10 version 1903 (build 18362) or later
- Windows 11 (recommended)
- .NET 8.0 Runtime
- Broad File System Access permission

## Building

1. Install Visual Studio 2022 with .NET 8.0 and Windows App SDK
2. Open `FileFinder.csproj` in Visual Studio
3. Build and run the application

## Usage

1. **Basic Search**: Enter a file name or pattern in the search box and click "Find Now"
2. **Wildcards**: Use `*` for any characters and `?` for single characters (e.g., `*.txt`, `document*`)
3. **Content Search**: Select "File contents" to search within file contents
4. **Filters**: Use the left panel to filter by file type, size, or date
5. **Advanced Options**: Enable case sensitivity, regular expressions, or subdirectory inclusion

## Search Types

- **File names**: Search in file and folder names
- **File contents**: Search within file contents (supports text files)
- **Both**: Search in both names and contents

## File Type Filters

- All files
- Documents (.doc, .docx, .txt, .pdf, .rtf)
- Images (.jpg, .jpeg, .png, .gif, .bmp, .tiff)
- Videos (.mp4, .avi, .mkv, .mov, .wmv)
- Audio (.mp3, .wav, .flac, .aac, .ogg)
- Archives (.zip, .rar, .7z, .tar, .gz)

## Keyboard Shortcuts

- `Alt + Space`: Focus search box
- `Enter`: Start search
- `Escape`: Stop current search

## Technical Details

- Built with WinUI 3 and .NET 8
- Uses Win32 API for NTFS MFT access
- Supports both light and dark themes
- Optimized for Windows 11 but compatible with Windows 10

## License

This project is open source and available under the MIT License.




