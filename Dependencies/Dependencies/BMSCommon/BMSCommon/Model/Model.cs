using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace BMSCommon.Model
{
    public class CryptoTransmissionResult
    {
        public string TXID { get; set; }
        public string TxHex { get; set; }
        public string Error { get; set; }
        public CryptoTransmissionResult()
        {
            TXID = String.Empty;
            TxHex = String.Empty;
            Error = String.Empty;
        }
    }



    public class MatchingReply
    {
        public bool Result { get; set; }
        public bool SellNeedsUpdated { get; set; }
        public bool BuyNeedsUpdated { get; set; }
    }



    public class PortfolioBuilderAsset
    {
        public string Symbol { get; set; }
        public string PublicKey { get; set; }
        public string Signature { get; set; }
        public string Message { get; set; }
        public string BBPAddress { get; set; }
        public double CollateralAmount { get; set; }


        public string Field1 { get; set; }
        public string Field2 { get; set; }  
        public PortfolioBuilderAsset()
        {
            Symbol = String.Empty;
            PublicKey = String.Empty;
            Signature = String.Empty;
            Field1 = String.Empty;
            Field2 = String.Empty;
            BBPAddress = String.Empty;
            CollateralAmount = 0;

        }
    }

    public class BinancePrice
    {
        public string symbol { get; set; }
        public string price { get; set; }
        public BinancePrice()
        {
            symbol= String.Empty;   
            price= String.Empty;
        }
    }

    public class GeminiPrice
    {
        //{"bid":"2.55541","ask":"2.55666","last":"2.55629","volume":{"XRP":"683437.293731","USD":"1747063.91959161799","timestamp":1740342182000}}
        public string bid { get; set; }
        public string ask { get; set; }
        public string last { get; set; }
        public GeminiPrice()
        {
            bid = String.Empty;
            ask = String.Empty;
            last = String.Empty;    
        }
    }

    public class HomogenizedPrice
    {
        public string Price { get; set; }
        public double MidPoint { get; set; }
        public string Symbol { get; set; }
        public DateTime Dt { get; set; }

        public HomogenizedPrice()
        {
            Price = String.Empty;
            Symbol= String.Empty;
            Dt = DateTime.Now;
        }
    }

    public class PortfolioBuilderAssessmentReport
    {
        public double BBPQty { get; set; }
        public double ForeignQty { get; set; }
        public double BBPValueUSD { get; set; }
        public double ForeignValueUSD { get; set; }
        public double APRPercentage { get; set; }
        public double RewardBaseUSD { get; set; }
        public double RewardUSD { get; set; }
        public double RewardBBP { get; set; }

    }
    public class PortfolioBuilderUser2
    {
        [PrimaryKey]
        public string BBPAddress { get; set; }
        public DateTime Added { get; set; }
        public int Version { get; set; }

        public string ListAssets { get; set; }

        public PortfolioBuilderUser2() 
        {
            BBPAddress = String.Empty;
            ListAssets = String.Empty;
            Version = 2;
            Added = DateTime.Now;
        }   
        public List<PortfolioBuilderAsset> GetAssets()
        {
            List<PortfolioBuilderAsset> l = Newtonsoft.Json.JsonConvert.DeserializeObject<List<PortfolioBuilderAsset>>(ListAssets);
            return l;
        }
        public void SetAssets(List<PortfolioBuilderAsset> l)
        {
            ListAssets = Newtonsoft.Json.JsonConvert.SerializeObject(l);
        }
    }

    public class MyGlobal
    {
        public static int RdpKeySuffixLength = 5;

    }
    public class RDPAccountPack
    {
        public RDPAccount SOURCE { get; set; }
        public RDPAccount DEST { get; set; }

        public RDPAccountPack() { }
    }

    public class RDPAccount
    {

        [PrimaryKey]
        public string id { get; set; }
        public string PublicKey { get; set; }
        public DateTime Added { get; set; }
        public string SearchBBPAddress { get; set; }
        public string Password { get; set; }
        public string ClientKey { get; set; }
        public string ServerKey { get; set; }
        public string ZitiID { get; set; }
		public string ZitiServerID { get; set; }

		public string UserPolicyID { get; set; }
		public string jwtFile { get; set; }
		public string JsonFile { get; set; }

        public RDPAccount()
        {
            PublicKey = String.Empty;
            Password = String.Empty;
            id = String.Empty;
            ClientKey = String.Empty;
            ServerKey = String.Empty;
            ZitiID = String.Empty;
            ZitiServerID = String.Empty;
            UserPolicyID = String.Empty;
            JsonFile = String.Empty;
            jwtFile = String.Empty;
        }


        public string GetJwtFolder()
        {
            string sFolder = Common.GetBiblePayCoreConfigPath();
            string sJWTPath = Path.Combine(sFolder, "BMS", "Extensions", "BBPRDP", "Keys");
            return sJWTPath;
        }

        public string GetJwtPath(string sType)
        {
            string sJWTPath = Path.Combine(GetJwtFolder(), PublicKey.Substring(0, MyGlobal.RdpKeySuffixLength) + "." + sType + ".jwt");
            return sJWTPath;
        }

        public string GetJsonPath(string sType)
        {
            string sJSPath = Path.Combine(GetJwtFolder(), PublicKey.Substring(0, MyGlobal.RdpKeySuffixLength) + "." + sType + ".json");
            return sJSPath;
        }

    }

	public class BaseBBPObject
    {
        public string _id { get; set; }
		public string _hash { get; set; }
        public string _updatedby { get; set; }
		public DateTime _added { get; set; }
		public DateTime _updated { get; set; }
		public int _deleted { get; set; }
        public int _active { get; set; }

		public BaseBBPObject()
		{
            _hash = string.Empty;
            _updatedby = string.Empty;
            _id = string.Empty;
		}
	}

    [AttributeUsage(AttributeTargets.Property)]
    public class PrimaryKey : Attribute
    {
        public string Description { get; }

        public PrimaryKey()
        {
            //Description = description;
        }
    }






    public class Timeline
    {
        public DateTime Added { get; set; }
        public int Time { get; set; }
        public string Body { get; set; }
        public string dataPaste { get; set; }
        public string ERC20Address { get; set; }
        public string BBPAddress { get; set; }
        public string ParentID { get; set; }
        [PrimaryKey]
        public string id { get; set; }
        public int Version { get; set; }


    }

    public class Prayer
	{
        [PrimaryKey]
		public string id { get; set; } //pk

		public string Subject { get; set; }
		public string Body { get; set; }
		public string UserId { get; set; }
		public DateTime Added { get; set; }
		public string BioURL { get; set; }
		public string BBPAddress { get; set; }
		public string Disposition { get; set; }
        public int Deleted { get; set; }
        public string NickName { get; set; } = String.Empty;
        public int MyLikeCount { get; set; } = 0;
        public int MyPrayedCount { get; set; } = 0;

        public int LikeCount { get; set; } = 0;
        public int PrayedCount { get; set; } = 0;
        public int DislikeCount { get; set; } = 0;
	}

    public class Like
    {
        [PrimaryKey]
        public string id { get; set; } = String.Empty;
        public string parentid { get; set; } = String.Empty;
        public string userid { get; set; } = String.Empty;
        public int LikeCount { get; set; } = 0;
        public int DislikeCount { get; set; } = 0;
        public string DataType { get; set; } = String.Empty;
    }

    public class Prayed
    {
        [PrimaryKey]
        // id = PrayerID + UserID
        public string id { get; set; }
        public string PrayerId { get; set; }
        public string UserId { get; set; }
        public string Note { get; set; }
        public string DataType { get; set; } = String.Empty;

        public DateTime Added { get; set; }

    }


    public class PasswordManagerRecord
    {
        public string id { get; set; }
        public DateTime added { get; set; }
        public string userid { get; set; }

        public string linkedurl { get; set; }
        public string linkedusername { get; set; }
        public string linkedpassword { get; set; }
        public PasswordManagerRecord()
        {
            id = String.Empty;  
            added = DateTime.MinValue;  
            linkedurl = String.Empty;   
            linkedusername = String.Empty;  
            linkedpassword = String.Empty;  
        }

    }
	public class Role : BaseBBPObject
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string OrganizationId { get; set; }
        public Role() {
            Name = String.Empty;
            Id = String.Empty;
            Description = String.Empty;
            OrganizationId = String.Empty;
        }
    }

    public class Organization : BaseBBPObject
    {
        public string Name { get; set; }
        public string Id { get; set; }
        public Organization()
        {
            Name = String.Empty;    
            Id = String.Empty;  
        }

    }

    public class UserRole : BaseBBPObject
    {
        public string Id { get; set; }
        public string RoleId { get; set; }
        public string UserId { get; set; }
        public string OrganizationId { get; set; }
        public UserRole()
        {
            Id = String.Empty;
            RoleId = String.Empty;  
            UserId = String.Empty;
            OrganizationId = String.Empty;
        }
    }
    public class Config2
    {
        [PrimaryKey]
        public string systemkey { get; set; }
        public string value { get; set; }
        public DateTime added { get; set; }
    }
    public class ChainLink
    {
        [PrimaryKey]
        public string id { get; set; }
        public string chain { get; set; }
        public string contract { get; set; }
        public DateTime added { get; set; }
        public string symbol { get; set; }
    }

    /*
	public class AtomicTrade
	{
        [PrimaryKey]
		public string id { get; set; }
		public string altsymbol { get; set; }
		public string bbptxid { get; set; }
		public string alttxid { get; set; }
		public string errormessage { get; set; }
		public int completed { get; set; }
        public DateTime added { get; set; }

		public float bbpamount { get; set; }
		public float altamount { get; set; }
		public decimal bbpusdprice { get; set; }
		public decimal altusdprice { get; set; }
		public DateTime updated { get; set; }
        public string chain { get; set; }
        public string bbpprivkey { get; set; }

        public string ToAddress { get; set; }

		public AtomicTrade()
		{
			id = string.Empty;
			altsymbol = string.Empty;
			bbptxid = string.Empty;
			alttxid = string.Empty;
			errormessage = String.Empty;
			completed = 0;
			bbpamount = 0;
            ToAddress = String.Empty;
		}
	}
    */



    /*
	public class AtomicReply
	{
		public string Error { get; set; }
		public string AltTXID { get; set; }
		public string BBPTXID { get; set; }
		public AtomicReply()
		{
			Error = String.Empty;
			AltTXID = String.Empty;
			BBPTXID = String.Empty;
		}
	}

    */


	public class PasswordManager
    {
        public string SystemName { get; set; }
        public string id { get; set; }
        public string UserID { get; set; }
        public string Added { get; set; }
        public PasswordManager()
        {

        }
    }

	public class ComboBoxItem
	{
		public string Text { get; set; }
		public object Value { get; set; }

		public override string ToString()
		{
			return Text;
		}
	}

    /*
    public class AtomicTransaction2
    {
        [PrimaryKey]
        public string id { get; set; }

        public string SymbolBuy { get; set; }
        public string SymbolSell { get; set; }

        public string Action { get; set; }

        public string Signer { get; set; }
        public string Message { get; set; }

        public string Signature { get; set; }
        public string AltAddress { get; set; }

        public string TXID { get; set; }
        public int Height { get; set; }

        public int Version { get; set; }
        public string Error { get; set; }
        public string ReturnTXID { get; set; }

        public int Quantity { get; set; }
        public double Price { get; set; }
        public string Status { get; set; }
        public string MatchedTo { get; set; }
        public int FilledQuantity { get; set; }
        public string CollateralDOGEAddress { get; set; }
        public string CollateralBBPAddress { get; set; }
        public string CollateralTXID { get; set; }
        public int Time { get; set; }

        public AtomicTransaction2()
        {
            SymbolBuy = String.Empty;
            SymbolSell = String.Empty;
            Action = String.Empty;
            MatchedTo = String.Empty;
            FilledQuantity = 0;
            Time = 0;
            CollateralTXID = String.Empty;
            Signature = String.Empty;
            AltAddress = String.Empty;
            TXID = String.Empty;
            Error = String.Empty;
            Version = 0;
            Quantity = 0;
            Price = 0;
            Status = String.Empty;
            Quantity = 0;
            id = String.Empty;
            Signer = String.Empty;
            Message = String.Empty;
            CollateralBBPAddress = String.Empty;
            CollateralDOGEAddress = String.Empty;
        }


    }




    */


    /*


    public class AtomicTransaction5
    {
        [PrimaryKey]
        public string id { get; set; }

        public string SymbolBuy { get; set; }
        public string SymbolSell { get; set; }

        public string Action { get; set; }

        public string Signer { get; set; }
        public string Message { get; set; }

        public string Signature { get; set; }
        public string AltAddress { get; set; }

        public string TXID { get; set; }
        public int Height { get; set; }

        public int Version { get; set; }
        public string Error { get; set; }
        public string ReturnTXID { get; set; }

        public double Quantity { get; set; }
        public double Price { get; set; }
        public string Status { get; set; }
        public string MatchedTo { get; set; }
        public int FilledQuantity { get; set; }
        public string CollateralALTAddress { get; set; }
        public string CollateralBBPAddress { get; set; }
        public string CollateralAssetAddress { get; set; }

        public string CollateralTXID { get; set; }


        public string EncryptedBBPPrivKey { get; set; }
        public string EncryptedALTPrivKey { get; set; }

        public string EncryptedAssetPrivKey { get; set; }
        
        public int Time { get; set; }

        public AtomicTransaction5 ShallowCopy()
        {
            return (AtomicTransaction5)this.MemberwiseClone();
        }

        public AtomicTransaction5()
        {
            SymbolBuy = String.Empty;
            SymbolSell = String.Empty;
            Action = String.Empty;
            MatchedTo = String.Empty;
            FilledQuantity = 0;
            Time = 0;
            CollateralTXID = String.Empty;
            Signature = String.Empty;
            AltAddress = String.Empty;
            EncryptedBBPPrivKey = String.Empty;
            CollateralAssetAddress = String.Empty;
            EncryptedAssetPrivKey = String.Empty;
            EncryptedALTPrivKey = String.Empty;
            TXID = String.Empty;
            Error = String.Empty;
            Version = 0;
            Quantity = 0;
            Price = 0;
            Status = String.Empty;
            id = String.Empty;
            Signer = String.Empty;
            Message = String.Empty;
            CollateralBBPAddress = String.Empty;
            CollateralALTAddress = String.Empty;
        }


    }

    */







    public class Well
    {
        [PrimaryKey]
        public int id { get; set; }
        public DateTime added { get; set; }
        public string name { get; set; }
    }

	public class VideoNew
    {
        [PrimaryKey]
        public string id { get; set; }
        public string title { get; set; }
        public string url { get; set; }
        public string cover { get; set; }
        public string Added { get; set; }
        public VideoNew()
        {

        }
    }

    public class Video3
    {
        [PrimaryKey]
        public string id { get; set; }
        public string title { get; set; } = String.Empty;
        public string description { get; set; } = String.Empty;
        public string transcript { get; set; } = String.Empty;
        public string transcriptfile { get; set; } = String.Empty;
        public string BatchID { get; set; } = String.Empty;
        public string UserID { get; set; } = String.Empty;

        public string url { get; set; } = String.Empty;
        public string cover { get; set; } = String.Empty;
        public DateTime Added { get; set; }
        public Video3()
        {

        }
    }

    public class YouTubeInfoFile
    {
        public string id { get; set; }
        public string title { get; set; }
    }
    public class YouTubeVideo
    {
        [PrimaryKey]
        public string id { get; set; } = String.Empty;
        public string search { get; set; } = String.Empty;
        public int processed { get; set; } = 0;
        public DateTime Added { get; set; }
    }



    public class YouTubeVideoEmbed
    {
        [PrimaryKey]
        public string id { get; set; } = String.Empty;
        public string search { get; set; } = String.Empty;
        public int processed { get; set; } = 0;
        public string Title { get; set; } = String.Empty;
        public string Description { get; set; } = String.Empty;
        public string InfoBox { get; set; } = String.Empty;
        public String cover { get; set; } = String.Empty;   
        public string Transcript { get; set; } = String.Empty;
        public DateTime Added { get; set; }
    }

    public class YouTubeQueue
    {
        [PrimaryKey]
        public string id { get; set; } = string.Empty;
        public string SearchTerm { get; set; } = String.Empty;
        public int processed { get; set; }
        public int DesiredResults { get; set; } = 0;    
        public DateTime After { get; set; }
        public DateTime Added { get; set; } 
    }



    public class SigSigner
    {
        public string PrivKey { get; set; } = String.Empty;
        public bool TestNet { get; set; } = false;
        public string PubKey { get; set; } = String.Empty;
        public double Amount { get; set; } = 0;
        public string Message { get; set; } = String.Empty;
        public string Signature { get; set; } = String.Empty;
        public string ToAddress { get; set; } = String.Empty;
        public string Chain { get; set; } = String.Empty;
        public bool Valid { get; set; } = false;
    }





	public class BBPNetAddress
    {
        public string Address {get;set;}
        public bool TestNet { get; set; }
        public BBPNetAddress()
        {
            Address = String.Empty;
        }
    }
	public class BBPNetHeight
    {
        public bool TestNet = false;
        public int Height = 0;
    }
    

    public class HashPath
    {
        public string Hash = String.Empty;
        public string Path = String.Empty;
    }
    public class ChatNotification
    {
        public bool TestNet = false;
        public string UID = String.Empty;
        public string FromUser = String.Empty;
        public string Body = String.Empty;
        public string Type = String.Empty;
        public string URL = String.Empty;
        public ChatNotification()
        {

        }
    }
    
    public class BBPAddressKey
    {
        public string Address = String.Empty;
        public string PrivateKey = String.Empty;
    }
    public class SMSMessage
    {
        public string From = String.Empty;
        public string To = String.Empty;
        public string Message = String.Empty;
        public SMSMessage()
        {

        }
	}




	public class HeaderPack
	{
		public List<string> listKeys = new List<string>();
		public List<string> listValues = new List<string>();
	}

	public class GetBusinessObject
    {
        public string ParentID = String.Empty;
        public bool TestNet = false;
        public string Table { get; set; } = String.Empty;
    }

    public class Price2 : BaseBBPObject
    {
		public string id { get; set; }

		public string Symbol { get; set; }
		public double Price { get; set; }
        public DateTime Added { get; set; }

        public Price2()
        {
            Symbol = String.Empty;
            id = String.Empty;
        }
    }

    public class ChainResponse
    {
        public bool Success { get; set; }
        public string TXID { get; set; }
        public string RootHash { get; set; }
        public string ErrorMessage { get; set; }
        public ChainResponse()
        {
            Success = false;
            TXID = String.Empty;
            ErrorMessage = String.Empty;
            RootHash = String.Empty;
        }
    }
    public class DatabaseQuery
    {
        public string TableName { get; set; }
        public string OrderBy { get; set; }
        public string FullyQualifiedName { get; set; }
        public object BusinessObject { get; set; }
        public string BusinessObjectJson { get; set; }
        public List<object> BusinessObjectList { get; set; }
        public string Key { get; set; }
        public string Value { get; set; }
        public string BBPPrivKey { get; set; }
        public string Where { get; set; }
        public User User { get; set; }
        public string SanctuaryPublicKey { get; set; }
        public string SanctuaryPrivateKey { get; set; }
         
        public DatabaseQuery()
        {
            TableName = String.Empty;
            OrderBy = String.Empty; 
            FullyQualifiedName = String.Empty;
            BusinessObject = null;
            BusinessObjectList = new List<object>();
            Key = String.Empty;
            Value = String.Empty;
            BBPPrivKey = String.Empty;
            Where = String.Empty;
            SanctuaryPublicKey = String.Empty;
            SanctuaryPrivateKey = String.Empty; 
        }
    }

	public class NewPhoneObject
	{
		public long RegionID { get; set; }
		public string CountryState { get; set; }
		public string BBPAddress { get; set; }
		public NewPhoneObject()
		{
			RegionID = 0;
			CountryState = String.Empty;
			BBPAddress = String.Empty;
		}

	}

    public class UploadFileResult
    {
        public string URL { get; set; }
        public string Error { get; set; }
        public UploadFileResult()
        {
            URL = String.Empty;
            Error = String.Empty;   
        }
    }

    public class UploadFileObject
    {
        public User User {get;set;}
        public string SourceFilePath { get; set; }
        public string StorjDestinationPath { get; set; }
        public string OverriddenBBPPrivateKey { get; set; }
        public byte[] FileBytes { get; set; }
        public UploadFileObject()
        {
            SourceFilePath   = String.Empty;    
            StorjDestinationPath = String.Empty;
            OverriddenBBPPrivateKey = String.Empty;
            FileBytes = null;
            User = new User();
        }
    }


