using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading.Tasks;
using static BMSCommon.Encryption;

namespace BMSCommon.Model
{
	public class Permission
	{
		public int Administrator { get; set; }
		public int PowerUser { get; set; }
		public int Representative { get; set; }
		public string ERC20Signature { get; set; } = String.Empty;
        public string SessionID { get; set; } = String.Empty;
		// Memory Only (derived)
		public string BBPPrivKey { get; set; } = String.Empty;
		public bool TestNet { get; set; } = false;

        public Permission()
		{
			Administrator = 0;
			PowerUser = 0;
			Representative = 0;
			
		}
	}

	public class Presence
	{
		public string UserId { get; set; }
		public string Status { get; set; }
		public DateTime LastSeen { get; set; }
	}

	public class BearerToken
	{
		public string SessionID { get; set; } = String.Empty;
		public string PasswordHash { get; set; }
		
		public string PrivateKey { get; set; }
		public string EmailAddress { get; set; }
		public string NickName { get; set; }
		public string PublicKey { get; set; }
		public string HexGuid { get; set; }

		public BearerToken()
		{
			PasswordHash = String.Empty;
			PrivateKey = String.Empty;
			EmailAddress = String.Empty;
			HexGuid = String.Empty;
			NickName = String.Empty;
		}
	}


	public class User
	{
		public Permission Permissions { get; set; }
		public string ERC20Address { get; set; }
		public string Email2 { get; set; }

		[PrimaryKey]
		public string id { get; set; }
		public string MFA { get; set; }
		public DateTime Added { get; set; }
		public DateTime Updated { get; set; }
		public string NickName { get; set; }
		public string BioURL { get; set; }
		public string BBPAddress { get; set; }
		public bool LoggedIn = false;

		public DateTime LastSeen { get; set; }
		public string PasswordHash { get; set; }

		public int EmailAddressVerified { get; set; }
		

		
		public User()
		{
			id = String.Empty;
			Email2 = String.Empty;
			NickName = String.Empty;
			ERC20Address = String.Empty;
			Permissions = new Permission();
		}

	}
}


