using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace SherlockHolmes.Sources
{
	public class TestFileHistoryItemComparer : IEqualityComparer<TestFileHistoryItem>
	{
		public bool Equals( TestFileHistoryItem? x, TestFileHistoryItem? y )
		{
			if( x == null || y == null )
			{
				return false;
			}

			var result =  x.GeneratedLine.Contains( y.GeneratedLine ) ;
			return result;

		}
		public int GetHashCode( TestFileHistoryItem obj )
		{
			return obj.GeneratedLine.GetHashCode();
		}
	}

	public class BlockList
	{
		public BlockList()
		{
			Keys =
			[
				"Info",
				"Description",
				"Tags",
				"History"
			];
		}

		public List<string> Keys { get; }

		public bool IsOneOfBlockName( string blockName, string nextline )
		{
			return Keys.Any( x => x == blockName.Trim() ) && nextline.Contains( "---------------------------------------" );
		}
	}

	public class TestTextBlocks
	{
		public TestTextBlocks()
		{
			Bloks = [];
		}

		public List<TestTextBlock>? Bloks { get; } = null;
	}

	public class TestTextBlock( string name )
	{
		public string Name { get; private set; } = name;

		public List<string> Content { get; } = [];
	}

	public class TestFileHistoryItem
	{
		public DateTime Date { get; set; }
		public string? Author { get; set; }
		public string? Status { get; set; }
		public string? Description { get; set; }
		public string? UrlLink { get; set; }
		public TestFile? OriginalTestFile { get; set; }

		public string GeneratedLine
		{
			get
			{
				return "[" + Date.ToString( "yyyy-MM-dd" ) + ", " + Author + "] " + Description;
			}
		}
	}

	public class TestFileStatus
	{
		public string? Name { get; set; }
		public string? Description { get; set; }
	}


	public class TestFile
	{
		public string? FullName { get; set; }
		public string? Name { get; set; }
		public string? Description { get; set; }
		public string? Author { get; set; }
		public string? Link { get; set; }
		public TestFile? OriginalTestFile { get; set; }

		public List<TestFileStatus> Statuses = [];
		public List<TestFileHistoryItem> History = [];
		public TestTextBlocks TextBlocks = new TestTextBlocks();
	}

	public class HelperFileOperation
	{
		public static void CreateTxtTestFile( TestFile testFile, TestFileHistoryItem? testFileHistoryItem = null )
		{
			StringBuilder stringBuilder = new StringBuilder();

			foreach( var block in testFile.TextBlocks.Bloks )
			{
				stringBuilder.AppendLine( block.Name );
				foreach( var content in block.Content )
				{
					stringBuilder.AppendLine( content );
				}
			}

			if( testFileHistoryItem != null )
			{
				stringBuilder.AppendLine( testFileHistoryItem.GeneratedLine );
			}

			File.WriteAllText( Path.ChangeExtension( testFile.FullName, ".txt" ), stringBuilder.ToString() );
		}

		private static Tuple<int, TestTextBlock> ReadBlock( string blockName, BlockList blockList, string[] textLines, int index )
		{
			TestTextBlock textBlock = new TestTextBlock( blockName );
			if( blockList.IsOneOfBlockName( blockName, textLines[index + 1] ) )
			{
				index += 2;
				while( !blockList.IsOneOfBlockName( textLines[index], textLines[index + 1] ) )
				{
					textBlock.Content.Add( textLines[index] );
					index++;
					if( textLines.Count() <= index + 1 )
					{
						textBlock.Content.Add( textLines[index] );
						break;
					}
				}
			}
			return new Tuple<int, TestTextBlock>( index, textBlock );
		}

		public static TestFile ParseInfoTxtFile( FileInfo txtFile )
		{
			try
			{
				BlockList blockList = new BlockList();
				TestTextBlocks testTextBlocks = new TestTextBlocks();
				var textLines = File.ReadAllLines( txtFile.FullName ).ToList();

				List<Tuple<string, int>> keyPosition = [];

				TestTextBlock? testTextBlock = null;
				for( int i = 0 ; i < textLines.Count ; i++ )
				{
					var keyBlock = blockList.Keys.FirstOrDefault( key => textLines[i].ToLower().Trim() == key.ToLower() && textLines[i].ToLower().Trim().Count() == key.ToLower().Count() );

					if( keyBlock != null )
					{
						testTextBlock = new TestTextBlock( keyBlock );
						testTextBlocks.Bloks.Add( testTextBlock );
					}
					else
					{
						if( testTextBlock == null )
						{
							MessageBox.Show( $"The file {txtFile} is in bad format!" );
							return null;
						}
						
						testTextBlock.Content.Add( textLines[i] );
					}
				}

				var testFile = new TestFile
				{
					FullName = txtFile.FullName,
					TextBlocks = testTextBlocks
				};
				return testFile;
			}
			catch
			{
				MessageBox.Show( $"The file {txtFile} is in bad format!" );
			}
			return null;
		}

		public static List<TestFile> ParseTestFiles( IEnumerable<FileInfo> txtFiles )
		{

			List<TestFile> testFiles = [];

			foreach( var txtFile in txtFiles )
			{
				var testFile = ParseInfoTxtFile( txtFile );
				if( testFile != null )
				{
					testFiles.Add( testFile );
				}
			}

			return testFiles;
		}

		public static void AddMessageToInfoTxt( IEnumerable<FileInfo> files, string txtMessage, string status, string who, string urlLink )
		{
			if( string.IsNullOrEmpty( txtMessage ) ) return;

			var parsedFiles = ParseTestFiles( files );

			parsedFiles.ForEach( f =>
			{
				TestFileHistoryItem testFileHistoryItem = new TestFileHistoryItem
				{
					Author = who,
					Status = status,
					Date = DateTime.UtcNow,
					Description = txtMessage,
					OriginalTestFile = f,
					UrlLink = urlLink
				};
				CreateTxtTestFile( f, testFileHistoryItem );
			} );
		}
	}
}
