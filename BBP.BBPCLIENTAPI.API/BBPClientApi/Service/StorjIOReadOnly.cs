using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using uplink.NET.Models;
using uplink.NET.Services;
using static BMSCommon.Common;

namespace BBPAPI
{
    public static class StorjIOReadOnly
    {
        public static async Task<ObjectList> StorjGetObjects(string sBucket, string sPrefix, bool fRecursive)
        {
            SetStorjTempPath();

            Access access = UplinkAccess();
            var bucketService = new BucketService(access);
            ListObjectsOptions listOptions = new ListObjectsOptions();
            listOptions.Prefix = sPrefix;
            listOptions.System = true;
            listOptions.Custom = true;
            listOptions.Recursive = fRecursive;
            Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
            var objectService = new ObjectService(access);
            ObjectList objects = await objectService.ListObjectsAsync(thebucket, listOptions);
            return objects;
        }

        private static Access UplinkAccess()
        {
            string sNewROKey = BMSCommon.Common.GetConfigKeyValue("storjreadonly");
            var access = new Access(sNewROKey);
            return access;
        }

        private static Access UplinkAccess(string sKey)
        {
            var access = new Access(sKey);
            return access;
        }


        private static ObjectService _objsvc = null;
		private static BucketService _bucketsvc = null;
		private static Bucket _bucket = null;
		private static async Task<ObjectService> GetObjectService()
		{
			Access access = UplinkAccess();
			_bucketsvc = new BucketService(access);
			_bucket = await _bucketsvc.GetBucketAsync("bbp0");
			_objsvc = new ObjectService(access);
			return _objsvc;
		}

		private static void SetStorjTempPath()
		{
			string sTempDir = IsWindows() ? System.IO.Path.GetTempPath() : "~/biblepay/temp";
			uplink.NET.Models.Access.SetTempDirectory(System.IO.Path.GetTempPath());
		}

		public static async Task<string> StorjDownloadString(User u, string sSource0)
		{
			try
			{
				SetStorjTempPath();
				Access access = UplinkAccess();
				var bucketService = new BucketService(access);
				Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
				var objectService = new ObjectService(access);
				var dlop = await objectService.DownloadObjectAsync(thebucket, sSource0, new DownloadOptions(), false);
				await dlop.StartDownloadAsync();
				string sData = System.Text.Encoding.Default.GetString(dlop.DownloadedBytes);
				return sData;
			}
			catch (Exception ex)
			{
				Common.Log("unable to storjdownloadstring::" + ex.Message);
				return String.Empty;
			}
		}


		public static async Task<Stream> StorjDownloadStream(string sSource1)
		{

			try
			{
				ObjectService objectService = await GetObjectService();
				if (sSource1.StartsWith("/") && !sSource1.StartsWith("/video"))
				{
					sSource1 = sSource1.Substring(1, sSource1.Length - 1);
				}
				sSource1 = sSource1.Replace("//", "/");
				var myObject = await objectService.GetObjectAsync(_bucket, sSource1);
				int nSL = Math.Min((int)myObject.SystemMetadata.ContentLength, 128000);
				nSL = (int)myObject.SystemMetadata.ContentLength;
                return null;
			}
			catch (Exception ex)
			{
                #pragma warning disable
                if (ex.Message.Contains("object not found"))
				{
					throw (ex);
				}
				BMSCommon.Common.Log("ERROR IN STREAM::" + ex.Message);
				throw (ex);
			}
		}


		public static string UplinkROCreate()
        {
            Access access = UplinkAccess();
            var permission = new uplink.NET.Models.Permission();
            permission.AllowDownload = true;
            permission.AllowList = true;
            permission.NotAfter = Convert.ToDateTime("1-1-2050");
            permission.NotBefore = Convert.ToDateTime("11-1-2022");
            var prefixes = new List<SharePrefix>();
            prefixes.Add(new SharePrefix { Bucket = "bbp0", Prefix = "/" });
            var restrictedAccess = access.Share(permission, prefixes);
            string serializedAccess = restrictedAccess.Serialize();
            return serializedAccess.ToString();
        }
		private static int OctetLength(string sData, string sDelimiter, int nOctetNumber)
		{
			string[] vData = sData.Split(sDelimiter);
			if (vData.Length < nOctetNumber)
				return 0;
			return vData[nOctetNumber].Length;
		}


		private static string AddMyPrefix(string sSource)
		{
			if (sSource.Contains("/video/"))
			{
				return sSource;
			}

			if (sSource.StartsWith("/"))
			{
				sSource = sSource.Substring(1, sSource.Length - 1);
			}
			int nOctLen = OctetLength(sSource, "/", 0);

			if (sSource.Contains("upload/tickets"))
			{
				return sSource;
			}
			if (nOctLen != 34)
			{
				sSource = "BB2BwSbDCqCqNsfc7FgWFJn4sRgnUt4tsM/" + sSource;
			}
			sSource = sSource.Replace("//", "/");

			return sSource;

		}


