using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using static BBPAPI.Interface.Core;
using static BMSCommon.Encryption;
using static BBPAPI.Interface.CoreGlobals;

namespace BBPAPI.Interface
{
    public static class PinLogic
	{
		public static async Task<UploadFileResult> UploadFile(UploadFileObject u)
		{
			User u0 = u.User;
			string sAPIKey = u.OverriddenBBPPrivateKey;
			UnchainedReply ur = await Core.UploadFileToSanc(GetBaseURL(),
				sAPIKey, u.SourceFilePath, u.StorjDestinationPath);
			UploadFileResult ur1 = new UploadFileResult();
			ur1.URL = ur.URL;
			ur1.Error = ur.Error;
			return ur1;
		}

        public static async Task<UploadFileResult> UploadFileWithKey(UploadFileObject u)
        {
            UnchainedReply ur = await Core.UploadFileToSanc(GetBaseURL(),
                u.OverriddenBBPPrivateKey, u.SourceFilePath, u.StorjDestinationPath);
            UploadFileResult ur1 = new UploadFileResult();
            ur1.URL = ur.URL;
            ur1.Error = ur.Error;
            return ur1;
        }

		public static async Task<BBPKeyPair> StorjAccessRWCreate(BBPKeyPair bpk)
		{
			bpk = await core.ReturnObject<BBPKeyPair>("storjio/GetRWMacaroon", bpk);
			return bpk;
        }
        public static async Task<List<Pin>> GetPinsByHashAsync(HashPath p)
		{
			List<Pin> p1 = await core.ReturnObject<List<Pin>>("pin/GetPinsByHash", p);
			return p1;
		}
		public static async Task<bool> DbSavePin(Pin p)
		{
			bool p1 = await core.ReturnObject<bool>("pin/DbSavePin", p);
			return p1;
		}

		public static async Task<bool> SaveExtension(ExtensionObject e)
		{
			bool f1 = await core.ReturnObject<bool>("Video/SaveExtension1", e);
			return f1;
		}

		public static async Task<ExtensionObject> GetExtension(ExtensionObject e)
		{
			ExtensionObject e1 = await core.ReturnObject<ExtensionObject>("Video/GetExtension", e);
			return e1;
		}

		public static async Task<List<ExtensionObject>> GetExtensions()
		{
			List<ExtensionObject> l = await core.ReturnObject<List<ExtensionObject>>("Video/GetExtensions", null);
			return l;
		}

		
	}
}

