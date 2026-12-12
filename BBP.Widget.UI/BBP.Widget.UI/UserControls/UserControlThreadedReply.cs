using BBP.ModelNew.Shared;
using BBP.WIDGET.UI.Models;
using BBP.WIDGET.UI.Resources;
using BBPModelShared;
using BBPModelShared.Analysis;
using BMSCommon;
using FFMpegCore.Builders.MetaData;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Threading.Tasks;
using Wisej.Core;
using Wisej.Web;

namespace BBP.WIDGET.UI
{


    public partial class UserControlThreadedReply : Wisej.Web.UserControl
    {
        public event EventHandler MetaMaskConnected;

        protected virtual void OnConnected(EventArgs e)
        {
            if (this.MetaMaskConnected != null)
                MetaMaskConnected(this, e);
        }

        public UserControlThreadedReply()
        {
            InitializeComponent();
        }

        private Topic _topic = null;
        public void DisplayContent(Topic c, int width, int height)
        {
            _topic = c;
            this.Height = height;
            this.Width = width;
            this.htmlPanel1.Height = height;
            this.htmlPanel1.Width = width;

            // First - ability to add a comment.
            int Y = 0;
            // then the threaded replies.
            string s1 = "style='border-bottom: 1px solid black;text-align:left;'";
            string sTable = "<table border=0 width=100%><tr><th colspan=3 " + s1 + ">&nbsp;&nbsp;&nbsp;User<th " + s1+ ">Added"
                +"<th " + s1 + ">Disposition<th width=50% " + s1 + ">Body</tr>";

            foreach(ThreadedReply tr in _topic.Replies)
            {
                string sRow = "<tr>   <td>&nbsp;<td>" + Internal.HtmlSafe.Enc(tr.UserNickName) + " <td><img src='"
                    + Internal.HtmlSafe.Enc(tr.UserAvatar) + "' width=80 height=80>  <td>"
                    + tr.Added.ToShortDateString() + "<td>" + Internal.HtmlSafe.Enc(tr.Subject)
                    + "<td width=50%>" + Internal.HtmlSafe.Rich(tr.Body) + "</tr>";

                sTable += sRow;
            }
            sTable += "</table>";
            htmlPanel1.Html = sTable;

            htmlPanel1.Call("scrollToY", int.MaxValue);
        }

        [Description("Sets the id of the parent")]
        public string parentid
        {
            get { return this._parentid; }
            set
            {
                if (this._parentid != value)
                {
                    this._parentid = value;
                }
            }
        }
        private string _parentid = String.Empty;


        [Description("Sets the id of the User")]
        public string UserID
        {
            get { return this._userid; }
            set
            {
                this._userid = value;
            }
        }
        private string _userid = String.Empty;




    }
    


}