        //Called by bbpingress + attachment controller
        public static async Task<string> StorjUpload2(string sAccessKey, string sSource, string sDest)
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    SetStorjTempPath();

                    //string sDest = AddPrefixToDestination(null, sPreDest, sOverridenKey);
                    Access access = UplinkAccess(sAccessKey);
                    var bucketService = new BucketService(access);
                    Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
                    byte[] bytesToUpload = System.IO.File.ReadAllBytes(sSource);
                    var objectService = new ObjectService(access);
                    var uploadOperation = await objectService.UploadObjectAsync(thebucket, sDest, new UploadOptions(), bytesToUpload, false);
                    await uploadOperation.StartUploadAsync();
                    return sDest;
                }
                catch (Exception ex)
                {
                    Log("UplinkUL::" + ex.Message);
                }
            }
            return String.Empty;
        }


        public static async Task StorjUploadAsync2(string sAccessKey, string sSource, string sDest)
        {
                try
                {
                    SetStorjTempPath();
                    Access access = UplinkAccess(sAccessKey);
                    var bucketService = new BucketService(access);
                    Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
                    byte[] bytesToUpload = System.IO.File.ReadAllBytes(sSource);
                    var objectService = new ObjectService(access);
                    var uploadOperation = await objectService.UploadObjectAsync(thebucket, sDest, new UploadOptions(), bytesToUpload, false);
                    await uploadOperation.StartUploadAsync();
                }
                catch (Exception ex)
                {
                    Log("UplinkUL::" + ex.Message);
                }
        }


        public static async Task StorjDelete(string sAccessKey, string sSource)
        {
            try
            {
                Access access = UplinkAccess(sAccessKey);
                var bucketService = new BucketService(access);
                Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
                var objectService = new ObjectService(access);
                await objectService.DeleteObjectAsync(thebucket, sSource);
            }
            catch (Exception ex)
            {
                BMSCommon.Common.Log("StorjDelete " + sSource + ": " + ex.Message);
            }
        }


        public static async Task<bool> StorjDownloadLg(string sPreSource, string sDest)
        {
            uplink.NET.Models.Access.SetTempDirectory(System.IO.Path.GetTempPath());
            try
            {
                Access access = UplinkAccess();
                var bucketService = new BucketService(access);
                Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
                var objectService = new ObjectService(access);
				string sSource = AddMyPrefix(sPreSource);
                var dlop = await objectService.DownloadObjectAsync(thebucket, sSource, new DownloadOptions(), false);
                await dlop.StartDownloadAsync();
                System.IO.File.WriteAllBytes(sDest, dlop.DownloadedBytes);
                return dlop.Completed;
            }
            catch (Exception ex)
            {
                Log("Failed to download storjio file " + sPreSource + "::" + ex.Message);
                return false;
            }
        }


        public static async Task StorjDownloadLgNoPrefixAsync(string sSource, string sDest)
        {
            uplink.NET.Models.Access.SetTempDirectory(System.IO.Path.GetTempPath());
           
                Access access = UplinkAccess();
                var bucketService = new BucketService(access);
                Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
                var objectService = new ObjectService(access);

            DirectoryInfo di = new DirectoryInfo(sDest);
            if (!System.IO.Directory.Exists(di.Parent.FullName))
            {
                System.IO.Directory.CreateDirectory(di.Parent.FullName);
            }


            var dlop = await objectService.DownloadObjectAsync(thebucket, sSource, new DownloadOptions(), false);


                await dlop.StartDownloadAsync();
                System.IO.File.WriteAllBytes(sDest, dlop.DownloadedBytes);
                
        }
        public static async Task<bool> StorjDownloadLgNoPrefix(string sSource, string sDest)
        {
            uplink.NET.Models.Access.SetTempDirectory(System.IO.Path.GetTempPath());
            try
            {
                Access access = UplinkAccess();
                var bucketService = new BucketService(access);
                Bucket thebucket = await bucketService.GetBucketAsync("bbp0");
                var objectService = new ObjectService(access);
                var dlop = await objectService.DownloadObjectAsync(thebucket, sSource, new DownloadOptions(), false);
                await dlop.StartDownloadAsync();
                DirectoryInfo di = new DirectoryInfo(sDest);
                if (!System.IO.Directory.Exists(di.Parent.FullName))
                {
                    System.IO.Directory.CreateDirectory(di.Parent.FullName);
                }
                System.IO.File.WriteAllBytes(sDest, dlop.DownloadedBytes);
                return dlop.Completed;
            }
            catch (Exception ex)
            {
                Log("Failed to download storjio file " + sSource + "::" + ex.Message);
                return false;
            }
        }


    }
}