#pragma warning disable

   

    public class SanctuaryAuthority
    {
        public string SanctuaryVotingAddressPrivateKey { get; set; }
        public string PublicKey { get; set; }

    }


    public class MasternodeListItem
    {
        [PrimaryKey]
        public string proTxHash { get; set; }
        public string address { get; set; }
        public string Outpoint { get; set; }
        public string payee { get; set; }
        public string status { get; set; }
        public int  collateral_amount { get; set; }
        public string tribe { get; set; }
        public DateTime Added { get; set; }


        public int lastpaidtime { get; set; }
        public int lastpaidblock { get; set; }
        public string owneraddress { get; set; }
        public string pubkeyoperator { get; set; }
        public string collateraladdress { get; set; }
        public string votingaddress { get; set; }

        public MasternodeListItem()
        {
            votingaddress = String.Empty;
            proTxHash = String.Empty;
            payee = String.Empty;
            status = String.Empty;
            lastpaidtime = 0;
            owneraddress = String.Empty;
            pubkeyoperator = String.Empty;
            Outpoint = String.Empty;
            collateral_amount = 0;
            tribe = String.Empty;
        }

    }
    public struct StatusObject
    {
        public string URL;
        public int BMS_VERSION;
        public int COMMON_VERSION;
        public string Status;
        public double Synced_Count;
        public double File_Count;
        public double Synced_Percent;
        public string EOF;
        public int Memory_Pool_Count;
        public string Best_Block_Hash_Main;
        public int Block_Count_Main;
        public string Best_Block_Hash_Test;
        public int Block_Count_Test;
        public List<string> RPCErrorList;
        public int TESTNET_RPC_HEIGHT;
        public int MAINNET_RPC_HEIGHT;
    };

    public struct MobileAPI1
    {
        public double BTCUSD;
        public double BBPUSD;
        public string BBPBTC;
    }

    public class BBPNetHex
    {
        public bool TestNet;
        public string Hex = String.Empty;
    }

    public class DACResult
    {
        public string TXID { get; set; } 
        public string TXID2 { get; set; } 
        public bool Result { get; set; }
        public string Error { get; set; }
        public string Response { get; set; }
        public DACResult()
        {
            TXID = String.Empty;
            TXID2 = String.Empty;
            Result = false;
            Error = String.Empty;
            Response = String.Empty;
        }
    }
    
    public class BabyObject
    {
        public string Field1 { get; set; }
        public string Field2 { get; set; }
        public BabyObject()
        {
            Field1  = String.Empty;
            Field2 = String.Empty;  
        }

    }
    public class SendMoneyRequest
    {
        public bool TestNet = false;
        public double nAmount = 0;
        public string sToAddress = String.Empty;
        public string sOptPayload = String.Empty;
        public string PrivateKey = String.Empty;
	}

        public struct ServerToClient
        {
            public string returnbody;
            public string returntype;
            public string returnurl;
        }

        public struct PriceQuote
        {
            public string Price;
            public string XML;
        }

        public class UnchainedReply
        {
            public string Error { get; set; }

            public string URL { get; set; }
            public string HLSURL { get; set; }
            public int Result { get; set; }
            public string UserID { get; set; }
            public double version { get; set; }

            public UnchainedReply()
            {
                Error = String.Empty;
                URL = String.Empty;
                HLSURL = String.Empty;
            }
        }


        public struct BMSNode
        {
            public string URL;
            public string FullyQualifiedDomainName;
            public int ProcessorCount;
            public double RootFolderSize;
            public double HPS;
            public double HardDriveSize;
            public bool IsMine;
            public bool FullyQualified;
            public double ProcessorUtilization;
        }

        public class BlockList
        {
            [PrimaryKey]
            public int BlockNumber { get; set; }
            public DateTime Added { get; set; }
            public int ProcessedView { get; set; }
            public DateTime UpdatedView { get; set; }
            public BlockList()
            {

            }
        }


    public class UserStake
    {
        public BigInteger AvgPrice { get; set; } = 0;
        public BigInteger AvgQty { get; set; } = 0;
        public BigInteger LastPrice { get; set; } = 0;
        public BigInteger LastQty { get; set; } = 0;
        public BigInteger time { get; set; } = 0;
        public string Symbol { get; set; } = String.Empty;
        public BigInteger Count { get; set; } = 0;
        public BigInteger CoverageRatio { get; set; } = 0;

    }


    public class Staker
    {
        public List<UserStake> stakes { get; set; } = new List<UserStake>();
        public string ERC20Address { get; set; } = String.Empty;
        public int FirstStakeTime { get; set; } = 0;
        public int LastStakeTime { get; set; } = 0;
        public DateTime LastPaid { get; set; } = DateTime.MinValue;
        public double TotalForeignAmount { get; set; } = 0;
        public double TotalBBPUSDAmount { get; set; } = 0;
        public double Coverage { get; set; } = 0;
        public double NextReward { get; set; } = 0;
        public double CurrentAPR { get; set; } = 0;
        public int DayCount { get; set; } = 0;
    }

    public class AllStakes
    {
        public List<Staker> allStakers { get; set; } = new List<Staker>();
    }

    public class Stake
        {
            [PrimaryKey]
            public string ERC20AddressStakeDate { get; set; } = String.Empty;   
            public DateTime Added { get; set; }
            public string Symbol { get; set; }
            public double Qty { get; set; } = 0;
            public double Price { get; set; } = 0;
            public int Paid { get; set; } = 0;
            public string ERC20Address { get; set; } = String.Empty;

            public string GetHash()
            {
                string sHash = ERC20Address + Symbol + Added.ToString("MMddyyyy");
                return sHash;
            }

        }
        

        public class SystemKey
        {
            [PrimaryKey]
            public string id { get; set; }
            public string Value { get; set; }
            public DateTime Added { get; set; }
            public int nUnixTimeAdded { get; set; }
        }
        public class price1
        {
            public string Ticker { get; set; }
            public double Amount { get; set; }
            public double AmountUSD { get; set; }
        }

        public class EmailAccount
        {
            public string UserName { get; set; }
            public string Domain { get; set; }
            public string BBPAddress { get; set; }
            public string Password { get; set; }
            public DateTime Added { get; set; }
            public int Enabled { get; set; }
             

        }
        public class TurnkeySanc
        {
            public string id { get; set; }
            public string erc20address { get; set; }
            public DateTime? Added { get; set; }
            public string BBPAddress { get; set; }
            public string Nonce { get; set; }
            public string LastPaid { get; set; }
            public double Balance { get; set; }
            public string Signature { get; set; }

        }

    public class TempleDetail 
    {
        public string templeid { get; set; }
        public DateTime? added { get; set; }
        public string name { get; set; }
        public string proregtxid { get; set; }
        public string utxo { get; set; }
        public string ip { get; set; }
        public int sequence { get; set; }
        public string userid { get; set; }

    }

}


