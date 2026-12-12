using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BBPDrive.Internal
{
    public class FileItem
    {
        public DateTime Modified { get; set; } = DateTime.MinValue;
        public long Size { get; set; } = 0;
        public string Sha256Hash { get; set; } = String.Empty;
        public string FullName { get; set; } = String.Empty;
    }

    

    public class LocalFiles
    {
        public List<FileItem> Files { get; set; } = new List<FileItem>();
        public FileItem? GetFileItem(string sFullPath)
        {
            for (int i = 0; i < Files.Count; i++)
            {
                if (Files[i].FullName == sFullPath)
                {
                    return Files[i];
                }
            }
            return null;
        }

    }




}
