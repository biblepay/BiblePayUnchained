using BBPAPI;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using static BMSCommon.Common;

namespace BMSCommon.Model
{
    public class Video
    {
        public DateTime Added { get; set; }
        public int Time { get; set; }
        public int Version { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Category { get; set; }
        public string Cover { get; set; }
        public string BBPAddress { get; set; }
        public string Source { get; set; }
        public double Duration { get; set; }
        public string id { get; set; }
        
    }

    public class ExtensionObject
    {
        [PrimaryKey]
        public string id { get; set; }
        public DateTime Added { get; set; }
        public string ZipBytes { get; set; }
        public string Name { get; set; }
        public string password { get; set; }
        public string Pin { get; set; }
        public double Version { get; set; }
        public string Hash { get; set; }
        public string URL { get; set; }

        public ExtensionObject()
        {
            Pin  = string.Empty;
            Version = 0;
            password = String.Empty;
            URL = String.Empty;
            ZipBytes = String.Empty;
            Name = String.Empty;
            Version = 0;
            Hash = String.Empty;
            

        }

    }

    public class RDPConnection
	{
        [PrimaryKey]
        public string id { get; set; }
        public string Code { get; set; }
        public DateTime Added { get; set; }
        public string OwnerAddress { get; set; }
        public string Address { get; set; }
        public string Direction { get; set; }
        public string Key { get; set; }
        public string Nickname { get; set; }
        public string Pin { get; set; }

        public string Status { get; set; }

		public RDPConnection()
		{
			Key = String.Empty;
			Direction = String.Empty;
            Status = String.Empty;
		}

	}


}
