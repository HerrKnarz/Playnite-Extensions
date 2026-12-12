using KNARZhelper.MetadataCommon.Enum;
using System.Collections.Generic;
using System.Drawing;

namespace MetadataUtilities.Models
{
    public class ImageInfo
    {
        public ImageInfo(string fileName)
        {
            FileName = fileName;
            Exists = FileName != null && FileName.Length > 0;
        }

        public bool Exists { get; set; }
        public string Extension { get; set; } = string.Empty;
        public string FileName { get; set; } = string.Empty;
        public int FileSize { get; set; } = 0;
        public Size ImageSize { get; set; } = Size.Empty;
    }

    public class ImageInfoCache : Dictionary<FieldType, ImageInfo>
    {
        //TODO: Once actions can change files, we need to check the filename here and re add an image if it has changed. Maybe even check file date instead.
    }
}
