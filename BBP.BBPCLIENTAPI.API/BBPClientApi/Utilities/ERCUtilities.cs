//using Amazon.S3.Model;
using BBPAPI.Model;
using BMSCommon;
using BMSCommon.Model;
using Google.Authenticator;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Threading.Tasks;
using static BMSCommon.Encryption;

namespace BBPAPI
{

	internal static class SecureString
	{

		internal static List<string> listRPCErrors = new List<string>();

		internal static void LogRPCError(string sError)
		{
			if (listRPCErrors.Contains(sError))
				return;

			listRPCErrors.Add(sError);
			if (listRPCErrors.Count > 50)
			{
				listRPCErrors.RemoveAt(0);
			}
		}


	}




	public static class ERCUtilities
    {

		public async static Task<string> HitEndpointWithHeaders(string sEndpoint, List<string> headerKeys, List<string> headerValues)
		{
			try
			{

				using (var httpClient = new System.Net.Http.HttpClient())
				{
					using (var request = new HttpRequestMessage(new HttpMethod("POST"), sEndpoint))
					{
						httpClient.Timeout = new System.TimeSpan(0, 60, 00);
						httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
						for (int i = 0; i < headerKeys.Count; i++)
						{
							httpClient.DefaultRequestHeaders.TryAddWithoutValidation(headerKeys[i], headerValues[i]);
						}
						var multipartContent = new MultipartFormDataContent("Upload----" + DateTime.Now.ToString(System.Globalization.CultureInfo.InvariantCulture));
						//multipartContentrade.Add(bytesContent, "file", System.IO.Path.GetFileName(sFilePath));
						request.Content = multipartContent;
						//ServicePointManager.ServerCertificateValidationCallback += (o, c, ch, er) => true;
						var oInitialResponse = await httpClient.PostAsync(sEndpoint, multipartContent);
						string sJsonResponse = await oInitialResponse.Content.ReadAsStringAsync();
						return sJsonResponse;
					}
				}
			}
			catch (Exception)
			{
				return "399";
			}
		}


		// SendVerificationEmail / SendPasswordResetEmail were removed (2026-11-17): they built guessable links and
		// temporary passwords (hex of the user id) and sent them through the removed core/SendEmail relay.
		// Use Repository.SendVerificationEmail() and Repository.RequestPasswordReset(email); the API sends those emails.


        public static bool ValidateMFA(User u, string sCode)
        {
            TwoFactorAuthenticator twoFactor = new TwoFactorAuthenticator();
            string sEnc = String.Empty;
          bool isValid = twoFactor.ValidateTwoFactorPIN(sEnc, sCode);
            return isValid;
        }



    }
}
