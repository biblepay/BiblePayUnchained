using BBP.ModelNew.Shared;
using BBPAPI;
using BMSCommon;
using BMSCommon.Model;
using Models;
using System.Data;
using System.Data.SqlClient;
using System.Text.RegularExpressions;

namespace BBP.CORE.API.Database
{

    public class VideoProcs
    {
        public static void UpsertVideo(RumbleVideo rv)
        {
            try
            {
                string sql = "Delete from RumbleVideo where embed = @embed;Insert into RumbleVideo (id,added,thumbnail_url, title,description,"
                    + " html , author_name , embed , embed_URL , duration, channelName, publishedAt,provider,genre) values (newid(),getdate(),@turl,@title,@desc,@html,@an,@embed,@embedURL, @duration,@channelName,@publishedAt,@prov,@genre);";
                SqlCommand s = new SqlCommand(sql);
                s.Parameters.AddWithValue("@turl", rv.thumbnail_url);
                s.Parameters.AddWithValue("@title", rv.title);
                s.Parameters.AddWithValue("@desc", rv.description);
                s.Parameters.AddWithValue("@html", rv.html);
                s.Parameters.AddWithValue("@an", rv.author_name);
                s.Parameters.AddWithValue("@embed", rv.embed);
                if (rv.publishedAt == DateTime.MinValue)
                {
                    rv.publishedAt = DateTime.Now;
                }
                s.Parameters.AddWithValue("@publishedAt", rv.publishedAt);
                s.Parameters.AddWithValue("@duration", rv.duration);
                s.Parameters.AddWithValue("@channelName", rv.channelName);
                s.Parameters.AddWithValue("@embedURL", rv.embed_URL);
                s.Parameters.AddWithValue("@prov", rv.provider);
                s.Parameters.AddWithValue("@genre", rv.genre.ToStr());
                SQLDatabase0.ExecuteNonQuery(s, "");
            }catch(Exception ex)
            {
                BMSCommon.Common.Log("NFTProcs::" + ex.Message);

            }
        }


        private static string Clean(string s)
        {
            string cleaned = Regex.Replace(s, @"[^\u0020-\u007E]", string.Empty);
            return cleaned;
        }

