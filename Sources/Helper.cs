using System;

namespace SherlockHolmes
{
    public static class Helper
	{
		public static string ShortName()
		{
			string username = "allplan";
			switch( Environment.UserName )
			{
				case "pfoltyn":
					return username = "PFO";
				case "lmichalcik":
					return username = "LMI";
				case "fsvoboda":
					return username = "FSV";
				case "psevcik":
					return username = "PSE";
				case "jparik":
					return username = "JPA";
				case "allplan":
					return username = "allplan";
			}
			return username;
		}
	}
}
