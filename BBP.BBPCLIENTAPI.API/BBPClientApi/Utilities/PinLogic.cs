using BMSCommon.Model;
using BMSCommon;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static BMSCommon.Encryption;
using BBPAPI.Interface;

namespace BBPAPI.Utilities
{
	public static class PinLogic
	{
        

		public static async Task<Pin> StoreFileWithPrivKeyAsync(User u, string sFilePath, string sStorjPath, string sBBPPrivKey)
		{
			
			Pin p = new Pin();
			try
			{
				BMSCommon.Model.DACResult r = new DACResult();

				if (!System.IO.File.Exists(sFilePath))
				{
					r.Error = "File does not exist.";
					return p;
				}
				string sHash = Common.GetShaOfFile(sFilePath);
				string sURL = String.Empty;
				UploadFileObject ufo = new UploadFileObject();
				ufo.SourceFilePath = sFilePath;
				ufo.StorjDestinationPath = sStorjPath;
				ufo.OverriddenBBPPrivateKey = sBBPPrivKey;
				ufo.User = u;
				UploadFileResult ufoOut = await BBPAPI.Interface.PinLogic.UploadFile(ufo);
				sURL = ufoOut.URL;

                if (sURL == String.Empty)
				{
					r.Error = "Unable to store file";
					return p;
				}
                p.FileHash = sHash;
				System.IO.FileInfo fi = new System.IO.FileInfo(sFilePath);
				p.BBPAddress = await Repository.GetPublicKeyFromPrivateKeyAsync(false, sBBPPrivKey);
				p.Size = fi.Length;
                p.UserID = u.id;
				p.Path = sStorjPath;
				p.URL = sURL;
				r.Response = p.URL;
                bool f1 = await Interface.PinLogic.DbSavePin(p);
                if (!f1)
				{
					r.Error = "Unable to save pin.";
				}
			}
			catch(Exception ex)
			{
				
				Common.Log("Error while saving pin " + ex.Message);
			}
			return p;
		}

	}
}
