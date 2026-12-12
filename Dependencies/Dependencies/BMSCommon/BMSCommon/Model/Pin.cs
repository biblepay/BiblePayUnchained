using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BMSCommon.Encryption;

namespace BMSCommon.Model
{
	public class Pin
	{
		// Todo: this can be our CDN:  bbp.click/filename -> reversehash -> object
		[PrimaryKey]
		public string ID { get; set; }
		public DateTime Added { get; set; }
		public string UserID { get; set; }
		public string URL { get; set; }

		public string Path { get; set; }
		public long Size { get; set; }
		public string FileHash { get; set; }
		public string BBPAddress { get; set; }
		public string GetID()
		{
			return GetSha256HashI(Path);
		}



	}


}
