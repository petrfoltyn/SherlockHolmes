using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows;
using System.Windows.Input;
using System.Diagnostics;
using System.Configuration;
using System;
using System.Linq;

namespace SherlockHolmes.Sources
{
    public partial class MainViewModel : INotifyPropertyChanged
    {
        private readonly string? _verifiedPath = @"d:\Bridge\Documentation\Examples";
        private readonly string? _originallyGeneratedPath = @"d:\out\veri";
        private PrepareData? _prepareData;
        private ObservableCollection<PairedFileInfo>? _collection;
        private readonly ListCollectionView? _filteredCollection;
        private VisibilitySettingsByFileExtension _selectedExtensions;
        private bool _showOnlyDifferent;
        private bool _showFullPath;
        private bool _selectAll;
        private string _messageToLog = string.Empty;
        private bool _useBinaryComparison = true;
        private bool _useLengthComparison = true;

        private ICommand? _compareFilesCommand;
        private ICommand? _copyFilesCommand;

        public ICommand CompareFilesCommand => _compareFilesCommand ??= new RelayCommand<PairedFileInfo>( ExecuteCompareFiles );
        public ICommand CopyFilesCommand => _copyFilesCommand ??= new RelayCommand( ExecuteCopyFiles, CanExecuteCopyFiles );

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public bool SelectAll
        {
            get => _selectAll;
            set
            {
                if (_selectAll != value)
                {
                    _selectAll = value;
                    OnPropertyChanged();
                    
                    if (_filteredCollection != null)
                    {
                        foreach (PairedFileInfo item in _filteredCollection)
                        {
                            item.Rewrite = value;
                        }
                    }
                }
            }
        }

