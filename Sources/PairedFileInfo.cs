using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

public class PairedFileInfo : INotifyPropertyChanged
{
	private readonly FileInfo _verifiedFile;
	private readonly FileInfo _generatedFile;
	private readonly DirectoryInfo _originalVerifiedDirectory;
	private bool? _areDifferent;
	private bool _rewrite;

	// Comparison settings - defaultně zapnuté (on)
	public static bool UseBinaryComparison { get; set; } = true;
	public static bool UseLengthComparison { get; set; } = true;

	public event PropertyChangedEventHandler? PropertyChanged;

	protected virtual void OnPropertyChanged( [CallerMemberName] string? propertyName = null )
	{
		PropertyChanged?.Invoke( this, new PropertyChangedEventArgs( propertyName ) );
	}

	public PairedFileInfo( DirectoryInfo originalVerifiedDirectory, FileInfo verifiedFile, FileInfo generatedFile )
	{
		_originalVerifiedDirectory = originalVerifiedDirectory;
		_verifiedFile = verifiedFile;
		_generatedFile = generatedFile;
	}

	public string Name => _verifiedFile.Name;
	public string FullPath => _verifiedFile.FullName;
	public DirectoryInfo? OriginalVerifiedDirectory => _originalVerifiedDirectory;

	public bool Rewrite
	{
		get => _rewrite;
		set
		{
			if( _rewrite != value )
			{
				_rewrite = value;
				OnPropertyChanged();
			}
		}
	}

	public bool AreDifferent
	{
		get
		{
			if( !_areDifferent.HasValue )
			{
				CompareDifferences();
			}
			return _areDifferent.Value;
		}
	}

