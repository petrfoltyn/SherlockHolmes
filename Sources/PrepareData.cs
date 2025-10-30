using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace SherlockHolmes.Sources
{
	public class TestFileInfo
	{
		private readonly FileInfo fileInfo;

		public TestFileInfo( FileInfo fileInfo, string originalPath )
		{
			this.fileInfo = fileInfo;
			ComparisionPath = fileInfo.FullName.Replace( originalPath, "" );
			var stringPart = "_exp-test-dbopened.tcl";
			if( fileInfo.Name.Contains( stringPart ) )
			{
				ComparisionPath = ComparisionPath.Replace( stringPart, "_compare.tcl" );
			}
		}

		public TestFileInfo( FileInfo fileInfo, string originalPath, string removeString, DirectoryInfo generatedDirectoryInfo )
		{
			this.fileInfo = fileInfo;
			ComparisionPath = fileInfo.FullName.ToLower().Replace( originalPath.ToLower(), "" );
			ComparisionPath = ComparisionPath.Replace( removeString.ToLower(), "" );
			OriginalGeneratedDirectory = generatedDirectoryInfo;
			if( fileInfo.Extension == ".tcl" )
			{
				ComparisionPath = ComparisionPath.Replace( ".tcl", "_compare.tcl" );
			}
		}

		public FileInfo FileInfo { get { return fileInfo; } }

		public string ComparisionPath { get; private set; }

		public DirectoryInfo? OriginalGeneratedDirectory { get; private set; }
	}

	public class PrepareData
	{
		private readonly DirectoryInfo[]? _verifiedDirectories = null;

		private ConcurrentBag<PairedFileInfo> _pairedFileInfos = new ConcurrentBag<PairedFileInfo>();

		public List<PairedFileInfo> PairedFileInfos { get { return _pairedFileInfos.ToList(); } }

		public PrepareData( DirectoryInfo verifiedDirectoryInfo, DirectoryInfo generatedDirectoryInfo )
		{
			try
			{
				_verifiedDirectories = PrepareVerifiedDirectories( verifiedDirectoryInfo.FullName );

				string[] pattern = { "*.lst", "*.xml", "*.csv", "*.tcl" };

				// Use ConcurrentBag for thread-safe collection
				var verifiedFiles = new ConcurrentBag<TestFileInfo>();
				var generatedFiles = new ConcurrentBag<TestFileInfo>();

				// Parallel processing of verified directories
				Parallel.ForEach( _verifiedDirectories, directory =>
				{
					foreach( var pat in pattern )
					{
						var files = directory.GetFiles(pat, SearchOption.AllDirectories)
							.Select(x => new TestFileInfo(x, "\\verified", verifiedDirectoryInfo.FullName, directory));
						foreach( var file in files )
						{
							verifiedFiles.Add( file );
						}
					}
				} );

				// Parallel processing of generated files
				Parallel.ForEach( pattern, pat =>
				{
					var files = generatedDirectoryInfo.GetFiles(pat, SearchOption.AllDirectories)
						.Where(x => !x.DirectoryName.Contains("verified\\Reports"))
						.Select(x => new TestFileInfo(x, generatedDirectoryInfo.FullName));
					foreach( var file in files )
					{
						generatedFiles.Add( file );
					}
				} );

				var verifiedFilesList = verifiedFiles.ToList();
				var generatedFilesList = generatedFiles.ToList();

				_pairedFileInfos = new ConcurrentBag<PairedFileInfo>();
				var totalFiles = verifiedFilesList.Count;

				// Parallel comparison of files
				Parallel.ForEach(
					from v in verifiedFilesList
					join t in generatedFilesList
					on v.ComparisionPath.ToLower() equals t.ComparisionPath.ToLower()
					select new { Verified = v, Generated = t },
					item => CompareFiles( item.Verified, item.Generated, _pairedFileInfos ) );

				_pairedFileInfos.ToList();
			}
			catch( Exception ex )
			{
				throw new Exception( ex.Message );
			}
			finally
			{
			}
		}

		private static void CompareFiles( TestFileInfo verified, TestFileInfo generated, ConcurrentBag<PairedFileInfo> results )
		{
			try
			{
				var verifiedString = File.ReadAllText(verified.FileInfo.FullName);
				var testedString = File.ReadAllText(generated.FileInfo.FullName);

				results.Add( new PairedFileInfo( verified.OriginalGeneratedDirectory, verified.FileInfo, generated.FileInfo ) );
			}

			catch( Exception ex )
			{
				System.Diagnostics.Debug.WriteLine( $"Error comparing files {verified.FileInfo.Name}: {ex.Message}" );
			}
		}

		public static IEnumerable<FileInfo> GetFiles( DirectoryInfo directoryInfo, string[] searchPatterns,
			SearchOption searchOption = SearchOption.TopDirectoryOnly )
		{
			return searchPatterns.AsParallel()
							   .SelectMany( searchPattern => directoryInfo.GetFiles( searchPattern, searchOption ) );
		}

		public static IEnumerable<TestFileInfo> GetFiles( DirectoryInfo[] directoryInfo, string[] searchPatterns,
			string pathVerified, SearchOption searchOption = SearchOption.TopDirectoryOnly )
		{
			return directoryInfo.AsParallel()
							  .SelectMany( directory =>
								  searchPatterns.AsParallel()
											  .SelectMany( searchPattern =>
												  directory.GetFiles( searchPattern, searchOption )
														 .Select( s => new TestFileInfo( s, "\\verified", pathVerified, directory ) ) ) );
		}

		public static DirectoryInfo[] PrepareVerifiedDirectories( string pathVerified )
		{
			var verifiedDirectoryInfo = new DirectoryInfo(pathVerified);
			DirectoryInfo[] allVerifiedDirectories = verifiedDirectoryInfo.GetDirectories("*.*", SearchOption.AllDirectories);

			var verifiedDirectories = new List<DirectoryInfo>();
			var testedFilesWithOutExtensions = new List<string>();

			using( var file = new StreamReader( Path.Combine( pathVerified, "veri-all.inp" ) ) )
			{
				string line;
				while( ( line = file.ReadLine() ) != null )
				{
					if( line.StartsWith( "#" ) ) continue;
					if( Path.GetExtension( line ).Trim().ToLower() == ".tcl" )
					{
						var fileWithoutExtension = Path.GetFileNameWithoutExtension(line);
						testedFilesWithOutExtensions.Add( fileWithoutExtension );
					}
				}
			}

			// Parallel processing for directory verification
			var verifiedDirectoriesSet = new ConcurrentBag<DirectoryInfo>();
			Parallel.ForEach( testedFilesWithOutExtensions, testedFile =>
			{
				var found = allVerifiedDirectories.FirstOrDefault(x =>
					x.Name.Equals(testedFile, StringComparison.OrdinalIgnoreCase));
				if( found != null && IsDCE( found ) )
				{
					verifiedDirectoriesSet.Add( found );
				}
			} );

			return verifiedDirectoriesSet.ToArray();
		}

		public static bool IsDCE( DirectoryInfo directoryInfo )
		{
			var fileInfo = new FileInfo(Path.Combine(directoryInfo.FullName, "info.txt"));
			if( fileInfo.Exists )
			{
				var parsedTxtFile = HelperFileOperation.ParseInfoTxtFile(fileInfo);
				if( parsedTxtFile == null )
				{
					return false;
				}
				var tagsBlock = parsedTxtFile.TextBlocks.Bloks.FirstOrDefault(x =>
					x.Name.Equals("Tags", StringComparison.OrdinalIgnoreCase));
				if( tagsBlock == null ) return false;
				return tagsBlock.Content.Any( x =>
					x.Trim().Equals( "DCE", StringComparison.OrdinalIgnoreCase ) );
			}
			return false;
		}

		public void MoveLstFile()
		{
			string[] pattern = { "*.lst" };
			string pathVerified = @"d:\\Bridge\\Documentation\\Examples";

			var verifiedFiles = GetFiles(_verifiedDirectories, pattern, pathVerified, SearchOption.AllDirectories);

			Parallel.ForEach( verifiedFiles, file =>
			{
				DirectoryInfo? directory = file.FileInfo.Directory;
				if( directory?.Name == "Temp" )
				{
					try
					{
						var fileName = file.FileInfo.FullName;
						var destinationFile = Path.Combine(directory.Parent.FullName, file.FileInfo.Name);

						if( File.Exists( fileName ) )
						{
							File.Copy( fileName, destinationFile, true );
							File.Delete( fileName );

							if( !Directory.EnumerateFileSystemEntries( directory.FullName ).Any() )
							{
								Directory.Delete( directory.FullName, true );
							}
						}
					}
					catch( Exception ex )
					{
						System.Diagnostics.Debug.WriteLine( $"Error moving file {file.FileInfo.Name}: {ex.Message}" );
					}
				}
			} );
		}
	}
}