        public static List<RumbleVideo> GetVideos(Searcher sea)
        {
            List<RumbleVideo> l = new List<RumbleVideo>();
            string sql = "Select * from RumbleVideo where channelName=@channel and title like '%' + @search + '%' "
                + " order by publishedAt desc;";
            SqlCommand s = new SqlCommand(sql);
            s.Parameters.AddWithValue("@channel", sea.id);
            s.Parameters.AddWithValue("@search", sea.id2);

            DataTable dt = SQLDatabase0.GetDataTable(s);
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                DataRow dr = dt.Rows[i];
                RumbleVideo rv = new RumbleVideo();
                rv.thumbnail_url = dr["thumbnail_url"].ToStr();
                rv.title = dr["title"].ToStr();
                rv.title = Clean(rv.title.Replace("—", "-"));
                rv.description = Clean(dr["description"].ToStr());



                rv.html = dr["html"].ToStr();
                rv.author_name = dr["author_name"].ToStr();
                rv.embed = dr["embed"].ToStr();
                rv.publishedAt = dr["publishedAt"].ToDateTime();
                rv.channelName = dr["channelName"].ToStr();
                rv.duration = dr["duration"].ToStr();
                rv.embed_URL = dr["embed_url"].ToStr();
                rv.provider = dr["provider"].ToStr();
                
                l.Add(rv);
            }
            return l;
        }
    }

   
    public class TicketProcs
    {

        public static void InsertTicket(Ticket2 t)
        {
            string sSQL = "Insert Into Ticket (id,number,description,name,assignedto,disposition,added,deleted,AddedBy) "
                + "values (newid(),@number,@desc,@name,@assignedto,@disp,getdate(),0,@AddedBy);";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@number", t.Number);
            s.Parameters.AddWithValue("@desc", t.Description);
            s.Parameters.AddWithValue("@name", t.Name);
            s.Parameters.AddWithValue("@assignedto", t.AssignedTo);
            s.Parameters.AddWithValue("@disp", t.Disposition);
            s.Parameters.AddWithValue("@AddedBy", t.AddedBy);
            SQLDatabase0.ExecuteNonQuery(s, "");
        }

        public static void InsertNotification(Notification t)
        {
            string sSQL = "Insert Into Notification (id,body,      subject,type,link,userid,UserNickName,UserAvatar,Status,added) "
                + " values                         (newid(),@body,@subject,@type,@link,@userid,@unn,@ua,'OPEN',getdate());";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@id", t.id);
            s.Parameters.AddWithValue("@body", t.Body);
            s.Parameters.AddWithValue("@subject", t.Subject);
            s.Parameters.AddWithValue("@type", t.Type);
            s.Parameters.AddWithValue("@link", t.Link);
            s.Parameters.AddWithValue("@userid", t.UserID);
            s.Parameters.AddWithValue("@unn", t.UserNickName);
            s.Parameters.AddWithValue("@ua", t.UserAvatar);

            SQLDatabase0.ExecuteNonQuery(s, "");
        }


        public static void InsertTicketHistory(TicketHistory2 t)
        {
            string sSQL = "Insert Into TicketHistory (id,ParentID,TicketId,Body,AssignedTo,Disposition,Added,AddedBy) "
                + "values (newid(),@ParentID,@TicketId,@body,@assignedto,@disp,getdate(),@AddedBy); "
                + " UPDATE Ticket set Assignedto=@assignedto,Disposition=@disp,updated=getdate() where id=@parentid;";

            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@ticketid", t.Number);
            s.Parameters.AddWithValue("@ParentID", t.ParentId);
            s.Parameters.AddWithValue("@body", t.Body);
            s.Parameters.AddWithValue("@assignedto", t.AssignedTo);
            s.Parameters.AddWithValue("@disp", t.Disposition);
            s.Parameters.AddWithValue("@AddedBy", t.AddedBy);
            SQLDatabase0.ExecuteNonQuery(s, "");
        }

        public static bool InsertChatItem(ChatItem ci)
        {
            string sSQL = "Insert Into Chat (id, added, userguid, body, nickname, avatar, roomname) values (newid(), getdate(), @userguid, @body, @nickname, @avatar, @rn); ";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@userguid", ci.UserGuid);
            s.Parameters.AddWithValue("@body", ci.Message);
            s.Parameters.AddWithValue("@nickname",ci.NickName);
            s.Parameters.AddWithValue("@avatar", ci.Avatar);
            s.Parameters.AddWithValue("@rn", ci.RoomName);

            SQLDatabase0.ExecuteNonQuery(s, "");
            return true;
        }



        public static Ticket2 GetHighestTicketNum()
        {
            Ticket2 t = new Ticket2();
            string sSQL = "Select isnull(max(number),0)+1 as number from Ticket";
            SqlCommand s = new SqlCommand(sSQL);
            DataTable dt = SQLDatabase0.GetDataTable(sSQL);
            if (dt.Rows.Count > 0)
            {
                DataRow dr = dt.Rows[0];
                t.Number = dr["number"].ToStr();
            }
            if (t.Number.ToInt32() < 1000) t.Number = "1000";
            return t;
        }


        public static List<Ticket2>GetTickets(Searcher sea)
        {
            if (sea.id==String.Empty)
            {
                sea.id = Guid.NewGuid().ToString();
            }
            string sSQL = "Select * from Ticket where isnull(deleted,0)=0 And (AssignedTo=@ASGNTO OR id=@id) and Disposition <> 'Closed' order by number;";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@ASGNTO", sea.AssignedTo);
            s.Parameters.AddWithValue("@id", sea.id);

            DataTable dt = SQLDatabase0.GetDataTable(s);

            List<Ticket2> l = new List<Ticket2>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Ticket2 t = new Ticket2();
                DataRow dr = dt.Rows[i];
                t.Number = dr["number"].ToStr();
                t.Description = dr["description"].ToStr();
                t.Name = dr["name"].ToStr();
                t.AssignedTo = dr["AssignedTo"].ToStr();
                t.id = dr["id"].ToStr();
                t.Disposition = dr["disposition"].ToStr();
                t.AddedBy = dr["AddedBy"].ToStr();
                l.Add(t);
            }
            return l;
        }



        public static List<Notification> GetNotifications(Searcher sea)
        {
            string sSQL = "Select * from Notification where userid=@id AND status='OPEN' order by added desc;";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@id", sea.id);
            DataTable dt = SQLDatabase0.GetDataTable(s);

            List<Notification> l = new List<Notification>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Notification n = new Notification();
                
                DataRow dr = dt.Rows[i];
                n.id = dr["id"].ToStr();
                n.Added = dr["Added"].ToDateTime();
                n.Body = dr["Body"].ToStr();
                n.Subject = dr["Subject"].ToStr();
                n.Type = dr["Type"].ToStr();
                n.Link = dr["Link"].ToStr();
                n.UserID = dr["UserId"].ToStr();
                n.UserNickName = dr["UserNickName"].ToStr();
                n.UserAvatar = dr["UserAvatar"].ToStr();
                n.Status = dr["Status"].ToStr();

                l.Add(n);
            }
            return l;
        }



        public static List<ChatItem> GetChats(Searcher sea)
        {
            if (sea.id == String.Empty)
            {
                sea.id = Guid.NewGuid().ToString();
            }
            string sSQL = "Select * from Chat where RoomName = @rn Order by Added;";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@rn", sea.RoomName);
            DataTable dt = SQLDatabase0.GetDataTable(s);
            List<ChatItem> l = new List<ChatItem>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                ChatItem ci = new ChatItem();

                DataRow dr = dt.Rows[i];
                
                ci.Added = dr["added"].ToDateTime();
                ci.UserGuid = dr["UserGuid"].ToStr();
                ci.RoomName = dr["RoomName"].ToStr();
                ci.Message = dr["Body"].ToStr();
                ci.NickName = dr["NickName"].ToStr();
                ci.Avatar = dr["Avatar"].ToStr();
                l.Add(ci);
            }
            return l;
        }

        public static List<Prayer> GetPrayers(Searcher sea)
        {
            
            SqlCommand s = new SqlCommand();
            s.CommandText = "dbo.GetPrayers";
            s.Parameters.AddWithValue("@userid", sea.UserID);
            s.CommandType = CommandType.StoredProcedure;

            DataTable dt = SQLDatabase0.GetDataTable(s);
            List<Prayer> l = new List<Prayer>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                Prayer p = new Prayer();
                DataRow dr = dt.Rows[i];
                p.id = dr["id"].ToStr();
                p.Added = dr["Added"].ToDateTime();
                p.Subject = dr["Subject"].ToStr();
                p.Body = dr["Body"].ToStr();
                p.UserId = dr["UserId"].ToStr();
                p.NickName = dr["NickName"].ToStr();
                p.BioURL = dr["BioURL"].ToStr();
                p.MyLikeCount = dr["MyLikeCount"].ToInt32();
                p.MyPrayedCount = dr["MyPrayedCount"].ToInt32();

                p.LikeCount = dr["LikeCount"].ToInt32();
                p.DislikeCount = dr["DislikeCount"].ToInt32();
                p.PrayedCount = dr["PrayedCount"].ToInt32();
                l.Add(p);
            }
            return l;
        }

        public static bool AddPrayer(Prayer p)
        {
            String sql = "Insert into Prayer (id,added,subject,body,userid,nickname,biourl) values"
                +" (newid(),getdate(),@subj,@body,@userid,@nn,@biourl);";
            SqlCommand s = new SqlCommand(sql);
            s.Parameters.AddWithValue("@subj", p.Subject);
            s.Parameters.AddWithValue("@body", p.Body);
            s.Parameters.AddWithValue("@userid", p.UserId);
            s.Parameters.AddWithValue("@nn", p.NickName);
            s.Parameters.AddWithValue("@biourl", p.BioURL);
            bool fOK = SQLDatabase0.ExecuteNonQuery(s, "");
            return fOK;
        }

        public static bool UpsertLike(Like l)
        {
            String sql = "Delete from Likes where ParentId=@parentid and UserId=@userid and datatype=@dt;"
                + " Insert into Likes (id,added,userid,parentid,likecount,dislikecount,datatype) "
                + " values (newid(),getdate(),@userid,@parentid,@lc,@dc,@dt);";
            SqlCommand s = new SqlCommand(sql);
            s.Parameters.AddWithValue("@userid", l.userid);
            s.Parameters.AddWithValue("@parentid", l.parentid);
            s.Parameters.AddWithValue("@lc", l.LikeCount);
            s.Parameters.AddWithValue("@dc", l.DislikeCount);
            s.Parameters.AddWithValue("@dt", l.DataType);

            bool fOK = SQLDatabase0.ExecuteNonQuery(s, "");
            return fOK;
        }



        public static List<TicketHistory2> GetTicketHistory(Searcher sea)
        {
            if (sea.id == String.Empty)
            {
                sea.id = Guid.NewGuid().ToString();
            }
            string sSQL = "Select * from TicketHistory where Parentid = @id;";
            SqlCommand s = new SqlCommand(sSQL);
            s.Parameters.AddWithValue("@id", sea.id);
            DataTable dt = SQLDatabase0.GetDataTable(s);

            List<TicketHistory2> l = new List<TicketHistory2>();
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                TicketHistory2 t = new TicketHistory2();
                DataRow dr = dt.Rows[i];
                t.Number = dr["TicketId"].ToStr();
                t.Body = dr["body"].ToStr();
                t.AssignedTo = dr["AssignedTo"].ToStr();
                t.ParentId = dr["id"].ToStr();
                t.AddedBy = dr["AddedBy"].ToStr();
                t.Added = dr["Added"].ToDateTime();
                t.Disposition = dr["Disposition"].ToStr();

                l.Add(t);
            }
            return l;
        }


    }
}