        public string MessageToLog
        {
            get => _messageToLog;
            set
            {
                if (_messageToLog != value)
                {
                    _messageToLog = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool ShowOnlyDifferent
        {
            get => _showOnlyDifferent;
            set
            {
                if (_showOnlyDifferent != value)
                {
                    _showOnlyDifferent = value;
                    OnPropertyChanged();
                    _filteredCollection?.Refresh();
                }
            }
        }

        public bool ShowFullPath
        {
            get => _showFullPath;
            set
            {
                if (_showFullPath != value)
                {
                    _showFullPath = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool UseBinaryComparison
        {
            get => _useBinaryComparison;
            set
            {
                if (_useBinaryComparison != value)
                {
                    _useBinaryComparison = value;
                    OnPropertyChanged();
                    
                    // Aktualizace statické property v PairedFileInfo
                    PairedFileInfo.UseBinaryComparison = value;
                    
                    // Invalidace cache všech souborů a refresh
                    InvalidateAllComparisons();
                }
            }
        }

        public bool UseLengthComparison
        {
            get => _useLengthComparison;
            set
            {
                if (_useLengthComparison != value)
                {
                    _useLengthComparison = value;
                    OnPropertyChanged();
                    
                    // Aktualizace statické property v PairedFileInfo
                    PairedFileInfo.UseLengthComparison = value;
                    
                    // Invalidace cache všech souborů a refresh
                    InvalidateAllComparisons();
                }
            }
        }

        private void InvalidateAllComparisons()
        {
            if (_collection != null)
            {
                foreach (var item in _collection)
                {
                    item.InvalidateComparisonCache();
                }
            }
            _filteredCollection?.Refresh();
        }

        public ICollectionView? FilteredCollection => _filteredCollection;

        public ObservableCollection<PairedFileInfo>? Collection
        {
            get => _collection;
            set
            {
                if (_collection != value)
                {
                    _collection = value;
                    OnPropertyChanged();
                }
            }
        }

        

        #region Extension Filters
        public bool ShowTcl
        {
            get => (_selectedExtensions & VisibilitySettingsByFileExtension.TCL) == VisibilitySettingsByFileExtension.TCL;
            set
            {
                if (value)
                    _selectedExtensions |= VisibilitySettingsByFileExtension.TCL;
                else
                    _selectedExtensions &= ~VisibilitySettingsByFileExtension.TCL;
                OnPropertyChanged();
                _filteredCollection?.Refresh();
            }
        }

        public bool ShowXml
        {
            get => (_selectedExtensions & VisibilitySettingsByFileExtension.XML) == VisibilitySettingsByFileExtension.XML;
            set
            {
                if (value)
                    _selectedExtensions |= VisibilitySettingsByFileExtension.XML;
                else
                    _selectedExtensions &= ~VisibilitySettingsByFileExtension.XML;
                OnPropertyChanged();
                _filteredCollection?.Refresh();
            }
        }

        public bool ShowLst
        {
            get => (_selectedExtensions & VisibilitySettingsByFileExtension.LST) == VisibilitySettingsByFileExtension.LST;
            set
            {
                if (value)
                    _selectedExtensions |= VisibilitySettingsByFileExtension.LST;
                else
                    _selectedExtensions &= ~VisibilitySettingsByFileExtension.LST;
                OnPropertyChanged();
                _filteredCollection?.Refresh();
            }
        }

        public bool ShowCsv
        {
            get => (_selectedExtensions & VisibilitySettingsByFileExtension.CSV) == VisibilitySettingsByFileExtension.CSV;
            set
            {
                if (value)
                    _selectedExtensions |= VisibilitySettingsByFileExtension.CSV;
                else
                    _selectedExtensions &= ~VisibilitySettingsByFileExtension.CSV;
                OnPropertyChanged();
                _filteredCollection?.Refresh();
            }
        }
        #endregion

        public MainViewModel()
        {
            _verifiedPath = ConfigurationManager.AppSettings["VerifiedPath"] ;
            _originallyGeneratedPath = ConfigurationManager.AppSettings["OriginallyGeneratedPath"];
            try
            {
                // Initialize with all extensions visible
                _selectedExtensions = VisibilitySettingsByFileExtension.LST;
                
                // Set initial values for filters
                _showOnlyDifferent = true;
                _showFullPath = false;
                
                // Set initial values for comparison settings (defaultně zapnuté - ON)
                _useBinaryComparison = true;
                _useLengthComparison = true;
                
                // Nastavení statických properties v PairedFileInfo
                PairedFileInfo.UseBinaryComparison = _useBinaryComparison;
                PairedFileInfo.UseLengthComparison = _useLengthComparison;

                // Initialize collections
                _collection = new ObservableCollection<PairedFileInfo>();
                _filteredCollection = new ListCollectionView(_collection);
                _filteredCollection.Filter = FilterFiles;

                LoadFiles();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error in MainViewModel constructor: {ex}");
                MessageBox.Show($"Error loading files: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadFiles()
        {
            var dictoryVerified = new DirectoryInfo(_verifiedPath);
            if (!dictoryVerified.Exists)
            {
                MessageBox.Show( $"Verified directory does not exist: {_verifiedPath}");
                return;
            }

            var originallyGeneratedDir = new DirectoryInfo(_originallyGeneratedPath);
            if (!originallyGeneratedDir.Exists)
            {
                MessageBox.Show( $"Generated directory does not exist: {_originallyGeneratedPath}");
                return;
            }

            var directories = Directory.GetDirectories(originallyGeneratedDir.FullName)
                .Select(x => new DirectoryInfo(x))
                .OrderByDescending(y => y.LastWriteTime)
                .ToList();

            if (!directories.Any())
            {
                MessageBox.Show($"No directories found in {originallyGeneratedDir.FullName}");
                return;
            }

            var directoryGenerated = directories.First();
            _prepareData = new PrepareData(dictoryVerified, directoryGenerated);

            Collection?.Clear();
            foreach (var file in _prepareData.PairedFileInfos)
            {
                Collection?.Add(file);
            }

            System.Diagnostics.Debug.WriteLine($"Loaded {Collection?.Count} files");
        }

        private bool FilterFiles(object item)
        {
            if (item is PairedFileInfo fileInfo)
            {
                // Nejprve zkontrolujeme filtr rozdÃ­lnÃ½ch souborÅ¯
                if (ShowOnlyDifferent && !fileInfo.AreDifferent)
                {
                    return false;
                }

                // Pak zkontrolujeme filtr podle pÅ™Ã­pony
                var extension = Path.GetExtension(fileInfo.Name).ToLowerInvariant();
                var flag = extension switch
                {
                    ".tcl" => VisibilitySettingsByFileExtension.TCL,
                    ".xml" => VisibilitySettingsByFileExtension.XML,
                    ".lst" => VisibilitySettingsByFileExtension.LST,
                    ".csv" => VisibilitySettingsByFileExtension.CSV,
                    _ => VisibilitySettingsByFileExtension.NONE
                };

                return (_selectedExtensions & flag) == flag;
            }
            return false;
        }

        private bool CanExecuteCopyFiles()
        {
            return Collection?.Any(x => x.Rewrite) == true && !string.IsNullOrWhiteSpace(MessageToLog);
        }

        private void ExecuteCopyFiles()
        {
            try
            {
                var filesToRewrite = Collection?.Where(x => x.Rewrite);
                foreach (var fileToRewrite in filesToRewrite)
                {
                    fileToRewrite.CopyAndUpdateFiles();
                }

                var infoFiles = filesToRewrite.Select(x => 
                    new FileInfo(Path.Combine(x.OriginalVerifiedDirectory.FullName, "info.txt")));
                
                HelperFileOperation.AddMessageToInfoTxt(
                    infoFiles, 
                    MessageToLog, 
                    "Updated", 
                    Helper.ShortName(), 
                    string.Empty);

                MessageBox.Show("Files have been successfully copied and updated.", 
                    "Success", MessageBoxButton.OK, MessageBoxImage.Information);

                // Reset selections and message
                foreach (var file in Collection.Where(x => x.Rewrite))
                {
                    file.Rewrite = false;
                }
                MessageToLog = string.Empty;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error copying files: {ex.Message}", 
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        
        private void ExecuteCompareFiles( PairedFileInfo fileInfo )
        {
            if( fileInfo == null ) return;

            try
            {
                var html = fileInfo.GetHtmlDiff();

                // VytvoÅ™Ã­me doÄasnÃ½ soubor
                var tempFile = Path.Combine(Path.GetTempPath(), $"diff_{DateTime.Now.Ticks}.html");
                File.WriteAllText( tempFile, html );

                // OtevÅ™eme v prohlÃ­Å¾eÄi
                Process.Start( new ProcessStartInfo
                {
                    FileName = tempFile,
                    UseShellExecute = true
                } );
            }
            catch( Exception ex )
            {
                MessageBox.Show( $"Error comparing files: {ex.Message}",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error );
            }
        }
    }
}