	public string GetHtmlDiff()
	{
		var verifiedContent = File.ReadAllText(_verifiedFile.FullName);
		var generatedContent = File.ReadAllText(_generatedFile.FullName);

		var diffBuilder = new InlineDiffBuilder(new Differ());
		var diff = diffBuilder.BuildDiffModel(verifiedContent, generatedContent);

		var sb = new StringBuilder();
		sb.AppendLine( @"<!DOCTYPE html>
<html>
<head>
    <meta charset='utf-8'>
    <title>File Comparison</title>
    <style>
        body { 
            font-family: Consolas, monospace; 
            font-size: 12px; 
            margin: 0; 
            padding: 20px;
            background-color: #f5f5f5;
        }
        .container {
            background-color: white;
            box-shadow: 0 0 10px rgba(0,0,0,0.1);
            border-radius: 5px;
            padding: 20px;
            margin: 0 auto;
            max-width: 1200px;
        }
        .header {
            font-size: 16px;
            font-weight: bold;
            margin-bottom: 20px;
            padding-bottom: 10px;
            border-bottom: 1px solid #eee;
        }
        .diff-content {
            background-color: #fafafa;
            border: 1px solid #eee;
            border-radius: 3px;
        }
        .line { 
            white-space: pre; 
            padding: 2px 10px;
            display: flex;
            align-items: flex-start;
        }
        .line:hover {
            background-color: #f0f0f0;
        }
        .inserted { background-color: #e6ffe6; }
        .deleted { background-color: #ffe6e6; }
        .modified { background-color: #ffffd9; }
        .line-number { 
            color: #666;
            margin-right: 20px;
            min-width: 40px;
            text-align: right;
            user-select: none;
        }
        .line-content {
            flex: 1;
        }
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>File Comparison: " + Name + @"</div>
        <div class='diff-content'>" );

		int oldLineNumber = 1;
		int newLineNumber = 1;

		foreach( var line in diff.Lines )
		{
			var cssClass = line.Type switch
			{
				ChangeType.Inserted => "inserted",
				ChangeType.Deleted => "deleted",
				ChangeType.Modified => "modified",
				_ => ""
			};

			string lineNumberDisplay = line.Type switch
			{
				ChangeType.Inserted => $"+ {newLineNumber++}",
				ChangeType.Deleted => $"- {oldLineNumber++}",
				_ => $"{oldLineNumber++}"
			};

			if( line.Type != ChangeType.Deleted ) newLineNumber++;

			sb.AppendLine( $"<div class='line {cssClass}'>" );
			sb.AppendLine( $"<span class='line-number'>{lineNumberDisplay}</span>" );
			sb.AppendLine( $"<span class='line-content'>{System.Web.HttpUtility.HtmlEncode( line.Text )}</span>" );
			sb.AppendLine( "</div>" );
		}

		sb.AppendLine( @"        </div>
    </div>
</body>
</html>" );

		return sb.ToString();
	}

	private void CompareDifferences()
	{
		try
		{
			var verifiedString = File.ReadAllText(_verifiedFile.FullName);
			var testedString = File.ReadAllText(_generatedFile.FullName);

			// Textové porovnání (vždy zapnuté)
			var differences = InlineDiffBuilder.Diff(verifiedString, testedString);
			bool hasDifferences = differences.HasDifferences;

			// Binární porovnání (pokud je zapnuté v nastavení)
			bool binaryDifferent = false;
			if( UseBinaryComparison )
			{
				bool areEqual = AreFilesEqual(_verifiedFile.FullName, _generatedFile.FullName);
				binaryDifferent = !areEqual;
			}

			// Porovnání délky (pokud je zapnuté v nastavení)
			bool lengthDifferent = false;
			if( UseLengthComparison )
			{
				lengthDifferent = verifiedString.Length != testedString.Length;
			}

			// Soubory jsou různé, pokud se liší v jakémkoliv aktivním typu porovnání
			_areDifferent = hasDifferences || binaryDifferent || lengthDifferent;
		}
		catch( Exception )
		{
			_areDifferent = true;
		}
	}

	public static bool AreFilesEqual( string filePath1, string filePath2 )
	{
		const int bufferSize = 4096;

		using( FileStream fs1 = new FileStream( filePath1, FileMode.Open, FileAccess.Read ) )
		using( FileStream fs2 = new FileStream( filePath2, FileMode.Open, FileAccess.Read ) )
		{
			if( fs1.Length != fs2.Length )
				return false;

			byte[] buffer1 = new byte[bufferSize];
			byte[] buffer2 = new byte[bufferSize];

			int bytesRead1, bytesRead2;

			while( ( bytesRead1 = fs1.Read( buffer1, 0, bufferSize ) ) > 0 )
			{
				bytesRead2 = fs2.Read( buffer2, 0, bufferSize );

				if( bytesRead1 != bytesRead2 )
					return false;

				for( int i = 0 ; i < bytesRead1 ; i++ )
				{
					if( buffer1[i] != buffer2[i] )
						return false;
				}
			}

			return true;
		}
	}

	public void CopyAndUpdateFiles()
	{
		File.Copy( _generatedFile.FullName, _verifiedFile.FullName, true );

		if( _generatedFile.Extension.Contains( "lst" ) )
		{
			DirectoryInfo? docXfile = _generatedFile.Directory;
			if( docXfile != null )
			{
				var filedocX = new FileInfo(Path.Combine(docXfile.FullName, Path.ChangeExtension(_generatedFile.Name, "html")));
				if( filedocX.Exists )
				{
					DirectoryInfo? olddocXfile = _verifiedFile.Directory;
					var oldfiledocX = new FileInfo(Path.Combine(olddocXfile.FullName, Path.ChangeExtension(_verifiedFile.Name, "html")));
					if( oldfiledocX.Exists )
					{
						File.Copy( filedocX.FullName, oldfiledocX.FullName, true );
					}
				}
			}
		}
		else if( _verifiedFile.Extension == ".tcl" )
		{
			var stringPartOpened = "_exp-test-dbopened.tcl";
			var stringPartNew = "_exp-test-dbnew.tcl";
			var newTCL = _generatedFile.FullName.Replace(stringPartOpened, stringPartNew);
			File.Copy( newTCL, _generatedFile.FullName, true );
			File.Copy( newTCL, _verifiedFile.FullName, true );
		}

		_areDifferent = null;
		OnPropertyChanged( nameof( AreDifferent ) );
	}

	// Metoda pro invalidaci cache při změně nastavení
	public void InvalidateComparisonCache()
	{
		_areDifferent = null;
		OnPropertyChanged( nameof( AreDifferent ) );
	}
}
