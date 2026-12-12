namespace BBP.ModelNew.Shared
{

    public class Notification
    {
        public string id { get; set; } = String.Empty;
        public string Body { get; set; } = String.Empty;
        public string UserID { get; set; } = String.Empty;
        public DateTime Added { get; set; } = DateTime.MinValue;
        public string Subject { get; set; } = String.Empty;
        public string Link { get; set; } = String.Empty;
        public string Type { get; set; } = String.Empty;
        public string UserNickName { get; set;  } = String.Empty;
        public string UserAvatar { get; set;  } = String.Empty;
        public string Status { get; set; } = String.Empty;
    }


    public class Ticket2
    {
        public string id { get; set; } = string.Empty;
        public string Number { get; set; } = "0";
        public string Description { get; set;  }     = string.Empty;
        public string AssignedTo { get; set; } = string.Empty;
        public string Disposition { get; set;  }     = string.Empty;
        public string Name { get; set; } = String.Empty;
     
        public string AddedBy { get; set;  }     = String.Empty;
    }

    public class TicketHistory2
    {
        public string Number { get; set; } = "0";
        public string Body { get; set; } = string.Empty;
        public string AssignedTo { get; set; } = string.Empty;
        public string Disposition { get; set; } = string.Empty;
        public string AddedBy { get; set; } = String.Empty;
        public string ParentId { get; set; } = String.Empty;
        public DateTime Added { get; set; } = DateTime.MinValue;
    }

    public class GovernanceInfo
    {
        public int lastsuperblock { get; set; } = 0;
        public int nextsuperblock { get; set; } = 0;
        public int height { get; set; } = 0;
        public double governancebudget { get; set; } = 0;
        public DateTime NextSuperblockTime { get; set; } = DateTime.MinValue;

    }

    public class GObject
    {
        public int CreationTime { get; set; } = 0;
        public string DataString { get; set; } = String.Empty;
        public int YesCount { get; set; } = 0;
        public int NoCount { get; set; } = 0;
        public string Hash { get; set; } = String.Empty;
        public int ObjectType { get; set; } = 0;
        public int AbstainCount { get; set; } = 0;
        public DateTime CreationDate { get; set; } = DateTime.MinValue;

    }

    public class ChatItem
    {
        public string UserGuid { get; set; } = String.Empty;
        public string Message { get; set; } = String.Empty;
        public DateTime Added { get; set; } = DateTime.MinValue;
        public string NickName { get; set; } = String.Empty;
        public string Avatar { get; set; } = String.Empty;
        public string RoomName { get; set; } = String.Empty;
    }

}
