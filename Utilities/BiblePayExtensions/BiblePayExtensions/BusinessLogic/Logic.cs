using BMSCommon;
using BMSCommon.Model;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BiblePayExtensions.BusinessLogic
{
	internal class Logic
	{

		public static string GetModulePath(string sModuleName)
		{

			string sHomeDir = BMSCommon.Common.GetHomePath();

			string sModulePath = Path.Combine(sHomeDir, "Extensions", sModuleName);
			if (!System.IO.Directory.Exists(sModulePath))
			{
				System.IO.Directory.CreateDirectory(sModulePath);
			}
			return sModulePath;
		}

		public static bool MatchesLocalDrive(ExtensionObject eo)
		{
			string sLocalShaPath = Path.Combine(GetModulePath(eo.Name), eo.Name + ".zip");
			string sSha = Common.GetShaOfFile(sLocalShaPath);

			return sSha == eo.Hash;
		}


	}
}
