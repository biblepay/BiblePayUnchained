
using BBP.ModelNew.Shared;
using BBP.OPTIONS.API.Utilities.TastyTrade.TastyTradeModels;
using BBP.WIDGET.UI.BL;
using BBP.WIDGET.UI.Models;
using BMSCommon;
using BMSCommon.Model;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using Wisej.Web;
using static BBPClientAPI.XModel.XSchwab;
using static BMSCommon.Common;

namespace BBP.WIDGET.UI
{
	public partial class WellsList : Form
	{
		public WellsList()
		{
			InitializeComponent();
			Init().GetAwaiter().GetResult();	
		}

        private async Task<string> GetLocalThumbnailImage(string sURL)
        {
            try
            {
                string sNewPath = FreshUpload.GetImageEncodedFileName(sURL);
                string sIEURL = FreshUpload.GetImageEncodedURL(sURL);
                string sNewCacheURL = FreshUpload.GetImageEncodedFileNameCache(sURL);
                FileInfo fi = new FileInfo(sNewCacheURL);
                string sOutURL = "/UploadedFiles/Cache/" + fi.Name;

                if (System.IO.File.Exists(sNewCacheURL))
                {
                    return sOutURL;
                }
                await DownloadImageAsync(sIEURL, sNewPath);

                System.Drawing.Image originalImage = System.Drawing.Image.FromFile(sNewPath);

                Bitmap newImage = new Bitmap(300,300);
                using (Graphics gr = Graphics.FromImage(newImage))
                {
                    gr.SmoothingMode = SmoothingMode.HighQuality;
                    gr.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    gr.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    gr.DrawImage(originalImage, new Rectangle(0, 0, 300,300));
                }

                newImage.Save(sNewCacheURL, System.Drawing.Imaging.ImageFormat.Jpeg);
                return sOutURL;
            }
            catch (Exception ex)
            {
                return sURL;
            }
        }


        static async Task DownloadImageAsync(string url, string filePath)
        {
            if (string.IsNullOrWhiteSpace(url))
                throw new ArgumentException("URL cannot be null or empty.", nameof(url));

            using (HttpClient client = new HttpClient())
            {
                client.Timeout = TimeSpan.FromSeconds(30);
                using (HttpResponseMessage response = await client.GetAsync(url))
                {
                    response.EnsureSuccessStatusCode(); // Throw if not 2xx
                    byte[] imageBytes = await response.Content.ReadAsByteArrayAsync();
                    System.IO.File.WriteAllBytes(filePath, imageBytes);
                }
            }
        }


        private async Task<List<GalleryItem>> MapWellToGI(List<Well> l, List<Pin> lPins)
        {
            List<GalleryItem> gis = new List<GalleryItem>();
            for (int i = 0; i < l.Count; i++)
            {
                Well n = l[i];
                GalleryItem gi = new GalleryItem();
                gi.Title = "Well #" + (i + 1).ToStr();
                gi.Description = "Dug " + n.added.ToDateOnlyStr();
                List<Pin> myPins = lPins.Where(a => a.URL.Contains("well" + (i + 1).ToString() + "_handover")).ToList();
                if (myPins.Count > 0)
                {
                    //string URL = FreshUpload.GetImageEncodedURL(myPins[0].URL);
                    string sURL2 = await GetLocalThumbnailImage(myPins[0].URL);

                    gi.ImageURL = sURL2;
                }
                gi.Tag = n;
                gis.Add(gi);
            }
            return gis;
        }

		private string _type = string.Empty;
        public async Task Init()
        {

            List<Well> l = await BBPAPI.Interface.Repository.GetWellsReport();
            List<Pin> lPin = await BBPAPI.Interface.Repository.GetWellsPinsReport();
            List<GalleryItem> gi = await MapWellToGI(l, lPin);
            await this.userControlImageGallery1.SetGallery(gi);
            Application.Update(this);
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
		{
			await Init();
		}


        private void btnSend_Click(object sender, EventArgs e)
        {
			MessageBox.Show("123");

        }


    }
}
