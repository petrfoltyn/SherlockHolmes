namespace SherlockHolmes.Sources
{
    public enum VisibilitySettingsByFileExtension
    {
        NONE = 0,
        TCL = 1,
        XML = 2,
        LST = 4,
        CSV = 8,

        ALL = TCL | XML | LST | CSV,
    }

    public class ExtensionFlag
    {
        public static VisibilitySettingsByFileExtension Flag( string extension )
        {
            switch( extension.ToLower() )
            {
                case ".tcl":
                    return VisibilitySettingsByFileExtension.TCL;
                case ".xml":
                    return VisibilitySettingsByFileExtension.XML;
                case ".lst":
                    return VisibilitySettingsByFileExtension.LST;
                case ".csv":
                    return VisibilitySettingsByFileExtension.CSV;
            }

            return VisibilitySettingsByFileExtension.NONE;
        }
    }
}
