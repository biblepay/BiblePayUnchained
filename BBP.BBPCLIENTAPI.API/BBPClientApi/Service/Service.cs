using BBPAPI.Model;
using System;
using System.Collections.Generic;
using System.Text;
//using Org.BouncyCastle.Crypto.Tls;
using System.Threading.Tasks;
using BMSCommon;
using BMSCommon.Model;
using Npgsql;

namespace BBPAPI
{

	public static class ServiceInit
    {

        /*
        public static User GetUserFromBBPCore()
        {
            // This is the area that Registers the User with Unchained
            // It will also whitelist the users Home IP address with the sancs

            var sPath = BMSCommon.Common.GetBiblePayConfigFile("unchained.conf");
            Common.Log("v1.2::Looking for BBP Config in " + sPath);
            if (!System.IO.File.Exists(sPath))
            {
                return null;
            }
            User myUser = new User();
            myUser.BBPPrivKeyMainNet = Common.GetConfigKeyValue("unchained_mainnet_privkey", sPath);
            myUser.BBPPrivKeyTestNet = Common.GetConfigKeyValue("unchained_testnet_privkey", sPath);
			myUser.BBPAddress = BBPAPI.Interface.Repository.GetPublicKeyFromPrivateKey(false, myUser.BBPPrivKeyMainNet);

            if (myUser.BBPPrivKeyMainNet != String.Empty)
            {
                // this is a desktop user
                myUser.DesktopUser = true;
				// If db user is null:
				User uRow = BBPAPI.Model.UserFunctions.GetCachedUser(false, myUser.BBPAddress);
				if (uRow == null)
				{
         			myUser.NickName = myUser.BBPAddress;
					bool fSaved = BBPAPI.Interface.Repository.PersistUser(myUser);
				}
                else
                {
                    myUser = uRow;
                    myUser.DesktopUser = true;
					myUser.BBPPrivKeyMainNet = Common.GetConfigKeyValue("unchained_mainnet_privkey", sPath);
					myUser.BBPPrivKeyTestNet = Common.GetConfigKeyValue("unchained_testnet_privkey", sPath);
                    myUser.LoggedIn = true;
				}
			}
            return myUser;
        }
        */

    }
}
